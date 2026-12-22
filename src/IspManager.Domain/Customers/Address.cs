using IspManager.Domain.Common;

namespace IspManager.Domain.Customers;
public sealed record Address
{
    public const int LineMaxLength = 200;
    public const int PlaceNameMaxLength = 100;

    private Address()
    {

    }

    public string Line { get; private init; } = null!;
    public string Barangay { get; private init; } = null!;
    public string City { get; private init; } = null!;
    public string Province { get; private init; } = null!;
    public decimal? Latitude { get; private init; }
    public decimal? Longitude { get; private init; }
    

    public static Address Create(
        string line,
        string barangay,
        string city,
        string province,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        var newLine = Guard.NotBlank(line, "Address line", LineMaxLength);
        var newBarangay = Guard.NotBlank(barangay, "Barangay", PlaceNameMaxLength);
        var newCity = Guard.NotBlank(city, "City or municipality", PlaceNameMaxLength);
        var newProvince = Guard.NotBlank(province, "Province", PlaceNameMaxLength);

        if ((latitude is null) != (longitude is null))
        {
            throw new DomainException("Enter both latitude and longitude, or leave both empty.");
        }

        decimal? newLatitude = null;
        decimal? newLongitude = null;

        if (latitude is { } lat && longitude is { } lon)
        {
            newLatitude = decimal.Round(Guard.InRange(lat, -90m, 90m, "Latitude"), 6);
            newLongitude = decimal.Round(Guard.InRange(lon, -180m, 180m, "Longitude"), 6);
        }

        return new Address
        {
            Line = newLine,
            Barangay = newBarangay,
            City = newCity,
            Province = newProvince,
            Latitude = newLatitude,
            Longitude = newLongitude
        };
    }
}