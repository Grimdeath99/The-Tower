using Godot;

namespace VerticalDistrict.Game;

// Keep the station on the canvas pixel grid. The three deck pitches match the
// tower exactly, so the stairs, passengers and platforms never drift apart.
internal static partial class SubwayArt
{
    internal const int Width = 24 * 27 - 3, Height = 3 * 64 - 8;
    private static readonly Dictionary<string, (string Route, string Line, string Station)> Network = new()
    {
        ["tokyo"] = ("Ginza Line", "ff9018", "Ginza"),
        ["osaka"] = ("Midosuji Line", "e62645", "Umeda"),
        ["seoul"] = ("Line 2", "10aa69", "Gangnam"),
        ["dubai"] = ("Red Line", "ee3247", "BurJuman"),
        ["new-york"] = ("A train", "2362cc", "42 St"),
        ["shanghai"] = ("Line 2", "88c733", "Lujiazui"),
        ["hong-kong"] = ("Tsuen Wan Line", "ff3244", "Central"),
        ["beijing"] = ("Line 1", "be292b", "Tiananmen East"),
        ["san-francisco"] = ("BART Yellow Line", "ffd148", "Powell St"),
        ["chicago"] = ("Blue Line", "189ee7", "Washington")
    };

    internal static string LineColor(string locationId) => Network.TryGetValue(locationId, out var s) ? s.Line : "8cdbff";
    internal static string StationName(string locationId) => Network.TryGetValue(locationId, out var s) ? s.Station : "Subway";
    internal static string LineName(string locationId) => Network.TryGetValue(locationId, out var s) ? s.Route : "Subway";
    internal static bool HasStation(string locationId) => Network.ContainsKey(locationId);
    internal static Texture2D Preview(string locationId) => Layer(locationId, "station");
    internal static Texture2D Compact(string locationId) => Layer(locationId, "compact");
    internal static Texture2D Platform(string locationId) => Layer(locationId, "platform");
    internal static Texture2D Handrails(string locationId) => Layer(locationId, "rails");

    internal static Texture2D Train(string locationId, bool doorsOpen, int frame) =>
        Layer(locationId, $"train-{(doorsOpen ? "open" : "closed")}-{frame & 3}");

    // A detached catalogue preview has no current location.
    private static Texture2D Layer(string city, string layer) =>
        RoomSprites.Get("subway", $"{(HasStation(city) ? city : "tokyo")}-{layer}");
}
