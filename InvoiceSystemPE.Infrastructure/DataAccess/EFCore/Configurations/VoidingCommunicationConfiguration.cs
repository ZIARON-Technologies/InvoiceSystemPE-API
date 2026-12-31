using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Configuración de la tabla <c>Billing.VoidingCommunication</c> (entidad <see cref="VoidingCommunication"/>).
/// </summary>
public class VoidingCommunicationConfiguration : IEntityTypeConfiguration<VoidingCommunication>
{

    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<VoidingCommunication> builder)
    {
        builder.ToTable("VoidingCommunication", "Billing");
        builder.Property(x => x.Identifier).Ascii(20).IsRequired();
        builder.Property(x => x.Ticket).Ascii(50);
        builder.Property(x => x.SunatCode).Ascii(10);
        builder.Property(x => x.SunatMessage).HasMaxLength(1000);
        builder.Property(x => x.XmlPath).HasMaxLength(300);
        builder.Property(x => x.CdrPath).HasMaxLength(300);
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => new { x.CompanyId, x.Identifier }).IsUnique();
        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });
    }
}