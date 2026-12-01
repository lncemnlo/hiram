namespace Hiram.Api.Domain;

/// <summary>FR-03: only items in good condition can be checked out.</summary>
public enum ItemCondition
{
    Good,
    NeedsRepair,
    Retired,
}

/// <summary>A piece of shared equipment, e.g. "Epson projector", tag "PROJ-001".</summary>
public class Item
{
    public const int AssetTagMaxLength = 30;
    public const int NameMaxLength = 80;
    public const int CategoryMaxLength = 40;
    public const int NotesMaxLength = 500;

    public int Id { get; set; }

    /// <summary>Stored trimmed and in upper case, so "proj-001 " and "PROJ-001" are the same tag (FR-01).</summary>
    public required string AssetTag { get; set; }

    public required string Name { get; set; }

    public required string Category { get; set; }

    public ItemCondition Condition { get; set; } = ItemCondition.Good;

    public string? Notes { get; set; }

    /// <summary>FR-08: items with history are archived, not deleted.</summary>
    public bool Archived { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static string NormalizeTag(string tag) => tag.Trim().ToUpperInvariant();
}
