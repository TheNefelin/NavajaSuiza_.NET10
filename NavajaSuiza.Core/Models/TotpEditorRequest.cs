namespace NavajaSuiza.Core.Models;

/// <summary>Parámetro del formulario 2FA: alta prellenada (QR) o edición de una cuenta existente.</summary>
public sealed record TotpEditorRequest(TotpAccount Account, bool IsEdit);
