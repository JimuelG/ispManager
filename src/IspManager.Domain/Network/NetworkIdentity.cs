using IspManager.Domain.Common;
using System.Net;
using System.Net.Sockets;

namespace IspManager.Domain.Network;

public sealed record NetworkIdentity
{
    public const int PppoeUsernameMaxLength = 64;
    public const int EncryptedPasswordMaxLength = 500;
    public const int RouterNameMaxLength = 100;

    private NetworkIdentity()
    {

    }

    public ConnectionType ConnectionType { get; private init; }
    public string? PppoeUsername { get; private init; }
    public string? PppoePasswordEncrypted { get; private init; }
    public string? IpAddress { get; private init; }
    public string? CpeIpAddress { get; private init; }
    public string? MacAddress { get; private init; }
    public string? RouterName { get; private init; }

    public static NetworkIdentity Pppoe(
        string username,
        string passwordEncrypted,
        string? ipAddress = null,
        string? cpeIpAddress = null,
        string? macAddress = null,
        string? routerName = null) => new()
        {
            ConnectionType = ConnectionType.Pppoe,
            PppoeUsername = Guard.NotBlank(username, "PPPoE username", PppoeUsernameMaxLength),
            PppoePasswordEncrypted = Guard.NotBlank(passwordEncrypted, "PPPoE password", EncryptedPasswordMaxLength),
            IpAddress = OptionalIp(ipAddress, "IP address"),
            CpeIpAddress = OptionalIp(cpeIpAddress, "CPE IP address"),
            MacAddress = OptionalMac(macAddress),
            RouterName = OptionalText(routerName, "Router name", RouterNameMaxLength),
        };

    public static NetworkIdentity StaticIp(
        string ipAddress,
        string? cpeIpAddress = null,
        string? macAddress = null,
        string? routerName = null) => new()
        {
            ConnectionType = ConnectionType.StaticIp,
            IpAddress = RequiredIp(ipAddress, "IP address"),
            CpeIpAddress = OptionalIp(cpeIpAddress, "CPE IP address"),
            MacAddress = OptionalMac(macAddress),
            RouterName = OptionalText(routerName, "Router name", RouterNameMaxLength),
        };

    private static string RequiredIp(string? value, string displayName) =>
        OptionalIp(value, displayName) ?? throw new DomainException($"{displayName} is required.");

    private static string? OptionalIp(string? value, string displayName)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return IsPlainIPv4(trimmed)
            ? trimmed
            : throw new DomainException($"{displayName} must be a valid IPv4 address, for example 192.168.10.25.");
    }

    private static bool IsPlainIPv4(string text) =>
        IPAddress.TryParse(text, out var address)
        && address.AddressFamily == AddressFamily.InterNetwork
        && address.ToString() == text;

    private static string? OptionalMac(string? value)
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

    private static string? OptionalText(string? value, string displayName, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : Guard.NotBlank(value, displayName, maxLength);
}