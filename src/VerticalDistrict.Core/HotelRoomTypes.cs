namespace VerticalDistrict.Core;

/// <summary>Retain exact historical definitions for validation of pricing-era saves.</summary>
public static class HotelRoomTypes
{
    public const string Double = "hotel-standard-double", Twin = "hotel-standard-twin";
    public static bool IsStandard(string id) => id is Double or Twin;
    public static string Sprite(string id) => id;
    internal static IEnumerable<FacilityDefinition> StandardRooms(FacilityDefinition original)
    {
        foreach (var (id, name, beds) in new[] { (Double,"Standard Double","one double bed"), (Twin,"Standard Twin","two twin beds") })
            yield return original with
            {
                Id = id, Name = name,
                Description = $"A three-bay room with {beds}. The nightly rate covers the entire room.",
                Provenance = new("Vertical District", "Standard category starting rate", "Shared Hotel Room PNG set")
            };
    }
}
