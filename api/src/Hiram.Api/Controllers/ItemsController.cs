using Hiram.Api.Contracts;
using Hiram.Api.Data;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Controllers;

[ApiController]
[Route("api/items")]
public class ItemsController(HiramDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Items, newest first. Search matches the name, asset tag or category.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<ItemResponse>> List(
        [FromQuery] string? search,
        [FromQuery] bool includeArchived = false,
        CancellationToken ct = default)
    {
        var query = db.Items.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(i => !i.Archived);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(i =>
                i.Name.Contains(term) || i.AssetTag.Contains(term) || i.Category.Contains(term));
        }
        var items = await query.OrderByDescending(i => i.CreatedAt).ThenByDescending(i => i.Id).ToListAsync(ct);
        return items.Select(ItemResponse.From).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ItemResponse>> Get(int id, CancellationToken ct)
    {
        var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, ct);
        return item is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: "It may have been removed.")
            : ItemResponse.From(item);
    }

    /// <summary>Every loan of one item, newest first (F6). Archived items keep their history.</summary>
    [HttpGet("{id:int}/loans")]
    public async Task<ActionResult<IReadOnlyList<LoanResponse>>> History(int id, CancellationToken ct)
    {
        if (!await db.Items.AnyAsync(i => i.Id == id, ct))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Item not found", detail: "It may have been removed.");
        }
        var now = clock.GetUtcNow().UtcDateTime;
        var loans = await db.Loans.AsNoTracking()
            .Include(l => l.Item)
            .Include(l => l.Borrower)
            .Where(l => l.ItemId == id)
            .OrderByDescending(l => l.CheckedOutAt)
            .ThenByDescending(l => l.Id)
            .ToListAsync(ct);
        return loans.Select(l => LoanResponse.From(l, now)).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<ItemResponse>> Create(CreateItemRequest request, CancellationToken ct)
    {
        var tag = Item.NormalizeTag(request.AssetTag);
        // [Required] lets "   " through; check the trimmed values too.
        if (tag.Length == 0)
        {
            ModelState.AddModelError(nameof(request.AssetTag), "Enter an asset tag, like PROJ-001.");
        }
        if (request.Name.Trim().Length == 0)
        {
            ModelState.AddModelError(nameof(request.Name), "Enter the item's name.");
        }
        if (request.Category.Trim().Length == 0)
        {
            ModelState.AddModelError(nameof(request.Category), "Choose a category.");
        }
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        // FR-01: one item per asset tag.
        if (await db.Items.AnyAsync(i => i.AssetTag == tag, ct))
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Asset tag already used",
                detail: $"Another item already has the tag {tag}. Check the label or use a different tag.");
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var item = new Item
        {
            AssetTag = tag,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Condition = request.Condition,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Items.Add(item);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = item.Id }, ItemResponse.From(item));
    }
}
