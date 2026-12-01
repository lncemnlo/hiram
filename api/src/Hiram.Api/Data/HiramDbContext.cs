using Hiram.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Hiram.Api.Data;

public class HiramDbContext(DbContextOptions<HiramDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>(item =>
        {
            item.ToTable("items");
            item.Property(i => i.AssetTag).HasMaxLength(Item.AssetTagMaxLength);
            item.Property(i => i.Name).HasMaxLength(Item.NameMaxLength);
            item.Property(i => i.Category).HasMaxLength(Item.CategoryMaxLength);
            item.Property(i => i.Notes).HasMaxLength(Item.NotesMaxLength);
            // Store the enum as readable text ("NeedsRepair"), not a number.
            item.Property(i => i.Condition).HasConversion<string>().HasMaxLength(20);
            item.HasIndex(i => i.AssetTag).IsUnique();
            item.ToTable(t =>
            {
                t.HasCheckConstraint("ck_items_asset_tag_not_blank", "LEN(LTRIM(RTRIM([AssetTag]))) > 0");
                t.HasCheckConstraint("ck_items_name_not_blank", "LEN(LTRIM(RTRIM([Name]))) > 0");
                t.HasCheckConstraint(
                    "ck_items_condition",
                    "[Condition] IN ('Good', 'NeedsRepair', 'Retired')");
            });
        });
    }
}
