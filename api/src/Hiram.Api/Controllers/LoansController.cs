using Hiram.Api.Contracts;
using Hiram.Api.Data;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Controllers;

[ApiController]
[Route("api/loans")]
public class LoansController(HiramDbContext db, TimeProvider clock) : ControllerBase
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    private IQueryable<Loan> Loans => db.Loans.AsNoTracking().Include(l => l.Item).Include(l => l.Borrower);

    /// <summary>
    /// Loans, newest first. <c>overdue=true</c> gives open loans past their due time, most overdue
    /// first (FR-06); <c>open=true</c> gives every loan still out.
    /// </summary>
    [HttpGet]
    public async Task<IReadOnlyList<LoanResponse>> List(
        [FromQuery] bool overdue = false,
        [FromQuery] bool open = false,
        [FromQuery] int? itemId = null,
        [FromQuery] int? borrowerId = null,
        CancellationToken ct = default)
    {
        var now = Now;
        var query = Loans;
        if (open || overdue)
        {
            query = query.Where(l => l.ReturnedAt == null);
        }
        if (overdue)
        {
            query = query.Where(l => l.DueAt < now);
        }
        if (itemId is { } item)
        {
            query = query.Where(l => l.ItemId == item);
        }
        if (borrowerId is { } borrower)
        {
            query = query.Where(l => l.BorrowerId == borrower);
        }
        query = overdue
            ? query.OrderBy(l => l.DueAt).ThenBy(l => l.Id)
            : query.OrderByDescending(l => l.CheckedOutAt).ThenByDescending(l => l.Id);
        var loans = await query.ToListAsync(ct);
        return loans.Select(l => LoanResponse.From(l, now)).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanResponse>> Get(int id, CancellationToken ct)
    {
        var loan = await Loans.FirstOrDefaultAsync(l => l.Id == id, ct);
        return loan is null ? LoanNotFound() : LoanResponse.From(loan, Now);
    }

    /// <summary>Check an item out to a borrower (F3).</summary>
    [HttpPost]
    public async Task<ActionResult<LoanResponse>> CheckOut(CheckOutRequest request, CancellationToken ct)
    {
        var now = Now;
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == request.ItemId, ct);
        var borrower = await db.Borrowers.FirstOrDefaultAsync(b => b.Id == request.BorrowerId, ct);
        if (item is null)
        {
            ModelState.AddModelError(nameof(request.ItemId), "That item doesn't exist. It may have been removed.");
        }
        if (borrower is null)
        {
            ModelState.AddModelError(nameof(request.BorrowerId), "That borrower doesn't exist. They may have been removed.");
        }
        else if (borrower.Archived)
        {
            ModelState.AddModelError(nameof(request.BorrowerId), $"{borrower.Name} is archived and can't borrow items.");
        }
        var dueAt = request.DueAt!.Value.UtcDateTime;
        if (LoanRules.CheckDueDate(now, dueAt) is { } dueError)
        {
            ModelState.AddModelError(nameof(request.DueAt), dueError);
        }
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (LoanRules.CheckItemAvailable(item!) is { } unavailable)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Item can't be checked out", detail: unavailable);
        }
        if (await AlreadyOut(item!, ct) is { } alreadyOut)
        {
            return alreadyOut;
        }

        var loan = new Loan { ItemId = item!.Id, BorrowerId = borrower!.Id, CheckedOutAt = now, DueAt = dueAt };
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Someone checked the same item out a moment ago (the unique index caught it).
            db.Entry(loan).State = EntityState.Detached;
            if (await AlreadyOut(item, ct) is { } conflict)
            {
                return conflict;
            }
            throw;
        }

        loan.Item = item;
        loan.Borrower = borrower;
        return CreatedAtAction(nameof(Get), new { id = loan.Id }, LoanResponse.From(loan, now));
    }

    /// <summary>Return an item and close its loan, with an optional condition note (F4, FR-07).</summary>
    [HttpPost("{id:int}/return")]
    public async Task<ActionResult<LoanResponse>> Return(
        int id,
        [FromBody(EmptyBodyBehavior = Microsoft.AspNetCore.Mvc.ModelBinding.EmptyBodyBehavior.Allow)] ReturnRequest? request,
        CancellationToken ct)
    {
        var loan = await db.Loans.Include(l => l.Item).Include(l => l.Borrower).FirstOrDefaultAsync(l => l.Id == id, ct);
        if (loan is null)
        {
            return LoanNotFound();
        }
        if (loan.ReturnedAt is { } returnedAt)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Already returned",
                detail: $"{loan.Item.AssetTag} was already returned on {Philippine(returnedAt)}.");
        }

        var now = Now;
        loan.ReturnedAt = now;
        loan.ReturnNote = string.IsNullOrWhiteSpace(request?.Note) ? null : request.Note.Trim();
        await db.SaveChangesAsync(ct);
        return LoanResponse.From(loan, now);
    }

    private async Task<ActionResult?> AlreadyOut(Item item, CancellationToken ct)
    {
        var open = await Loans.FirstOrDefaultAsync(l => l.ItemId == item.Id && l.ReturnedAt == null, ct);
        return open is null
            ? null
            : Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Item is already out",
                detail: $"{item.AssetTag} is already out with {open.Borrower.Name}, due {Philippine(open.DueAt)}. Record the return first.");
    }

    private ObjectResult LoanNotFound() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Loan not found", detail: "It may have been removed.");

    /// <summary>FR-09: times are shown in Philippine time (UTC+8, no daylight saving).</summary>
    private static string Philippine(DateTime utc) => utc.AddHours(8).ToString("MMM d, yyyy h:mm tt");
}
