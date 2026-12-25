using IspManager.Domain.Common;

namespace IspManager.Domain.Network;
public static class MacAddressFormat
{
    public static string? Optional(string? value)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        var digits = trimmed.Replace(":", "").Replace("-", "").Replace(".", "");

        if (digits.Length != 12 || !digits.All(char.IsAsciiHexDigit))
        {
            throw new DomainException("MAC address must be 12 hexadecimal digits, for example AA:BB:CC:DD:EE:FF.");
        }

        digits = digits.ToUpperInvariant();

        return string.Join(':', Enumerable.Range(0, 6).Select(i => digits.Substring(i * 2, 2)));
    }
}