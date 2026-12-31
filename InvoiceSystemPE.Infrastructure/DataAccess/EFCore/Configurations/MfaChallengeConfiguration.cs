using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Persistencia temporal de desafíos MFA previos a abrir una sesión.</summary>
public class MfaChallengeConfiguration : IEntityTypeConfiguration<MfaChallenge>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<MfaChallenge> builder)
    {
        builder.ToTable("MfaChallenge", "Security");
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.Expires });
        builder.HasOne(x => x.User).WithMany(x => x.MfaChallenges).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}