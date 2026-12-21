using System.Globalization;
using IspManager.Domain.Common;

namespace IspManager.Tests.Domain.Common;

public class GuardMoneyTests
{
    private const string Name = "Monthly rate";

    // Attributes cannot hold decimal constants, so the theories pass text and we convert it here.
    private static decimal Amount(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("0.01")]
    [InlineData("1499.99")]
    [InlineData("1500")]
    [InlineData("1000000")]
    public void Money_accepts_amounts_in_range_with_at_most_two_decimals(string text) =>
        Assert.Equal(Amount(text), Guard.Money(Amount(text), 0.01m, 1_000_000m, Name));

    [Theory]
    [InlineData("0")]
    [InlineData("0.00")]
    [InlineData("-5")]
    [InlineData("1000000.01")]
    public void Money_rejects_amounts_outside_the_range(string text)
    {
        var error = Assert.Throws<DomainException>(
            () => Guard.Money(Amount(text), 0.01m, 1_000_000m, Name));

        Assert.Equal("Monthly rate must be between 0.01 and 1000000.00.", error.Message);
    }

    [Theory]
    [InlineData("10.001")]
    [InlineData("1499.999")]
    public void Money_rejects_more_than_two_decimal_places(string text)
    {
        var error = Assert.Throws<DomainException>(
            () => Guard.Money(Amount(text), 0.01m, 1_000_000m, Name));

        Assert.Equal("Monthly rate can have at most 2 decimal places.", error.Message);
    }
}