using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hiram.Api.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Tests;

public class BorrowersApiTests(HiramApiFactory factory) : IClassFixture<HiramApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<BorrowerResponse> CreateAsync(CreateBorrowerRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/borrowers", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<BorrowerResponse>(Json))!;
    }

    [Fact]
    public async Task Adds_a_borrower_and_reads_it_back()
    {
        var created = await CreateAsync(new CreateBorrowerRequest
        {
            Name = "  Maria Santos ",
            Department = " Science ",
            Contact = "  0917 123 4567  ",
        });

        Assert.Equal("Maria Santos", created.Name);
        Assert.Equal("Science", created.Department);
        Assert.Equal("0917 123 4567", created.Contact);
        Assert.False(created.Archived);

        var response = await _client.GetAsync($"/api/borrowers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(created, await response.Content.ReadFromJsonAsync<BorrowerResponse>(Json));
    }

    [Fact]
    public async Task A_blank_contact_is_stored_as_none()
    {
        var created = await CreateAsync(new CreateBorrowerRequest { Name = "Jose Cruz", Department = "IT", Contact = "   " });

        Assert.Null(created.Contact);
    }

    [Theory]
    [InlineData("   ", "Science", "Name")]
    [InlineData("Ana Reyes", "", "Department")]
    public async Task Rejects_blank_fields_with_a_message_per_field(string name, string department, string field)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/borrowers", new CreateBorrowerRequest { Name = name, Department = department }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.True(problem!.Errors.ContainsKey(field), $"Expected an error for {field}");
    }

    [Fact]
    public async Task Rejects_a_name_that_is_too_long()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/borrowers", new CreateBorrowerRequest { Name = new string('x', 81), Department = "IT" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.Equal("Keep the name to 80 characters.", problem!.Errors["Name"][0]);
    }

    [Fact]
    public async Task Lists_by_name_searches_and_hides_archived_borrowers()
    {
        // Unique department so this test only sees its own rows (the database is shared per class).
        var dept = $"Math {Guid.NewGuid():N}"[..20];
        var zeny = await CreateAsync(new CreateBorrowerRequest { Name = "Zeny Lopez", Department = dept });
        var bea = await CreateAsync(new CreateBorrowerRequest { Name = "Bea Garcia", Department = dept });
        var old = await CreateAsync(new CreateBorrowerRequest { Name = "Old Teacher", Department = dept });
        await using (var db = factory.CreateDbContext())
        {
            await db.Borrowers.Where(b => b.Id == old.Id).ExecuteUpdateAsync(s => s.SetProperty(b => b.Archived, true));
        }

        var listed = await _client.GetFromJsonAsync<List<BorrowerResponse>>($"/api/borrowers?search={dept}", Json);
        Assert.Equal([bea.Id, zeny.Id], listed!.Select(b => b.Id));

        var all = await _client.GetFromJsonAsync<List<BorrowerResponse>>(
            $"/api/borrowers?search={dept}&includeArchived=true", Json);
        Assert.Equal(3, all!.Count);

        var byName = await _client.GetFromJsonAsync<List<BorrowerResponse>>("/api/borrowers?search=Zeny", Json);
        Assert.Contains(byName!, b => b.Id == zeny.Id);
    }

    [Fact]
    public async Task Unknown_borrower_returns_problem_details()
    {
        var response = await _client.GetAsync("/api/borrowers/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
        Assert.Equal("Borrower not found", problem!.Title);
    }

    [Fact]
    public async Task The_database_itself_refuses_a_blank_name()
    {
        await using var db = factory.CreateDbContext();

        var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO borrowers (Name, Department, Archived, CreatedAt, UpdatedAt) VALUES ('  ', 'IT', 0, SYSUTCDATETIME(), SYSUTCDATETIME())"));
        Assert.Contains("ck_borrowers_name_not_blank", error.Message);
    }
}
