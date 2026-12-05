namespace InvoiceSystemPE.WebAPI.Controllers;

/// <summary>Archivo y condiciones confirmadas para registrar una transferencia.</summary>
public sealed class VoucherTransferenciaFormulario
{
    /// <summary>Imagen PNG o JPEG del comprobante.</summary>
    public IFormFile Archivo { get; set; }

    /// <summary>Confirmación expresa del propietario.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [System.ComponentModel.DataAnnotations.Required]
    public bool AceptaCondiciones { get; set; }

    /// <summary>Identificador público del destino bancario seleccionado.</summary>
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired]
    [System.ComponentModel.DataAnnotations.Required]
    public Guid DestinoId { get; set; }

    /// <summary>Condiciones de la orden expresadas como objeto JSON.</summary>
    public string CondicionesJson { get; set; }
}