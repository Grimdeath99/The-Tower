namespace VerticalDistrict.Core;

/// <summary>Whole-room costs include every fixture. Piece costs are per installed item.</summary>
public sealed record DecorDesign(string Id, string Name, string Group, int Rank, int Width, int Height,
    string Mount, int Seats, int Capacity, int BuildIndex, int UpkeepIndex, bool Powered, double Fps,
    string Description = "")
{
    public long CostMinor => (DecorCatalog.BenchCostMinor * BuildIndex + 50) / 100;
    public long UpkeepMinor => DecorCatalog.BenchDailyMinor * UpkeepIndex;
}

/// <summary>Compiled into both the editor and export. Piece IDs never become independent rooms.</summary>
public static class DecorCatalog
{
    public const long BenchCostMinor = 20_000;
    public const long BenchDailyMinor = 200;

    public static readonly IReadOnlyList<DecorDesign> Rooms = Array.AsReadOnly<DecorDesign>(
    [
        new("pocket-garden", "Pocket Garden", "Gardens", 1, 4, 1, "room", 2, 4, 540, 6, false, 2, "Flowering planters bring color to a short stop between offices."),
        new("moss-court", "Moss Court", "Gardens", 2, 5, 1, "room", 2, 5, 810, 8, false, 2, "A stone lantern and low moss terraces make a quiet break beside apartments."),
        new("blossom-garden", "Blossom Garden", "Gardens", 3, 6, 2, "room", 2, 6, 2260, 21, false, 2, "Petals fall from a white flowering tree against the open skyline."),
        new("koi-garden", "Koi Garden", "Gardens", 4, 6, 2, "room", 2, 8, 2840, 32, false, 2, "A red footbridge frames koi and lily pads. Leave time for visitors to linger."),
        new("bamboo-grove", "Bamboo Grove", "Gardens", 3, 5, 2, "room", 2, 6, 1840, 17, false, 2, "A pocket of tall bamboo surrounds a vermilion garden gate."),
        new("palm-conservatory", "Palm Conservatory", "Gardens", 6, 7, 3, "room", 2, 8, 6300, 58, false, 2, "Tall palms fill three levels of glass. Visitors stay on the ground path."),
        new("window-nook", "Window Nook", "Lounges", 1, 3, 1, "room", 2, 4, 390, 4, false, 2, "Two window seats and a view for people waiting between trips."),
        new("reading-lounge", "Reading Lounge", "Lounges", 1, 4, 1, "room", 3, 5, 650, 6, false, 2, "Three reading chairs sit against shelves of colorful books."),
        new("fireside-lounge", "Fireside Lounge", "Lounges", 2, 5, 1, "room", 4, 6, 1050, 11, false, 2, "A warm fireplace separates two pairs of armchairs."),
        new("conversation-room", "Conversation Room", "Lounges", 2, 6, 1, "room", 6, 7, 1230, 10, false, 2, "Twin banquettes create a shared meeting place."),
        new("piano-salon", "Piano Salon", "Lounges", 4, 6, 2, "room", 4, 7, 2920, 26, false, 2, "A grand piano and tall curtains frame an informal gathering place."),
        new("sky-library", "Sky Library", "Lounges", 5, 7, 2, "room", 6, 9, 3670, 32, false, 2, "A rolling ladder and high shelves surround a row of reading chairs."),
        new("print-gallery", "Print Gallery", "Galleries", 1, 4, 1, "room", 0, 4, 520, 4, false, 2, "A rotating light brings out the colors of a small print collection."),
        new("ceramics-gallery", "Ceramics Gallery", "Galleries", 2, 5, 1, "room", 0, 5, 860, 7, false, 2, "Glazed vessels occupy illuminated wall niches."),
        new("city-archive", "City Archive", "Galleries", 3, 6, 1, "room", 2, 7, 1310, 10, false, 2, "A miniature streetscape shows how the neighborhood grew."),
        new("coral-gallery", "Coral Gallery", "Galleries", 4, 6, 2, "room", 2, 8, 3140, 39, false, 2, "Schools of fish circle branching corals behind a glass viewing wall."),
        new("fossil-gallery", "Fossil Gallery", "Galleries", 5, 7, 2, "room", 2, 9, 3850, 25, false, 2, "A long-necked fossil skeleton spans seven bays under skylights."),
        new("planet-gallery", "Planet Gallery", "Galleries", 5, 6, 2, "room", 0, 8, 3510, 31, false, 2, "An illuminated model of planetary orbits turns over the viewing floor."),
        new("rain-court", "Rain Court", "Atriums", 3, 5, 2, "room", 2, 6, 1950, 24, false, 2, "Water falls into a sunken basin between two sheltered benches."),
        new("prism-hall", "Prism Hall", "Atriums", 4, 5, 2, "room", 2, 6, 2550, 19, false, 2, "A cluster of cut crystals reflects changing highlights across the walls."),
        new("lantern-atrium", "Lantern Atrium", "Atriums", 4, 6, 2, "room", 2, 8, 2680, 26, false, 2, "Hanging lanterns form a canopy above the promenade."),
        new("clock-hall", "Clock Hall", "Atriums", 5, 6, 2, "room", 2, 8, 3590, 30, false, 2, "A large clock and swinging pendulum mark a meeting point in the tower."),
        new("sky-cascade", "Sky Cascade", "Atriums", 6, 7, 3, "room", 2, 10, 6920, 79, false, 2, "Three tiers of moving water descend through a tall, open court."),
        new("starlight-atrium", "Starlight Atrium", "Atriums", 7, 8, 3, "room", 2, 12, 8840, 84, false, 2, "A faceted chandelier hangs below an illuminated constellation ceiling."),
        new("bonsai-nook", "Bonsai Nook", "1 Bay", 1, 1, 1, "room", 0, 1, 150, 2, false, 2, "Leaves drift past a pine bonsai. One visitor can pause beside the branches."),
        new("reading-seat", "Reading Seat", "1 Bay", 1, 1, 1, "room", 1, 1, 165, 2, false, 2, "A lamp lights a single armchair beside a wall of books."),
        new("porcelain-niche", "Porcelain Niche", "1 Bay", 2, 1, 1, "room", 0, 1, 190, 2, false, 2, "A cobalt vase catches the light beneath a brass arch."),
        new("moon-window", "Moon Window", "1 Bay", 1, 1, 1, "room", 1, 1, 145, 2, false, 2, "A low bench overlooks a moonlit skyline dotted with flickering windows."),
        new("jellyfish-tank", "Jellyfish Tank", "1 Bay", 3, 1, 1, "room", 0, 2, 295, 5, false, 2, "Two visitors can watch bubbles rise between pink and orange jellyfish."),
        new("clock-niche", "Clock Niche", "1 Bay", 2, 1, 1, "room", 0, 1, 215, 3, false, 2, "A swinging brass pendulum marks a meeting point beside a lift or corridor."),
        new("orchid-corner", "Orchid Corner", "1 Bay", 1, 1, 1, "room", 0, 1, 155, 2, false, 2, "Sunlight falls on pink and white orchids by a tall city window."),
        new("hearth-nook", "Hearth Nook", "1 Bay", 2, 1, 1, "room", 0, 1, 240, 4, false, 2, "A fire flickers beneath a mountain painting."),
        new("lantern-cove", "Lantern Cove", "1 Bay", 1, 1, 1, "room", 0, 1, 145, 2, false, 2, "A red paper lantern lights a narrow window framed by bamboo and timber."),
        new("glass-mosaic", "Glass Mosaic", "1 Bay", 2, 1, 1, "room", 0, 1, 205, 2, false, 2, "Light travels across a stained-glass sun and waves."),
        new("bamboo-spring", "Bamboo Spring", "1 Bay", 2, 1, 1, "room", 0, 1, 235, 4, false, 2, "A bamboo spout fills a stone basin beside a flowering shrub."),
        new("velvet-seat", "Velvet Seat", "1 Bay", 1, 1, 1, "room", 1, 1, 170, 2, false, 2, "A brass lamp casts a warm glow over a red velvet armchair."),
        new("fern-bench", "Fern Bench", "2 Bays", 1, 2, 1, "room", 2, 2, 285, 3, false, 2, "Hanging ferns shade a two-seat bench between leafy planters."),
        new("map-gallery", "Map Gallery", "2 Bays", 1, 2, 1, "room", 0, 3, 310, 3, false, 2, "Three visitors can browse a spotlit world map together."),
        new("sunset-sofa", "Sunset Sofa", "2 Bays", 2, 2, 1, "room", 2, 3, 350, 4, false, 2, "Two seats and one standing place share a sunset view between indoor palms."),
        new("rain-wall", "Rain Wall", "2 Bays", 3, 2, 1, "room", 0, 2, 475, 7, false, 2, "Two visitors can watch water tumble into a stone basin."),
        new("record-lounge", "Record Lounge", "2 Bays", 2, 2, 1, "room", 1, 2, 385, 5, false, 2, "One listener can sit while another browses the records beside the turntable."),
        new("star-alcove", "Star Alcove", "2 Bays", 3, 2, 1, "room", 0, 2, 445, 5, false, 2, "Two stargazers share a brass telescope and a panoramic night sky."),
    ]);

    public static readonly IReadOnlyList<DecorDesign> Pieces = Array.AsReadOnly<DecorDesign>(
    [
        new("fern-stand", "Fern Stand", "Plants", 1, 1, 1, "floor", 0, 0, 35, 1, false, 0),
        new("rubber-tree", "Rubber Tree", "Plants", 1, 1, 1, "floor", 0, 0, 65, 2, false, 0),
        new("flower-trough", "Flower Trough", "Plants", 2, 2, 1, "floor", 0, 0, 120, 4, false, 0),
        new("bamboo-screen", "Bamboo Screen", "Plants", 3, 2, 1, "floor", 0, 0, 185, 5, false, 2),
        new("hanging-ivy", "Hanging Ivy", "Plants", 2, 1, 1, "ceiling", 0, 0, 80, 2, false, 2),
        new("bonsai-display", "Bonsai Display", "Plants", 4, 1, 1, "floor", 0, 0, 230, 6, false, 0),
        new("living-wall", "Living Wall", "Plants", 4, 2, 1, "wall", 0, 0, 340, 8, false, 0),
        new("atrium-palm", "Atrium Palm", "Plants", 5, 2, 2, "floor", 0, 0, 680, 12, false, 1.5),
        new("oak-bench", "Oak Bench", "Seating", 1, 2, 1, "floor", 2, 2, 100, 1, false, 0),
        new("reading-chair", "Reading Chair", "Seating", 1, 1, 1, "floor", 1, 1, 75, 1, false, 0),
        new("window-sofa", "Window Sofa", "Seating", 2, 2, 1, "floor", 2, 2, 185, 3, false, 0),
        new("planter-bench", "Planter Bench", "Seating", 3, 3, 1, "floor", 2, 2, 270, 5, false, 0),
        new("bistro-table", "Bistro Table", "Seating", 2, 2, 1, "floor", 2, 2, 145, 2, false, 0),
        new("lobby-banquette", "Lobby Banquette", "Seating", 3, 3, 1, "floor", 3, 3, 260, 4, false, 0),
        new("lounge-chairs", "Lounge Chairs", "Seating", 4, 3, 1, "floor", 2, 2, 355, 5, false, 0),
        new("reading-nook", "Reading Nook", "Seating", 4, 2, 1, "floor", 1, 1, 295, 4, false, 0),
        new("framed-landscape", "Framed Landscape", "Art", 1, 1, 1, "wall", 0, 0, 40, 0, false, 0),
        new("gallery-triptych", "Gallery Triptych", "Art", 2, 2, 1, "wall", 0, 0, 115, 1, false, 0),
        new("ceramic-vase", "Ceramic Vase", "Art", 2, 1, 1, "floor", 0, 0, 95, 1, false, 0),
        new("bronze-bird", "Bronze Bird", "Art", 3, 1, 1, "floor", 0, 0, 215, 2, false, 0),
        new("city-mural", "City Mural", "Art", 3, 3, 1, "wall", 0, 0, 280, 2, false, 0),
        new("kinetic-mobile", "Kinetic Mobile", "Art", 4, 2, 1, "ceiling", 0, 0, 325, 4, false, 2),
        new("carved-stone-arch", "Carved Stone Arch", "Art", 5, 2, 1, "floor", 0, 0, 510, 3, false, 0),
        new("prism-sculpture", "Prism Sculpture", "Art", 6, 2, 2, "floor", 0, 0, 920, 7, false, 1.5),
        new("wall-sconce", "Wall Sconce", "Lighting", 1, 1, 1, "wall", 0, 0, 45, 1, true, 0),
        new("floor-lamp", "Floor Lamp", "Lighting", 1, 1, 1, "floor", 0, 0, 70, 2, true, 0),
        new("pendant-lamp", "Pendant Lamp", "Lighting", 2, 1, 1, "ceiling", 0, 0, 95, 2, true, 0),
        new("lantern-row", "Lantern Row", "Lighting", 2, 2, 1, "ceiling", 0, 0, 155, 3, true, 0),
        new("gallery-spotlights", "Gallery Spotlights", "Lighting", 3, 2, 1, "ceiling", 0, 0, 190, 3, true, 0),
        new("art-deco-lamp", "Art Deco Lamp", "Lighting", 4, 1, 1, "floor", 0, 0, 245, 3, true, 0),
        new("ring-chandelier", "Ring Chandelier", "Lighting", 5, 2, 1, "ceiling", 0, 0, 410, 5, true, 0),
        new("cascade-chandelier", "Cascade Chandelier", "Lighting", 7, 3, 2, "ceiling", 0, 0, 1380, 13, true, 1.5),
        new("floor-plaque", "Floor Plaque", "Signs", 1, 1, 1, "wall", 0, 0, 20, 0, false, 0),
        new("direction-arrow", "Direction Arrow", "Signs", 1, 1, 1, "wall", 0, 0, 25, 0, false, 0),
        new("lift-sign", "Lift Sign", "Signs", 1, 1, 1, "ceiling", 0, 0, 50, 0, false, 0),
        new("tower-directory", "Tower Directory", "Signs", 2, 1, 1, "floor", 0, 0, 120, 1, false, 0),
        new("lobby-clock", "Lobby Clock", "Signs", 2, 1, 1, "wall", 0, 0, 85, 1, false, 0),
        new("hotel-sign", "Hotel Sign", "Signs", 2, 1, 1, "wall", 0, 0, 65, 0, false, 0),
        new("dining-sign", "Dining Sign", "Signs", 2, 1, 1, "ceiling", 0, 0, 65, 0, false, 0),
        new("skyline-marquee", "Skyline Marquee", "Signs", 5, 2, 1, "wall", 0, 0, 365, 5, true, 2),
        new("lobby-runner", "Lobby Runner", "Features", 1, 2, 1, "surface", 0, 0, 55, 1, false, 0),
        new("mosaic-inlay", "Mosaic Inlay", "Features", 2, 3, 1, "surface", 0, 0, 155, 1, false, 0),
        new("oak-slat-screen", "Oak Slat Screen", "Features", 2, 1, 1, "floor", 0, 0, 105, 1, false, 0),
        new("trophy-cabinet", "Trophy Cabinet", "Features", 3, 2, 1, "floor", 0, 0, 255, 2, false, 0),
        new("lobby-aquarium", "Lobby Aquarium", "Features", 4, 2, 1, "floor", 0, 0, 480, 9, true, 3),
        new("indoor-fountain", "Indoor Fountain", "Features", 4, 2, 1, "floor", 0, 0, 445, 8, true, 5),
        new("waterfall-wall", "Waterfall Wall", "Features", 6, 2, 2, "wall", 0, 0, 890, 14, true, 4),
        new("landmark-tower-model", "Landmark Tower Model", "Features", 7, 2, 2, "floor", 0, 0, 1220, 6, false, 0),
    ]);

    private static readonly Dictionary<string, DecorDesign> Items =
        Rooms.Concat(Pieces).ToDictionary(d => d.Id, StringComparer.Ordinal);
    public static DecorDesign Get(string id) => Items[id];
    public static bool IsRoom(string id) => Items.TryGetValue(id, out var item) && item.Mount == "room";
    public static bool IsSmallRoom(string id) => Items.TryGetValue(id, out var item) && item.Group is "1 Bay" or "2 Bays";
    public static bool IsPiece(string id) => Items.TryGetValue(id, out var item) && item.Mount != "room";

    internal static FacilityDefinition Facility(DecorDesign design)
    {
        var tint = design.Group switch { "Gardens" => "#60BE98", "Lounges" => "#ECB177",
            "Galleries" => "#B592DB", _ => "#84CEEB" };
        return new(design.Id, design.Name, "Decor", design.Width, design.Height, design.CostMinor,
            design.Rank, tint, design.Description,
            new("Public", "Prototype", design.UpkeepMinor, design.Capacity, 0,
                Array.AsReadOnly<string>(["Power", "Water"]), "0:00-24:00",
                "Route to the base entrance and back to the lobby", 0, "Free visits. Daily maintenance only."),
            new("Vertical District public spaces", "Oak Bench indices", "Original pixel interiors"));
    }

    internal static Simulation.BusinessRule Rule(DecorDesign d) =>
        new(d.Id, "Public", d.Capacity, 0, d.UpkeepMinor, 0, 0, 0, 24,
            d.Group switch { "Lounges" => 360, "Galleries" => 180, _ => 240 }, 600, 1, 120);
}
