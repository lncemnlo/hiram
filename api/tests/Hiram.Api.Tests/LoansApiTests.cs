using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hiram.Api.Contracts;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Hiram.Api.Tests;

public class LoansApiTests(HiramApiFactory factory) : IClassFixture<HiramApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();

    private static DateTimeOffset InDays(double days) => DateTimeOffset.UtcNow.AddDays(days);

    private async Task<ItemResponse> ItemAsync(ItemCondition condition = ItemCondition.Good)
    {
        var tag = $"T-{Guid.NewGuid():N}"[..12];
        var response = await _client.PostAsJsonAsync(
            "/api/items",
            new CreateItemRequest { AssetTag = tag, Name = "Epson projector", Category = "Projectors", Condition = condition },
            Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ItemResponse>(Json))!;
    }

    private async Task<BorrowerResponse> BorrowerAsync(string name = "Maria Santos")
    {
        var response = await _client.PostAsJsonAsync(
            "/api/borrowers", new CreateBorrowerRequest { Name = name, Department = "Science" }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BorrowerResponse>(Json))!;
    }

    private Task<HttpResponseMessage> CheckOutAsync(int itemId, int borrowerId, DateTimeOffset dueAt) =>
        _client.PostAsJsonAsync(
            "/api/loans", new CheckOutRequest { ItemId = itemId, BorrowerId = borrowerId, DueAt = dueAt }, Json);

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    [Fact]
    public async Task Checks_out_an_item_and_returns_it_with_a_note()
    {
        var item = await ItemAsync();
        var borrower = await BorrowerAsync();

        var checkout = await CheckOutAsync(item.Id, borrower.Id, InDays(3));
        Assert.Equal(HttpStatusCode.Created, checkout.StatusCode);
        var loan = await ReadAsync<LoanResponse>(checkout);
        Assert.Equal(item.AssetTag, loan.AssetTag);
        Assert.Equal("Maria Santos", loan.BorrowerName);
        Assert.Null(loan.ReturnedAt);
        Assert.False(loan.Overdue);
        Assert.Equal(DateTimeKind.Utc, loan.DueAt.Kind);

        var returned = await _client.PostAsJsonAsync(
            $"/api/loans/{loan.Id}/return", new ReturnRequest { Note = "  Remote missing  " }, Json);
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        var closed = await ReadAsync<LoanResponse>(returned);
        Assert.NotNull(closed.ReturnedAt);
        Assert.Equal("Remote missing", closed.ReturnNote);

        // Back on the shelf, so it can go out again.
        var again = await CheckOutAsync(item.Id, borrower.Id, InDays(1));
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
    }

    [Fact]
    public async Task Return_works_without_a_body()
    {
        var item = await ItemAsync();
        var borrower = await BorrowerAsync();
        var loan = await ReadAsync<LoanResponse>(await CheckOutAsync(item.Id, borrower.Id, InDays(1)));

        var response = await _client.PostAsync($"/api/loans/{loan.Id}/return", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null((await ReadAsync<LoanResponse>(response)).ReturnNote);
    }

    [Fact]
    public async Task Refuses_an_item_that_is_already_out_and_says_who_has_it()
    {
        var item = await ItemAsync();
        var first = await BorrowerAsync("Jose Cruz");
        var second = await BorrowerAsync("Ana Reyes");
        Assert.Equal(HttpStatusCode.Created, (await CheckOutAsync(item.Id, first.Id, InDays(2))).StatusCode);

        var response = await CheckOutAsync(item.Id, second.Id, InDays(2));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadAsync<ProblemDetails>(response);
        Assert.Equal("Item is already out", problem.Title);
        Assert.Contains("Jose Cruz", problem.Detail);
    }

    [Theory]
    [InlineData(ItemCondition.NeedsRepair, "needs repair")]
    [InlineData(ItemCondition.Retired, "retired")]
    public async Task Refuses_items_that_are_not_in_good_condition(ItemCondition condition, string reason)
    {
        var item = await ItemAsync(condition);
        var borrower = await BorrowerAsync();

        var response = await CheckOutAsync(item.Id, borrower.Id, InDays(1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(reason, (await ReadAsync<ProblemDetails>(response)).Detail);
    }

    [Theory]
    [InlineData(-1, "Choose a due date in the future.")]
    [InlineData(91, "A loan can be at most 90 days. Choose an earlier due date.")]
    public async Task Checks_the_due_date(double days, string message)
    {
        var item = await ItemAsync();
        var borrower = await BorrowerAsync();

        var response = await CheckOutAsync(item.Id, borrower.Id, InDays(days));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsync<ValidationProblemDetails>(response);
        Assert.Equal([message], problem.Errors["DueAt"]);
    }

    [Fact]
    public async Task Says_which_item_or_borrower_is_missing()
    {
        var response = await CheckOutAsync(999_999, 999_999, InDays(1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadAsync<ValidationProblemDetails>(response);
        Assert.Contains("ItemId", problem.Errors.Keys);
        Assert.Contains("BorrowerId", problem.Errors.Keys);
    }

    [Fact]
    public async Task An_item_cannot_be_returned_twice()
    {
        var item = await ItemAsync();
        var borrower = await BorrowerAsync();
        var loan = await ReadAsync<LoanResponse>(await CheckOutAsync(item.Id, borrower.Id, InDays(1)));
        await _client.PostAsync($"/api/loans/{loan.Id}/return", null);

        var response = await _client.PostAsync($"/api/loans/{loan.Id}/return", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Already returned", (await ReadAsync<ProblemDetails>(response)).Title);
    }

    [Fact]
    public async Task Lists_overdue_loans_most_overdue_first()
    {
        var borrower = await BorrowerAsync();
        var now = DateTime.UtcNow;
        var late = await ItemAsync();
        var later = await ItemAsync();
        var onTime = await ItemAsync();
        var returnedLate = await ItemAsync();

        // Past due dates can't be made through the API, so these loans go straight into the database.
        await using (var db = factory.CreateDbContext())
        {
            db.Loans.AddRange(
                new Loan { ItemId = late.Id, BorrowerId = borrower.Id, CheckedOutAt = now.AddDays(-5), DueAt = now.AddDays(-1) },
                new Loan { ItemId = later.Id, BorrowerId = borrower.Id, CheckedOutAt = now.AddDays(-9), DueAt = now.AddDays(-4) },
                new Loan { ItemId = onTime.Id, BorrowerId = borrower.Id, CheckedOutAt = now.AddDays(-1), DueAt = now.AddDays(2) },
                new Loan
                {
                    ItemId = returnedLate.Id,
                    BorrowerId = borrower.Id,
                    CheckedOutAt = now.AddDays(-9),
                    DueAt = now.AddDays(-6),
                    ReturnedAt = now.AddDays(-2),
                });
            await db.SaveChangesAsync();
        }

        var overdue = (await _client.GetFromJsonAsync<List<LoanResponse>>(
            $"/api/loans?overdue=true&borrowerId={borrower.Id}", Json))!;

        Assert.Equal([later.Id, late.Id], overdue.Select(l => l.ItemId));
        Assert.All(overdue, l => Assert.True(l.Overdue));

        var open = await _client.GetFromJsonAsync<List<LoanResponse>>(
            $"/api/loans?open=true&borrowerId={borrower.Id}", Json);
        Assert.Equal(3, open!.Count);

        var history = await _client.GetFromJsonAsync<List<LoanResponse>>($"/api/loans?itemId={returnedLate.Id}", Json);
        Assert.False(Assert.Single(history!).Overdue);
    }

    [Fact]
    public async Task Unknown_loan_is_a_404_with_a_message()
    {
        var response = await _client.GetAsync("/api/loans/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Loan not found", (await ReadAsync<ProblemDetails>(response)).Title);
    }
}
