namespace NavajaSuiza.Core.Models;

/// <summary>Cuenta 2FA (TOTP) guardada por el usuario.</summary>
public sealed record TotpAccount
{
    public string Issuer { get; init; } = string.Empty;

    public string AccountName { get; init; } = string.Empty;

    /// <summary>Secreto en Base32 (RFC 4648).</summary>
    public string Secret { get; init; } = string.Empty;

    public TotpAlgorithm Algorithm { get; init; } = TotpAlgorithm.Sha1;

    public int Digits { get; init; } = 6;

    public int Period { get; init; } = 30;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Issuer) ? AccountName : $"{Issuer} · {AccountName}";
}
