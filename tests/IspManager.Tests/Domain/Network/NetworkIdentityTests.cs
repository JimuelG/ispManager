using IspManager.Domain.Common;
using IspManager.Domain.Network;

namespace IspManager.Tests.Domain.Network;

public class NetworkIdentityTests
{
    private const string BadIpMessage = "IP address must be a valid IPv4 address, for example 192.168.10.25.";
    private const string BadMacMessage = "MAC address must be 12 hexadecimal digits, for example AA:BB:CC:DD:EE:FF.";

    [Fact]
    public void Pppoe_trims_values_and_normalizes_the_mac_address()
    {
        var identity = NetworkIdentity.Pppoe(
            " juan.delacruz ", "enc-pw", " 10.10.10.25 ", "192.168.88.2", "aa-bb-cc-dd-ee-ff", " Tower 1 ");

        Assert.Equal(ConnectionType.Pppoe, identity.ConnectionType);
        Assert.Equal("juan.delacruz", identity.PppoeUsername);
        Assert.Equal("enc-pw", identity.PppoePasswordEncrypted);
        Assert.Equal("10.10.10.25", identity.IpAddress);
        Assert.Equal("192.168.88.2", identity.CpeIpAddress);
        Assert.Equal("AA:BB:CC:DD:EE:FF", identity.MacAddress);
        Assert.Equal("Tower 1", identity.RouterName);
    }

    [Fact]
    public void Pppoe_treats_blank_optional_details_as_not_set()
    {
        var identity = NetworkIdentity.Pppoe("juan", "enc-pw", " ", " ", " ", " ");

        Assert.Null(identity.IpAddress);
        Assert.Null(identity.CpeIpAddress);
        Assert.Null(identity.MacAddress);
        Assert.Null(identity.RouterName);
    }

    [Theory]
    [InlineData("", "enc-pw", "PPPoE username is required.")]
    [InlineData("juan", "  ", "PPPoE password is required.")]
    public void Pppoe_requires_a_username_and_a_password(string username, string passwordEncrypted, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(() => NetworkIdentity.Pppoe(username, passwordEncrypted));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void Pppoe_rejects_a_username_that_is_too_long()
    {
        var error = Assert.Throws<DomainException>(
            () => NetworkIdentity.Pppoe(new string('a', 65), "enc-pw"));

        Assert.Equal("PPPoE username cannot be longer than 64 characters.", error.Message);
    }

    [Fact]
    public void StaticIp_has_the_ip_address_and_no_pppoe_login()
    {
        var identity = NetworkIdentity.StaticIp("203.0.113.10", routerName: "Tower 2");

        Assert.Equal(ConnectionType.StaticIp, identity.ConnectionType);
        Assert.Equal("203.0.113.10", identity.IpAddress);
        Assert.Equal("Tower 2", identity.RouterName);
        Assert.Null(identity.PppoeUsername);
        Assert.Null(identity.PppoePasswordEncrypted);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void StaticIp_requires_an_ip_address(string? ipAddress)
    {
        var error = Assert.Throws<DomainException>(() => NetworkIdentity.StaticIp(ipAddress!));

        Assert.Equal("IP address is required.", error.Message);
    }

    [Theory]
    [InlineData("192.168.1")]
    [InlineData("256.1.1.1")]
    [InlineData("10.0.0.1/24")]
    [InlineData("::1")]
    [InlineData("abc")]
    [InlineData("1")]
    [InlineData("192.168.1.1.5")]
    public void StaticIp_rejects_anything_that_is_not_a_plain_ipv4_address(string ipAddress)
    {
        var error = Assert.Throws<DomainException>(() => NetworkIdentity.StaticIp(ipAddress));

        Assert.Equal(BadIpMessage, error.Message);
    }

    [Fact]
    public void Pppoe_rejects_a_bad_optional_ip_address()
    {
        var error = Assert.Throws<DomainException>(
            () => NetworkIdentity.Pppoe("juan", "enc-pw", ipAddress: "999.1.1.1"));

        Assert.Equal(BadIpMessage, error.Message);
    }

    [Fact]
    public void A_bad_cpe_ip_address_names_the_cpe_field()
    {
        var error = Assert.Throws<DomainException>(
            () => NetworkIdentity.Pppoe("juan", "enc-pw", cpeIpAddress: "192.168.1"));

        Assert.Equal("CPE IP address must be a valid IPv4 address, for example 192.168.10.25.", error.Message);
    }

    [Theory]
    [InlineData("aa:bb:cc:dd:ee:ff")]
    [InlineData("AA-BB-CC-DD-EE-FF")]
    [InlineData("aabb.ccdd.eeff")]
    [InlineData("AABBCCDDEEFF")]
    public void Mac_addresses_are_stored_as_uppercase_with_colons(string input)
    {
        var identity = NetworkIdentity.Pppoe("juan", "enc-pw", macAddress: input);

        Assert.Equal("AA:BB:CC:DD:EE:FF", identity.MacAddress);
    }

    [Theory]
    [InlineData("AA:BB:CC:DD:EE")]
    [InlineData("GG:BB:CC:DD:EE:FF")]
    [InlineData("AABBCCDDEEFF00")]
    public void Bad_mac_addresses_are_refused(string input)
    {
        var error = Assert.Throws<DomainException>(
            () => NetworkIdentity.Pppoe("juan", "enc-pw", macAddress: input));

        Assert.Equal(BadMacMessage, error.Message);
    }

    [Fact]
    public void Identities_with_the_same_values_are_equal()
    {
        var first = NetworkIdentity.Pppoe("juan", "enc-pw", macAddress: "aa:bb:cc:dd:ee:ff");
        var second = NetworkIdentity.Pppoe(" juan ", "enc-pw", macAddress: "AA-BB-CC-DD-EE-FF");

        Assert.Equal(first, second);
    }

    [Fact]
    public void Identities_with_different_values_are_not_equal()
    {
        var first = NetworkIdentity.Pppoe("juan", "enc-pw");
        var second = NetworkIdentity.Pppoe("maria", "enc-pw");

        Assert.NotEqual(first, second);
    }
}