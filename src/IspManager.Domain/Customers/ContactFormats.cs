using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;

public static class ContactFormats
{
    public const int EmailMaxLength = 254;

    public static string Mobile(string? value, string displayName)
    {
        var trimmed = value?.Trim();
        
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"{displayName} is required.");
        }

        return TryNormalizeMobile(trimmed)
            ?? throw new DomainException($"{displayName} must be a valid Philippine mobile number, for example 0917 123 4567.");
    }

    public static string? OptionalMobile(string? value, string displayName) =>
        string.IsNullOrWhiteSpace(value) ? null : Mobile(value, displayName);

    public static string? OptionalEmail(string? value, string displayName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > EmailMaxLength)
        {
            throw new DomainException($"{displayName} cannot be longer than {EmailMaxLength} characters.");
        }

        if (!LooksLikeEmail(trimmed))
        {
            throw new DomainException($"{displayName} must be a valid email address, for example name@example.com.");
        }

        return trimmed;
    }

    private static string? TryNormalizeMobile(string text)
    {
        var onlyAllowedCharacters = text.All(c => char.IsAsciiDigit(c) || c is ' ' or '-' or '(' or ')' or '+');

        if (!onlyAllowedCharacters)
        {
            return null;
        }

        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length == 11 && digits.StartsWith("09", StringComparison.Ordinal))
        {
            return digits;
        }

        if (digits.Length == 12 && digits.StartsWith("639", StringComparison.Ordinal))
        {
            return "0" + digits[2..];
        }

        return null;
    }

    private static bool LooksLikeEmail(string text)
    {
        var at = text.IndexOf('@');

        if (at <= 0 || at != text.LastIndexOf('@') || text.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var domain = text[(at + 1)..];

        return domain.Contains('.')
            && !domain.StartsWith('.')
            && !domain.EndsWith('.')
            && !domain.Contains("..", StringComparison.Ordinal);
    }
}