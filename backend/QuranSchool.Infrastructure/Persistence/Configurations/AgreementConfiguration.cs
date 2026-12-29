using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuranSchool.Domain.Entities;

namespace QuranSchool.Infrastructure.Persistence.Configurations;

public class ChildAgreementConfiguration : IEntityTypeConfiguration<ChildAgreement>
{
    public void Configure(EntityTypeBuilder<ChildAgreement> builder)
    {
        builder.Property(a => a.ChildName).HasMaxLength(ChildAgreement.MaxNameLength);

        builder.HasIndex(a => a.StudentId).IsUnique();

        builder.HasOne<User>().WithMany().HasForeignKey(a => a.ParentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AgreementDecisionConfiguration : IEntityTypeConfiguration<AgreementDecision>
{
    public void Configure(EntityTypeBuilder<AgreementDecision> builder)
    {
        builder.Property(d => d.Answer).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Language).HasMaxLength(5);

        // The history cannot be lost together with something else.
        builder.HasOne<ChildAgreement>().WithMany().HasForeignKey(d => d.AgreementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(d => d.ParentId).OnDelete(DeleteBehavior.Restrict);
    }
}
