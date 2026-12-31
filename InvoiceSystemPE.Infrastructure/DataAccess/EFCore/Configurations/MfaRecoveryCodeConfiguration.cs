using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia de códigos de recuperación MFA sin el valor original.</summary>
public class MfaRecoveryCodeConfiguration : IEntityTypeConfiguration<MfaRecoveryCode>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<MfaRecoveryCode> builder)
    {
        builder.ToTable("MfaRecoveryCode", "Security");
        builder.Property(x => x.CodeHash).Ascii(64).IsRequired();
        builder.HasIndex(x => x.CodeHash).IsUnique();
        builder.HasOne(x => x.User).WithMany(x => x.MfaRecoveryCodes).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}