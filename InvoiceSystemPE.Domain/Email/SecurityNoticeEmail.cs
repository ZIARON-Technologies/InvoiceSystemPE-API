using InvoiceSystemPE.Common.Enums;

namespace InvoiceSystemPE.Domain.Email;

/// <summary>Aviso de un cambio de seguridad de la cuenta.</summary>
/// <param name="Recipient">Correo de destino.</param>
/// <param name="Name">Nombre con el que se saluda.</param>
/// <param name="Type">Qué cambió.</param>
/// <param name="DateUtc">Cuándo ocurrió (UTC; la plantilla lo muestra en hora de Perú).</param>
/// <param name="Ip">IP desde la que ocurrió, si se conoce.</param>
/// <param name="Browser">Navegador o equipo, si se conoce.</param>
public sealed record SecurityNoticeEmail(string Recipient, string Name, SecurityNoticeType Type, DateTime DateUtc, string Ip, string Browser) : EmailMessage(Recipient, Name);