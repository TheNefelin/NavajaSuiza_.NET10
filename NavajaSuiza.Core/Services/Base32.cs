using System.Text;

namespace NavajaSuiza.Core.Services;

/// <summary>Base32 (RFC 4648) sin dependencias, usado por los secretos TOTP.</summary>
public static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] Decode(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];

        var cleaned = new StringBuilder(input.Length);
        foreach (var c in input)
        {
            if (c is '=' or ' ' or '-')
                continue;

            cleaned.Append(char.ToUpperInvariant(c));
        }

        var bits = 0;
        var value = 0;
        var output = new List<byte>(cleaned.Length * 5 / 8);

        foreach (var c in cleaned.ToString())
        {
            var index = Alphabet.IndexOf(c);
            if (index < 0)
                throw new FormatException($"Carácter Base32 inválido: {c}");

            value = (value << 5) | index;
            bits += 5;

            if (bits < 8)
                continue;

            bits -= 8;
            output.Add((byte)((value >> bits) & 0xFF));
        }

        return output.ToArray();
    }

    public static string Encode(ReadOnlySpan<byte> data)
    {
        if (data.IsEmpty)
            return string.Empty;

        var builder = new StringBuilder((data.Length * 8 + 4) / 5);
        int bits = 0, value = 0;

        foreach (var b in data)
        {
            value = (value << 8) | b;
            bits += 8;

            while (bits >= 5)
            {
                bits -= 5;
                builder.Append(Alphabet[(value >> bits) & 0x1F]);
            }
        }

        if (bits > 0)
            builder.Append(Alphabet[(value << (5 - bits)) & 0x1F]);

        return builder.ToString();
    }
}
