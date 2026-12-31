using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe la correlación de sesiones de Izipay a un intento y una operación únicos.</summary>
public sealed class IzipaySessionConfiguration : IEntityTypeConfiguration<IzipaySession>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<IzipaySession> builder)
    {
        builder.ToTable("IzipaySession", "Platform");
        builder.Property(x => x.Transaction).HasMaxLength(40).IsUnicode(false).IsRequired();
        builder.Property(x => x.OrderNumber).HasMaxLength(15).IsUnicode(false).IsRequired();
        builder.HasIndex(x => x.Transaction).IsUnique();
        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.HasOne(x => x.PaymentAttempt).WithOne(x => x.IzipaySession).HasForeignKey<IzipaySession>(x => x.PaymentAttemptId).OnDelete(DeleteBehavior.Restrict);
    }
}