using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Task_Management.Domain.Entities;

namespace Task_Management.Infrastructure.Data.Configurations;

public class ChecklistItemConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> builder)
    {
        builder.Property(c => c.Text).IsRequired().HasMaxLength(ChecklistItemLimits.TextMaxLength);
        builder.HasIndex(c => new { c.TaskItemId, c.Order });

        // Deleting a task deletes its checklist.
        builder.HasOne(c => c.TaskItem)
            .WithMany(t => t.ChecklistItems)
            .HasForeignKey(c => c.TaskItemId)
            .OnDelete(DeleteBehavior.Cascade);

        // Deleting a user keeps the item, just forgets who ticked it.
        builder.HasOne(c => c.CompletedBy)
            .WithMany()
            .HasForeignKey(c => c.CompletedById)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
