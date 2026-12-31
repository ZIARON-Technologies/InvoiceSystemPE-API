using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restricciones de destinos bancarios de la plataforma.</summary>
public sealed class TransferDestinationConfiguration : IEntityTypeConfiguration<TransferDestination>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<TransferDestination> builder)
    {
        builder.ToTable("TransferDestination", "Platform");
        builder.Property(x => x.Entity).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Holder).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.AccountNumber).HasMaxLength(34).IsRequired();
        builder.Property(x => x.Cci).HasMaxLength(34);
        builder.Property(x => x.Active).IsConcurrencyToken();
        builder.HasOne(x => x.FinancialInstitution).WithMany().HasForeignKey(x => x.FinancialInstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
    }
}