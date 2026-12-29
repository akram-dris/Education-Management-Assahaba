using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Infrastructure.Persistence.Configurations;

public class ActivityEntryConfiguration : IEntityTypeConfiguration<ActivityEntry>
{
    public void Configure(EntityTypeBuilder<ActivityEntry> builder)
    {
        builder.Property(e => e.AdminName).HasMaxLength(100);
        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Kind).HasMaxLength(30);
        builder.Property(e => e.Name).HasMaxLength(ActivityEntry.MaxNameLength);
        builder.Property(e => e.Fields).HasMaxLength(ActivityEntry.MaxFieldsLength);
        builder.HasIndex(e => e.At);
        builder.HasIndex(e => e.StudentId);
    }
}
