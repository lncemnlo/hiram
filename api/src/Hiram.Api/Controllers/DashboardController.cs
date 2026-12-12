using Hiram.Api.Contracts;
using Hiram.Api.Data;
using Hiram.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(HiramDbContext db, TimeProvider clock) : ControllerBase
{
    /// <summary>How many items can go out now, how many are out, and how many of those are overdue (F5).</summary>
    [HttpGet]
    public async Task<DashboardResponse> Get(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var open = db.Loans.Where(l => l.ReturnedAt == null);
        // Same rule as LoanRules.CheckItemAvailable, plus "not already out" (FR-03, FR-04).
        var available = await db.Items.CountAsync(
            i => !i.Archived && i.Condition == ItemCondition.Good && !open.Any(l => l.ItemId == i.Id), ct);
        var outCount = await open.CountAsync(ct);
        var overdue = await open.CountAsync(l => l.DueAt < now, ct);
        return new DashboardResponse(available, outCount, overdue);
    }
}
