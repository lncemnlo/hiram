using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Hiram.Api.Contracts;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Tests;

public class ItemsApiTests(HiramApiFactory factory) : IClassFixture<HiramApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _client = factory.CreateClient();

    private static CreateItemRequest Projector(string tag) => new()
    {
        AssetTag = tag,
        Name = "Epson projector",
        Category = "Projectors",
    };

    private async Task<ItemResponse> CreateAsync(CreateItemRequest request)
    {
        var response = await _client.PostAsJsonAsync("/api/items", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ItemResponse>(Json))!;
    }

    [Fact]
    public async Task Creates_an_item_and_reads_it_back()
    {
        var created = await CreateAsync(Projector("  proj-001 ") with { Notes = "  In the faculty room  " });

        Assert.Equal("PROJ-001", created.AssetTag);
        Assert.Equal("In the faculty room", created.Notes);
        Assert.Equal(ItemCondition.Good, created.Condition);

        var fetched = await _client.GetFromJsonAsync<ItemResponse>($"/api/items/{created.Id}", Json);
        Assert.Equal(created, fetched);
    }

    [Fact]
    public async Task Refuses_a_duplicate_asset_tag_ignoring_case_and_spaces()
    {
        await CreateAsync(Projector("LAP-010"));

        var response = await _client.PostAsJsonAsync("/api/items", Projector(" lap-010"), Json);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
        Assert.Equal("Asset tag already used", problem!.Title);
        Assert.Contains("LAP-010", problem.Detail);
    }

    [Theory]
    [InlineData("", "Laptop", "Laptops", "AssetTag")]
    [InlineData("LAP-020", "   ", "Laptops", "Name")]
    [InlineData("LAP-021", "Laptop", "", "Category")]
    public async Task Rejects_blank_fields_with_a_message_per_field(
        string tag, string name, string category, string field)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/items",
            new CreateItemRequest { AssetTag = tag, Name = name, Category = category },
            Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        Assert.True(problem!.Errors.ContainsKey(field), $"Expected an error for {field}");
    }

    [Fact]
    public async Task Rejects_a_name_that_is_too_long()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/items",
            Projector("PROJ-099") with { Name = new string('x', Item.NameMaxLength + 1) },
            Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Searches_by_name_tag_or_category_and_hides_archived_items()
    {
        await CreateAsync(new CreateItemRequest { AssetTag = "SPK-001", Name = "JBL speaker", Category = "Audio" });
        await CreateAsync(new CreateItemRequest { AssetTag = "MIC-001", Name = "Wireless mic", Category = "Audio" });
        var old = await CreateAsync(new CreateItemRequest { AssetTag = "SPK-OLD", Name = "Old speaker", Category = "Audio" });

        await using (var db = factory.CreateDbContext())
        {
            var item = await db.Items.SingleAsync(i => i.Id == old.Id);
            item.Archived = true;
            await db.SaveChangesAsync();
        }

        var bySearch = await _client.GetFromJsonAsync<List<ItemResponse>>("/api/items?search=speaker", Json);
        Assert.Equal(["SPK-001"], bySearch!.Select(i => i.AssetTag));

        var byTag = await _client.GetFromJsonAsync<List<ItemResponse>>("/api/items?search=mic-0", Json);
        Assert.Equal(["MIC-001"], byTag!.Select(i => i.AssetTag));

        var withArchived = await _client.GetFromJsonAsync<List<ItemResponse>>(
            "/api/items?search=speaker&includeArchived=true", Json);
        Assert.Equal(2, withArchived!.Count);
    }

    [Fact]
    public async Task Returns_problem_details_for_an_unknown_item()
    {
        var response = await _client.GetAsync("/api/items/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Json);
        Assert.Equal("Item not found", problem!.Title);
    }

    [Fact]
    public async Task The_database_itself_rejects_duplicate_tags()
    {
        await using var db = factory.CreateDbContext();
        var now = DateTime.UtcNow;
        db.Items.Add(new Item { AssetTag = "CAM-001", Name = "Camera", Category = "Cameras", CreatedAt = now, UpdatedAt = now });
        db.Items.Add(new Item { AssetTag = "CAM-001", Name = "Camera 2", Category = "Cameras", CreatedAt = now, UpdatedAt = now });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Health_check_responds()
    {
        var response = await _client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
