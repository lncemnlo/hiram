using Hiram.Api.Domain;

namespace Hiram.Api.Tests;

/// <summary>The loan rules on their own, no database.</summary>
public class LoanRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 2, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_due_date_must_be_after_check_out_and_within_90_days()
    {
        Assert.Null(LoanRules.CheckDueDate(Now, Now.AddHours(1)));
        Assert.Null(LoanRules.CheckDueDate(Now, Now.AddDays(90)));
        Assert.NotNull(LoanRules.CheckDueDate(Now, Now));
        Assert.NotNull(LoanRules.CheckDueDate(Now, Now.AddDays(90).AddMinutes(1)));
    }

    [Fact]
    public void Only_good_unarchived_items_can_go_out()
    {
        Item Make(ItemCondition condition, bool archived = false) => new()
        {
            AssetTag = "PROJ-001", Name = "Projector", Category = "Projectors", Condition = condition, Archived = archived,
        };

        Assert.Null(LoanRules.CheckItemAvailable(Make(ItemCondition.Good)));
        Assert.Contains("needs repair", LoanRules.CheckItemAvailable(Make(ItemCondition.NeedsRepair)));
        Assert.Contains("retired", LoanRules.CheckItemAvailable(Make(ItemCondition.Retired)));
        Assert.Contains("archived", LoanRules.CheckItemAvailable(Make(ItemCondition.Good, archived: true)));
    }

    [Fact]
    public void Overdue_means_still_out_and_past_due()
    {
        Assert.True(LoanRules.IsOverdue(Now.AddMinutes(-1), null, Now));
        Assert.False(LoanRules.IsOverdue(Now.AddMinutes(1), null, Now));
        Assert.False(LoanRules.IsOverdue(Now.AddDays(-1), Now.AddDays(-2), Now));
    }
}
