using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.Services;

/// <summary>Parsea URIs <c>otpauth://totp</c> (formato Google Authenticator Key URI).</summary>
public static class OtpauthUri
{
    public static bool TryParse(string? input, out TotpAccount account)
    {
        account = new TotpAccount();

        if (string.IsNullOrWhiteSpace(input))
            return false;

        if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, "otpauth", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(uri.Host, "totp", StringComparison.OrdinalIgnoreCase))
            return false;

        var label = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
        var issuerFromLabel = string.Empty;
        var accountName = label;

        var separator = label.IndexOf(':');
        if (separator >= 0)
        {
            issuerFromLabel = label[..separator].Trim();
            accountName = label[(separator + 1)..].Trim();
        }

        var parameters = ParseQuery(uri.Query);

        if (!parameters.TryGetValue("secret", out var secret))
            return false;

        byte[] secretBytes;
        try
        {
            secretBytes = Base32.Decode(secret);
        }
        catch (FormatException)
        {
            return false;
        }

        if (secretBytes.Length == 0)
            return false;

        var issuer = parameters.TryGetValue("issuer", out var issuerParam) && !string.IsNullOrWhiteSpace(issuerParam)
            ? issuerParam.Trim()
            : issuerFromLabel;

        var algorithm = (parameters.TryGetValue("algorithm", out var algorithmText)
                ? algorithmText.ToUpperInvariant()
                : "SHA1") switch
        {
            "SHA256" => TotpAlgorithm.Sha256,
            "SHA512" => TotpAlgorithm.Sha512,
            _ => TotpAlgorithm.Sha1
        };

        var digits = parameters.TryGetValue("digits", out var digitsText) && int.TryParse(digitsText, out var parsedDigits)
            ? parsedDigits
            : 6;

        var period = parameters.TryGetValue("period", out var periodText) && int.TryParse(periodText, out var parsedPeriod)
            ? parsedPeriod
            : 30;

        if (digits is < 6 or > 10 || period <= 0)
            return false;

        account = new TotpAccount
        {
            Issuer = issuer,
            AccountName = accountName,
            Secret = secret.ToUpperInvariant(),
            Algorithm = algorithm,
            Digits = digits,
            Period = period
        };

        return true;
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(query))
            return result;

        foreach (var pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=');
            var key = separator >= 0 ? pair[..separator] : pair;
            var value = separator >= 0 ? pair[(separator + 1)..] : string.Empty;

            result[Uri.UnescapeDataString(key)] = Uri.UnescapeDataString(value);
        }

        return result;
    }
}
