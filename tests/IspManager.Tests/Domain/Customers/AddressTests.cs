using IspManager.Domain.Common;
using IspManager.Domain.Customers;

namespace IspManager.Tests.Domain.Customers;

public class AddressTests
{
    [Fact]
    public void Create_trims_the_text_and_has_no_gps_by_default()
    {
        var address = Address.Create(" Purok 3, Sitio Uno ", " Poblacion ", " Tarlac City ", " Tarlac ");

        Assert.Equal("Purok 3, Sitio Uno", address.Line);
        Assert.Equal("Poblacion", address.Barangay);
        Assert.Equal("Tarlac City", address.City);
        Assert.Equal("Tarlac", address.Province);
        Assert.Null(address.Latitude);
        Assert.Null(address.Longitude);
    }

    [Fact]
    public void Create_rounds_gps_coordinates_to_six_decimals()
    {
        var address = Address.Create(
            "Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: 15.4861234m, longitude: 120.59701234m);

        Assert.Equal(15.486123m, address.Latitude);
        Assert.Equal(120.597012m, address.Longitude);
    }

    [Theory]
    [InlineData("", "Poblacion", "Tarlac City", "Tarlac", "Address line is required.")]
    [InlineData("Purok 3", " ", "Tarlac City", "Tarlac", "Barangay is required.")]
    [InlineData("Purok 3", "Poblacion", "", "Tarlac", "City or municipality is required.")]
    [InlineData("Purok 3", "Poblacion", "Tarlac City", "  ", "Province is required.")]
    public void Create_rejects_missing_parts(
        string line, string barangay, string city, string province, string expectedMessage)
    {
        var error = Assert.Throws<DomainException>(() => Address.Create(line, barangay, city, province));

        Assert.Equal(expectedMessage, error.Message);
    }

    [Fact]
    public void Create_rejects_a_line_that_is_too_long()
    {
        var error = Assert.Throws<DomainException>(
            () => Address.Create(new string('x', 201), "Poblacion", "Tarlac City", "Tarlac"));

        Assert.Equal("Address line cannot be longer than 200 characters.", error.Message);
    }

    [Fact]
    public void Latitude_without_longitude_is_refused()
    {
        var error = Assert.Throws<DomainException>(
            () => Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: 15m, longitude: null));

        Assert.Equal("Enter both latitude and longitude, or leave both empty.", error.Message);
    }

    [Fact]
    public void Longitude_without_latitude_is_refused()
    {
        var error = Assert.Throws<DomainException>(
            () => Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: null, longitude: 120m));

        Assert.Equal("Enter both latitude and longitude, or leave both empty.", error.Message);
    }

    [Fact]
    public void Latitude_must_be_between_minus_90_and_90()
    {
        var error = Assert.Throws<DomainException>(
            () => Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: 90.5m, longitude: 120m));

        Assert.Equal("Latitude must be between -90 and 90.", error.Message);
    }

    [Fact]
    public void Longitude_must_be_between_minus_180_and_180()
    {
        var error = Assert.Throws<DomainException>(
            () => Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: 15m, longitude: -180.5m));

        Assert.Equal("Longitude must be between -180 and 180.", error.Message);
    }

    [Fact]
    public void The_limits_of_the_coordinate_ranges_are_accepted()
    {
        var south = Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: -90m, longitude: -180m);
        var north = Address.Create("Purok 3", "Poblacion", "Tarlac City", "Tarlac", latitude: 90m, longitude: 180m);

        Assert.Equal(-90m, south.Latitude);
        Assert.Equal(180m, north.Longitude);
    }
}