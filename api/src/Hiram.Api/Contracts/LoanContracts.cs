using System.ComponentModel.DataAnnotations;
using Hiram.Api.Domain;

namespace Hiram.Api.Contracts;

public record CheckOutRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose an item.")]
    public int ItemId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a borrower.")]
    public int BorrowerId { get; init; }

    /// <summary>With an offset (e.g. "2026-12-12T17:00:00+08:00"), so it's clear which time is meant.</summary>
    [Required(ErrorMessage = "Choose a due date.")]
    public DateTimeOffset? DueAt { get; init; }
}

public record ReturnRequest
{
    [StringLength(Loan.ReturnNoteMaxLength, ErrorMessage = "Keep the note to 500 characters.")]
    public string? Note { get; init; }
}

public record LoanResponse(
    int Id,
    int ItemId,
    string AssetTag,
    string ItemName,
    int BorrowerId,
    string BorrowerName,
    string Department,
    DateTime CheckedOutAt,
    DateTime DueAt,
    DateTime? ReturnedAt,
    string? ReturnNote,
    bool Overdue)
{
    public static LoanResponse From(Loan loan, DateTime now) => new(
        loan.Id,
        loan.ItemId,
        loan.Item.AssetTag,
        loan.Item.Name,
        loan.BorrowerId,
        loan.Borrower.Name,
        loan.Borrower.Department,
        Utc(loan.CheckedOutAt),
        Utc(loan.DueAt),
        loan.ReturnedAt is { } returned ? Utc(returned) : null,
        loan.ReturnNote,
        LoanRules.IsOverdue(loan.DueAt, loan.ReturnedAt, now));

    /// <summary>SQL Server hands back "unspecified" times; they are stored as UTC (FR-09), so say so ("Z").</summary>
    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
