using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hiram.Api.Contracts;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Hiram.Api.Tests;

/// <summary>Dashboard counts (F5) and item history (F6). Its own class, so it has its own empty database.</summary>
public class DashboardApiTests(HiramApiFactory factory) : IClassFixture<HiramApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client = factory.CreateClient();

    private static Item NewItem(string tag, ItemCondition condition = ItemCondition.Good, bool archived = false) => new()
    {
        AssetTag = tag,
        Name = "Epson projector",
        Category = "Projectors",
        Condition = condition,
        Archived = archived,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
    };

    private static Borrower NewBorrower(string name) => new()
    {
        Name = name,
        Department = "Science",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
    };

    private static Loan NewLoan(Item item, Borrower borrower, double outDaysAgo, double dueInDays, double? returnedDaysAgo = null)
    {
        var now = DateTime.UtcNow;
        return new Loan
        {
            Item = item,
            Borrower = borrower,
            CheckedOutAt = now.AddDays(-outDaysAgo),
            DueAt = now.AddDays(dueInDays),
            ReturnedAt = returnedDaysAgo is { } days ? now.AddDays(-days) : null,
        };
    }

    [Fact]
    public async Task Counts_change_with_the_items_and_loans()
    {
        var before = (await _client.GetFromJsonAsync<DashboardResponse>("/api/dashboard", Json))!;

        await using (var db = factory.CreateDbContext())
        {
            var borrower = NewBorrower("Maria Santos");
            var returned = NewItem("DASH-RETURNED");
            db.Items.AddRange(
                NewItem("DASH-SHELF"),
                NewItem("DASH-REPAIR", ItemCondition.NeedsRepair),
                NewItem("DASH-RETIRED", ItemCondition.Retired),
                NewItem("DASH-ARCHIVED", archived: true));
            db.Loans.AddRange(
                NewLoan(NewItem("DASH-OUT"), borrower, outDaysAgo: 1, dueInDays: 2),
                NewLoan(NewItem("DASH-LATE"), borrower, outDaysAgo: 5, dueInDays: -1),
                NewLoan(returned, borrower, outDaysAgo: 9, dueInDays: -6, returnedDaysAgo: 2));
            await db.SaveChangesAsync();
        }

        var after = (await _client.GetFromJsonAsync<DashboardResponse>("/api/dashboard", Json))!;

        // On the shelf: the never-borrowed one and the returned one. The late return isn't overdue any more.
        Assert.Equal(2, after.Available - before.Available);
        Assert.Equal(2, after.Out - before.Out);
        Assert.Equal(1, after.Overdue - before.Overdue);
    }

    [Fact]
    public async Task Item_history_lists_only_its_own_loans_newest_first()
    {
        int itemId;
        await using (var db = factory.CreateDbContext())
        {
            var item = NewItem("HIST-001");
            db.Loans.AddRange(
                NewLoan(item, NewBorrower("First Borrower"), outDaysAgo: 20, dueInDays: -15, returnedDaysAgo: 14),
                NewLoan(item, NewBorrower("Second Borrower"), outDaysAgo: 3, dueInDays: 4),
                NewLoan(NewItem("HIST-002"), NewBorrower("Someone Else"), outDaysAgo: 1, dueInDays: 4));
            await db.SaveChangesAsync();
            itemId = item.Id;
        }

        var history = await _client.GetFromJsonAsync<List<LoanResponse>>($"/api/items/{itemId}/loans", Json);

        Assert.Equal(["Second Borrower", "First Borrower"], history!.Select(l => l.BorrowerName));
        Assert.Null(history![0].ReturnedAt);
        Assert.NotNull(history[1].ReturnedAt);
    }

    [Fact]
    public async Task An_item_that_was_never_borrowed_has_an_empty_history()
    {
        int itemId;
        await using (var db = factory.CreateDbContext())
        {
            var item = NewItem("HIST-NEW");
            db.Items.Add(item);
            await db.SaveChangesAsync();
            itemId = item.Id;
        }

        Assert.Empty((await _client.GetFromJsonAsync<List<LoanResponse>>($"/api/items/{itemId}/loans", Json))!);
    }

    [Fact]
    public async Task History_of_an_unknown_item_is_a_404_with_a_message()
    {
        var response = await _client.GetAsync("/api/items/999999/loans");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("Item not found", (await response.Content.ReadFromJsonAsync<ProblemDetails>(Json))!.Title);
    }
}
