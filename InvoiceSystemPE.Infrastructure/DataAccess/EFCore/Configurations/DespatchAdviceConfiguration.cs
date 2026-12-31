using InvoiceSystemPE.Domain.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvoiceSystemPE.Infrastructure.DataAccess.EFCore.Configurations;

/// <summary>
/// Persistencia de la GRE, aislada por empresa y con numeración única por tipo y serie.
/// </summary>
public class DespatchAdviceConfiguration : IEntityTypeConfiguration<DespatchAdvice>
{
    /// <summary>
    /// Ejecuta la operación correspondiente.
    /// </summary>
    /// <param name="builder">Valor de entrada 'builder'.</param>
    public void Configure(EntityTypeBuilder<DespatchAdvice> builder)
    {
        builder.ToTable("DespatchAdvice", "Billing");
        builder.Property(x => x.Series).FixedCode(4);
        builder.Property(x => x.TransferReason).FixedCode(2);
        builder.Property(x => x.ReasonDescription).Ascii(100);
        builder.Property(x => x.Observations).Ascii(250);
        builder.Property(x => x.TransportMode).FixedCode(2);
        builder.Property(x => x.RecipientDocumentType).FixedCode(1);
        builder.Property(x => x.RecipientDocumentNumber).Ascii(20).IsRequired();
        builder.Property(x => x.RecipientName).Ascii(300).IsRequired();
        builder.Property(x => x.DepartureAddress).Ascii(500).IsRequired();
        builder.Property(x => x.DepartureUbigeo).FixedCode(6);
        builder.Property(x => x.ArrivalAddress).Ascii(500).IsRequired();
        builder.Property(x => x.ArrivalUbigeo).FixedCode(6);
        builder.Property(x => x.CarrierRuc).Ascii(11);
        builder.Property(x => x.CarrierLegalName).Ascii(300);
        builder.Property(x => x.CarrierMtcRecord).Ascii(20);
        builder.Property(x => x.ProviderDocumentType).OptionalFixedCode(1);
        builder.Property(x => x.ProviderDocumentNumber).Ascii(20);
        builder.Property(x => x.ProviderName).Ascii(300);
        builder.Property(x => x.BuyerDocumentType).OptionalFixedCode(1);
        builder.Property(x => x.BuyerDocumentNumber).Ascii(20);
        builder.Property(x => x.BuyerName).Ascii(300);
        builder.Property(x => x.SenderDocumentType).OptionalFixedCode(1);
        builder.Property(x => x.SenderDocumentNumber).Ascii(20);
        builder.Property(x => x.SenderName).Ascii(300);
        builder.Property(x => x.FreightPayer).Ascii(15);
        builder.Property(x => x.PayerDocumentType).OptionalFixedCode(1);
        builder.Property(x => x.PayerDocumentNumber).Ascii(20);
        builder.Property(x => x.PayerName).Ascii(300);
        builder.Property(x => x.DepartureEstablishmentCode).OptionalFixedCode(4);
        builder.Property(x => x.ArrivalEstablishmentCode).OptionalFixedCode(4);
        builder.Property(x => x.VehiclePlate).Ascii(10);
        builder.Property(x => x.DriverDocumentType).OptionalFixedCode(1);
        builder.Property(x => x.DriverDocumentNumber).Ascii(20);
        builder.Property(x => x.DriverNames).Ascii(250);
        builder.Property(x => x.DriverSurnames).Ascii(250);
        builder.Property(x => x.DriverLicense).Ascii(30);
        builder.Property(x => x.GrossWeight).HasPrecision(18, 3);
        builder.Property(x => x.WeightUnit).FixedCode(3).IsRequired();
        builder.Property(x => x.HashCode).Ascii(200);
        builder.Property(x => x.XmlPath).Ascii(500);
        builder.Property(x => x.CdrPath).Ascii(500);
        builder.Property(x => x.PdfPath).Ascii(500);
        builder.Property(x => x.SunatCode).Ascii(20);
        builder.Property(x => x.SunatMessage).Ascii(1000);
        builder.Property(x => x.SunatTicket).Ascii(50);
        builder.Property(x => x.IdempotencyKey).Ascii(80);
        builder.Property(x => x.IdempotencyFingerprint).Ascii(64);
        builder.Property(x => x.QrLink).Ascii(500);
        builder.Property(x => x.RowVersion).IsRowVersion().IsRequired();
        builder.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId);
        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Type, x.Series, x.Number }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.IdempotencyKey }).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
    }
}