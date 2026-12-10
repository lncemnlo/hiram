namespace Hiram.Api.Domain;

/// <summary>One check-out of one item to one borrower (F3, F4). Times are UTC (FR-09).</summary>
public class Loan
{
    public const int ReturnNoteMaxLength = 500;

    public int Id { get; set; }

    public int ItemId { get; set; }

    public Item Item { get; set; } = null!;

    public int BorrowerId { get; set; }

    public Borrower Borrower { get; set; } = null!;

    public DateTime CheckedOutAt { get; set; }

    public DateTime DueAt { get; set; }

    /// <summary>Null while the item is still out.</summary>
    public DateTime? ReturnedAt { get; set; }

    /// <summary>Optional condition note recorded on return, e.g. "Remote missing" (FR-07).</summary>
    public string? ReturnNote { get; set; }
}

/// <summary>The loan rules, kept free of the database so they can be unit tested.</summary>
public static class LoanRules
{
    /// <summary>FR-05: a loan can be at most 90 days long.</summary>
    public const int MaxLoanDays = 90;

    /// <summary>FR-05: null when the due date is fine, otherwise a message a custodian can act on.</summary>
    public static string? CheckDueDate(DateTime checkedOutAt, DateTime dueAt)
    {
        if (dueAt <= checkedOutAt)
        {
            return "Choose a due date in the future.";
        }
        if (dueAt > checkedOutAt.AddDays(MaxLoanDays))
        {
            return $"A loan can be at most {MaxLoanDays} days. Choose an earlier due date.";
        }
        return null;
    }

    /// <summary>FR-03: null when the item can go out, otherwise why it can't.</summary>
    public static string? CheckItemAvailable(Item item) => item switch
    {
        { Archived: true } => $"{item.AssetTag} is archived and can't be checked out.",
        { Condition: ItemCondition.Retired } => $"{item.AssetTag} is retired and can't be checked out.",
        { Condition: ItemCondition.NeedsRepair } => $"{item.AssetTag} needs repair and can't be checked out.",
        _ => null,
    };

    /// <summary>FR-06: still out and past its due time.</summary>
    public static bool IsOverdue(DateTime dueAt, DateTime? returnedAt, DateTime now) =>
        returnedAt is null && dueAt < now;
}
