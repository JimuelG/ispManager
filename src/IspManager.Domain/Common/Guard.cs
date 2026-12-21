using System.Globalization;

namespace IspManager.Domain.Common;

public static class Guard
{
    public static string NotBlank(string? value, string displayName, int maxLength)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"{displayName} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{displayName} cannot be longer than {maxLength} characters.");
        }

        return trimmed;
    }

    public static T InRange<T>(T value, T min, T max, string displayName) where T : struct, IComparable<T>
    {
        if (value.CompareTo(min) < 0 || value.CompareTo(max) > 0)
        {
            throw new DomainException($"{displayName} must be between {min} and {max}.");
        }

        return value;
    }

    public static T AtLeast<T>(T value, T min, string displayName) where T : struct, IComparable<T>
    {
        if (value.CompareTo(min) < 0)
        {
            throw new DomainException($"{displayName} must be at least {min}.");
        }

        return value;
    }

    public static decimal Money(decimal value, decimal min, decimal max, string displayName)
    {
        if (value < min || value > max)
        {
            throw new DomainException(string.Create(
                CultureInfo.InvariantCulture,
                $"{displayName} must be between {min:0.00} and {max:0.00}."));
        }

        if (decimal.Round(value, 2) != value)
        {
            throw new DomainException($"{displayName} can have at most 2 decimal places.");
        }

        return value;
    }
}