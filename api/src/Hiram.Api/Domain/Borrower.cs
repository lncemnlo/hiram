namespace Hiram.Api.Domain;

/// <summary>Someone who borrows equipment, e.g. a teacher or an employee (F2). No account in v1.</summary>
public class Borrower
{
    public const int NameMaxLength = 80;
    public const int DepartmentMaxLength = 60;
    public const int ContactMaxLength = 80;

    public int Id { get; set; }

    public required string Name { get; set; }

    /// <summary>e.g. "Science Department" or "IT".</summary>
    public required string Department { get; set; }

    /// <summary>Phone number or email, so the custodian can follow up on overdue items.</summary>
    public string? Contact { get; set; }

    /// <summary>FR-08: borrowers with loan history are archived, not deleted.</summary>
    public bool Archived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
