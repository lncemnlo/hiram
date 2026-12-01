using System.ComponentModel.DataAnnotations;
using Hiram.Api.Domain;

namespace Hiram.Api.Contracts;

public record CreateItemRequest
{
    [Required(AllowEmptyStrings = false, ErrorMessage = "Enter an asset tag, like PROJ-001.")]
    [StringLength(Item.AssetTagMaxLength, ErrorMessage = "Keep the asset tag to 30 characters.")]
    public string AssetTag { get; init; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Enter the item's name.")]
    [StringLength(Item.NameMaxLength, ErrorMessage = "Keep the name to 80 characters.")]
    public string Name { get; init; } = "";

    [Required(AllowEmptyStrings = false, ErrorMessage = "Choose a category.")]
    [StringLength(Item.CategoryMaxLength, ErrorMessage = "Keep the category to 40 characters.")]
    public string Category { get; init; } = "";

    public ItemCondition Condition { get; init; } = ItemCondition.Good;

    [StringLength(Item.NotesMaxLength, ErrorMessage = "Keep the notes to 500 characters.")]
    public string? Notes { get; init; }
}

public record ItemResponse(
    int Id,
    string AssetTag,
    string Name,
    string Category,
    ItemCondition Condition,
    string? Notes,
    bool Archived,
    DateTime CreatedAt)
{
    public static ItemResponse From(Item item) => new(
        item.Id,
        item.AssetTag,
        item.Name,
        item.Category,
        item.Condition,
        item.Notes,
        item.Archived,
        item.CreatedAt);
}
