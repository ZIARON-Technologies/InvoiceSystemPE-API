using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.VoidingCommunicationLine</c> (entidad <see cref="VoidingCommunicationLine"/>).
/// </summary>
public class VoidingCommunicationLineConfiguration : IEntityTypeConfiguration<VoidingCommunicationLine>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<VoidingCommunicationLine> builder)
    {
        builder.ToTable("VoidingCommunicationLine", "Billing");
        builder.Property(x => x.Reason).HasMaxLength(100).IsRequired();
        builder.HasOne(x => x.VoidingCommunication).WithMany(x => x.Details).HasForeignKey(x => x.VoidingCommunicationId);
        builder.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId);
        builder.HasIndex(x => new { x.VoidingCommunicationId, x.DocumentId }).IsUnique();
    }
}