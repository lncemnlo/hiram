using System.ComponentModel.DataAnnotations;
using Hiram.Api.Domain;

namespace Hiram.Api.Contracts;

public record CreateBorrowerRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Enter the borrower's name.")]
    [StringLength(Borrower.NameMaxLength, ErrorMessage = "Keep the name to 80 characters.")]
    public string Name { get; init; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Enter a department, like Science or IT.")]
    [StringLength(Borrower.DepartmentMaxLength, ErrorMessage = "Keep the department to 60 characters.")]
    public string Department { get; init; } = "";

    [StringLength(Borrower.ContactMaxLength, ErrorMessage = "Keep the contact to 80 characters.")]
    public string? Contact { get; init; }
}

public record BorrowerResponse(
    int Id,
    string Name,
    string Department,
    string? Contact,
    bool Archived,
    DateTime CreatedAt)
{
    public static BorrowerResponse From(Borrower borrower) => new(
        borrower.Id,
        borrower.Name,
        borrower.Department,
        borrower.Contact,
        borrower.Archived,
        borrower.CreatedAt);
}
