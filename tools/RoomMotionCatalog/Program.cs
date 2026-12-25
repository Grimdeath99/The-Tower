using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

// Pass the same policies and dimensions to the art generator as the live game.
var catalog = ContentCatalog.Load(File.ReadAllText("Data/construction.catalog.json"));
var rooms = catalog.Definitions.Select(d =>
{
    var profile = RoomVisualProfile.For(d.Id);
    uint seed = 2166136261;
    foreach (var ch in d.Id) seed = unchecked((seed ^ ch) * 16777619);
    return new
    {
        d.Id, d.Name, d.Category, d.Width, d.Height, d.Operations.Model, seed,
        activity = profile.Activity.ToString(), vacancy = profile.Vacancy.ToString(),
        accent = d.ColorHex.TrimStart('#'), utility = d.Utility?.Sprite
    };
}).OrderBy(r => r.Id, StringComparer.Ordinal).ToArray();
Directory.CreateDirectory(".build");
File.WriteAllText(".build/room-motion.json",
    JsonSerializer.Serialize(rooms, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
Console.WriteLine($"{rooms.Length} rooms, {rooms.Count(r => r.vacancy != "None")} support vacancy.");
