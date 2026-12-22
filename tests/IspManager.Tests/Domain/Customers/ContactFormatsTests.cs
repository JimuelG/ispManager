using IspManager.Domain.Common;
using IspManager.Domain.Customers;

namespace IspManager.Tests.Domain.Customers;

public class ContactFormatsTests
{
    private const string MobileName = "Mobile number";
    private const string EmailName = "Email";

    [Theory]
    [InlineData("09171234567")]
    [InlineData("0917 123 4567")]
    [InlineData("0917-123-4567")]
    [InlineData("(0917) 123-4567")]
    [InlineData("+63 917 123 4567")]
    [InlineData("639171234567")]
    public void Mobile_accepts_common_formats_and_stores_the_09_form(string input) =>
        Assert.Equal("09171234567", ContactFormats.Mobile(input, MobileName));

    [Theory]
    [InlineData("12345")]
    [InlineData("08171234567")]
    [InlineData("0917123456")]
    [InlineData("091712345678")]
    [InlineData("63917123456")]
    [InlineData("0917abc4567")]
    public void Mobile_rejects_anything_else(string input)
    {
        var error = Assert.Throws<DomainException>(() => ContactFormats.Mobile(input, MobileName));

        Assert.Equal(
            "Mobile number must be a valid Philippine mobile number, for example 0917 123 4567.",
            error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Mobile_is_required(string? input)
    {
        var error = Assert.Throws<DomainException>(() => ContactFormats.Mobile(input, MobileName));

        Assert.Equal("Mobile number is required.", error.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void OptionalMobile_returns_null_when_blank(string? input) =>
        Assert.Null(ContactFormats.OptionalMobile(input, "Second mobile number"));

    [Fact]
    public void OptionalMobile_normalizes_a_value_that_is_given() =>
        Assert.Equal("09171234567", ContactFormats.OptionalMobile("+63 917 123 4567", "Second mobile number"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OptionalEmail_returns_null_when_blank(string? input) =>
        Assert.Null(ContactFormats.OptionalEmail(input, EmailName));

    [Fact]
    public void OptionalEmail_trims_the_value() =>
        Assert.Equal("ana@example.com", ContactFormats.OptionalEmail("  ana@example.com ", EmailName));

    [Fact]
    public void OptionalEmail_accepts_subdomains() =>
        Assert.Equal("ana.cruz@mail.example.ph", ContactFormats.OptionalEmail("ana.cruz@mail.example.ph", EmailName));

    [Theory]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("@example.com")]
    [InlineData("ana@example")]
    [InlineData("ana@@example.com")]
    [InlineData("ana @example.com")]
    [InlineData("Ana <ana@example.com>")]
    public void OptionalEmail_rejects_invalid_addresses(string input)
    {
        var error = Assert.Throws<DomainException>(() => ContactFormats.OptionalEmail(input, EmailName));

        Assert.Equal("Email must be a valid email address, for example name@example.com.", error.Message);
    }

    [Fact]
    public void OptionalEmail_rejects_an_address_that_is_too_long()
    {
        var tooLong = new string('a', 250) + "@x.com";

        var error = Assert.Throws<DomainException>(() => ContactFormats.OptionalEmail(tooLong, EmailName));

        Assert.Equal("Email cannot be longer than 254 characters.", error.Message);
    }
}