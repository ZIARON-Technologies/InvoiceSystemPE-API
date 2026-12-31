using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>Restringe una reserva de renovación por período original.</summary>
public sealed class RenewalReservationConfiguration : IEntityTypeConfiguration<RenewalReservation>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<RenewalReservation> builder)
    {
        builder.ToTable("RenewalReservation", "Platform");
        builder.Property(x => x.PeriodPrice).HasPrecision(18, 2);
        builder.Property(x => x.Discount).HasPrecision(18, 2);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RenewalAuthorization).WithMany().HasForeignKey(x => x.RenewalAuthorizationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SourcePeriod).WithMany().HasForeignKey(x => x.SourcePeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PaymentAttempt).WithMany().HasForeignKey(x => x.PaymentAttemptId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => x.SourcePeriodId).IsUnique();
        builder.HasIndex(x => x.PaymentAttemptId).IsUnique().HasFilter("[PaymentAttemptId] IS NOT NULL");
        builder.ToTable(t => t.HasCheckConstraint("CK_RenewalReservation_Amounts", "[PeriodPrice] > 0 AND [Discount] >= 0 AND [Amount] >= 0 AND [Amount] = [PeriodPrice] - [Discount] AND [ProposedEnd] > [ProposedStart]"));
    }
}