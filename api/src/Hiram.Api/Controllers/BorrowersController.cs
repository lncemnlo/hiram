using Hiram.Api.Contracts;
using Hiram.Api.Data;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Controllers;

[ApiController]
[Route("api/borrowers")]
public class BorrowersController(HiramDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>Borrowers by name. Search matches the name or the department.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<BorrowerResponse>> List(
        [FromQuery] string? search,
        [FromQuery] bool includeArchived = false,
        CancellationToken ct = default)
    {
        var query = db.Borrowers.AsNoTracking();
        if (!includeArchived)
        {
            query = query.Where(b => !b.Archived);
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b => b.Name.Contains(term) || b.Department.Contains(term));
        }
        var borrowers = await query.OrderBy(b => b.Name).ThenBy(b => b.Id).ToListAsync(ct);
        return borrowers.Select(BorrowerResponse.From).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BorrowerResponse>> Get(int id, CancellationToken ct)
    {
        var borrower = await db.Borrowers.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);
        return borrower is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Borrower not found", detail: "They may have been removed.")
            : BorrowerResponse.From(borrower);
    }

    [HttpPost]
    public async Task<ActionResult<BorrowerResponse>> Create(CreateBorrowerRequest request, CancellationToken ct)
    {
        // [Required] lets "   " through; check the trimmed values too.
        if (request.Name.Trim().Length == 0)
        {
            ModelState.AddModelError(nameof(request.Name), "Enter the borrower's name.");
        }
        if (request.Department.Trim().Length == 0)
        {
            ModelState.AddModelError(nameof(request.Department), "Enter a department, like Science or IT.");
        }
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var borrower = new Borrower
        {
            Name = request.Name.Trim(),
            Department = request.Department.Trim(),
            Contact = string.IsNullOrWhiteSpace(request.Contact) ? null : request.Contact.Trim(),
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.Borrowers.Add(borrower);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = borrower.Id }, BorrowerResponse.From(borrower));
    }
}
