namespace InvoiceSystemPE.Application.MyProfile;

/// <summary>
/// Datos del perfil que el usuario puede editar.
/// </summary>
/// <param name="Names">Nombres.</param>
/// <param name="PaternalSurname">Apellido paterno.</param>
/// <param name="MaternalSurname">Apellido materno.</param>
/// <param name="Phone">Teléfono.</param>
/// <param name="Language">Idioma preferido (BCP 47).</param>
public sealed record ProfileData(string Names, string PaternalSurname, string MaternalSurname, string Phone, string Language = null);