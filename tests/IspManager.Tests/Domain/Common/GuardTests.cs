using IspManager.Domain.Common;

namespace IspManager.Tests.Domain.Common;

public class GuardTests
{
    [Fact]
    public void NotBlank_trims_and_returns_the_value() =>
        Assert.Equal("Ana Cruz", Guard.NotBlank("  Ana Cruz  ", "Full name", 50));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NotBlank_rejects_missing_values(string? value)
    {
        var error = Assert.Throws<DomainException>(() => Guard.NotBlank(value, "Full name", 50));

        Assert.Equal("Full name is required.", error.Message);
    }

    [Fact]
    public void NotBlank_rejects_values_that_are_too_long()
    {
        var error = Assert.Throws<DomainException>(() => Guard.NotBlank("abcdef", "Prefix", 5));

        Assert.Equal("Prefix cannot be longer than 5 characters.", error.Message);
    }

    [Fact]
    public void InRange_accepts_both_limits()
    {
        Assert.Equal(0, Guard.InRange(0, 0, 10, "Days"));
        Assert.Equal(10, Guard.InRange(10, 0, 10, "Days"));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public void InRange_rejects_values_outside_the_range(int value)
    {
        var error = Assert.Throws<DomainException>(() => Guard.InRange(value, 0, 10, "Days"));

        Assert.Equal("Days must be between 0 and 10.", error.Message);
    }
}