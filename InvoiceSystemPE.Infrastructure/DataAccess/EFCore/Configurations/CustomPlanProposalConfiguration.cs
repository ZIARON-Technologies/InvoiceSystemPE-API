using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de propuestas personalizadas.</summary>
public sealed class CustomPlanProposalConfiguration : IEntityTypeConfiguration<CustomPlanProposal>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CustomPlanProposal> builder)
    {
        builder.ToTable("CustomPlanProposal", "Platform");
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.RenewalPrice).HasPrecision(18, 2);
        builder.Property(x => x.BasePlanCode).HasMaxLength(20).IsRequired();
        builder.Property(x => x.BasePlanName).HasMaxLength(60).IsRequired();
        builder.HasOne(x => x.BasePlan).WithMany().HasForeignKey(x => x.BasePlanId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Terms).HasMaxLength(2000).IsRequired();
        builder.HasOne(x => x.Request).WithMany(x => x.Proposals).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.RequestId, x.Version }).IsUnique();
        builder.HasIndex(x => x.RequestId).IsUnique().HasFilter("[ReplacedAt] IS NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_CustomPlanProposal_Limits", "[Price] >= 0 AND ([RenewalPrice] IS NULL OR [RenewalPrice] > 0) AND ([MaxCompanies] IS NULL OR [MaxCompanies] > 0) AND ([MaxUsers] IS NULL OR [MaxUsers] > 0) AND ([MaxDocuments] IS NULL OR [MaxDocuments] > 0)"));
    }
}