using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe las solicitudes comerciales por cuenta y clave de operación.</summary>
public sealed class CustomPlanRequestConfiguration : IEntityTypeConfiguration<CustomPlanRequest>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<CustomPlanRequest> builder)
    {
        builder.ToTable("CustomPlanRequest", "Platform");
        builder.Property(x => x.Detail).HasMaxLength(1000);
        builder.Property(x => x.ClosingReason).HasMaxLength(500);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.AccountId, x.IdempotencyKey }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_CustomPlanRequest_Quantities", "[Companies] > 0 AND [Users] > 0 AND [MonthlyDocuments] > 0"));
    }
}