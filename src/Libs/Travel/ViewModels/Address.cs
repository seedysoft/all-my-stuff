namespace Seedysoft.Libs.Travel.ViewModels;

public record Address
{
    //public static Address Empty => new() { Country = string.Empty };

    [J("house_number")] public string? HouseNumber { get; init; }
    [J("road")] public string? Road { get; init; }
    [J("neighbourhood")] public string? Neighbourhood { get; init; }
    [J("quarter")] public string? Quarter { get; init; }
    [J("suburb")] public string? Suburb { get; init; }
    [J("borough")] public string? Borough { get; init; }
    [J("city")] public string? City { get; init; }
    [J("province")] public string? Province { get; init; }
    [J("ISO3166-2-lvl6")] public string? Iso31662Lvl6 { get; init; }
    [J("state")] public string? State { get; init; }
    [J("ISO3166-2-lvl4")] public string? Iso31662Lvl4 { get; init; }
    [J("postcode")] public string? Postcode { get; init; }
    [J("country")] public string? Country { get; init; }
    [J("country_code")] public string? CountryCode { get; init; }
}
