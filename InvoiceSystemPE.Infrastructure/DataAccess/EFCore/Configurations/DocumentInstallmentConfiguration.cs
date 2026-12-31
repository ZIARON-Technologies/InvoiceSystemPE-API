using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.DocumentInstallment</c> (entidad <see cref="DocumentInstallment"/>).
/// </summary>
public class DocumentInstallmentConfiguration : IEntityTypeConfiguration<DocumentInstallment>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DocumentInstallment> builder)
    {
        builder.ToTable("DocumentInstallment", "Billing");
        builder.HasOne(x => x.Document).WithMany(x => x.Installments).HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.DocumentId, x.Number }).IsUnique();
    }
}