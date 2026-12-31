using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Tabla <c>VerificationCode</c>: solo hash, vencimiento e intentos de cada código.</summary>
public class VerificationCodeConfiguration : IEntityTypeConfiguration<VerificationCode>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<VerificationCode> builder)
    {
        builder.ToTable("VerificationCode", "Security");
        builder.Property(x => x.Purpose).HasConversion<byte>();
        builder.Property(x => x.CodeHash).Ascii(200).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.Purpose, x.Expires });
        builder.HasOne(x => x.User).WithMany(x => x.VerificationCodes).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}