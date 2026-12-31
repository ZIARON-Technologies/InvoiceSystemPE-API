namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Archivo y condiciones confirmadas para registrar una transferencia.</summary>
public sealed class TransferVoucherForm
{
    /// <summary>Imagen PNG o JPEG del comprobante.</summary>
    public IFormFile File { get; set; }

    /// <summary>Confirmación expresa del propietario.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [System.ComponentModel.DataAnnotations.Required]
    public bool AcceptsTerms { get; set; }

    /// <summary>Identificador público del destino bancario seleccionado.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [System.ComponentModel.DataAnnotations.Required]
    public Guid DestinationId { get; set; }

    /// <summary>Condiciones de la orden expresadas como objeto JSON.</summary>
    public string JsonTerms { get; set; }
}