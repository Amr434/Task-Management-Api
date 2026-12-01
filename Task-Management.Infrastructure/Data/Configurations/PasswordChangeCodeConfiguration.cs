using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Task_Management.Domain.Entities;

namespace Task_Management.Infrastructure.Data.Configurations;

public class PasswordChangeCodeConfiguration : IEntityTypeConfiguration<PasswordChangeCode>
{
    public void Configure(EntityTypeBuilder<PasswordChangeCode> builder)
    {
        // SHA-256 as hex = 64 characters.
        builder.Property(c => c.CodeHash).IsRequired().HasMaxLength(64);
        builder.HasIndex(c => new { c.UserId, c.UsedAtUtc });

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
