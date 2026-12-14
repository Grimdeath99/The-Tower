namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // The title and build catalogue show illustrative scenes. Live rooms always use
    // separate furniture and agent layers, since some atlas cells contain people.
    private static readonly Dictionary<string, int> InteriorCells = new()
    {
        ["lobby"] = 0, ["office"] = 1, ["studio"] = 2, ["cafe"] = 3,
        ["hotel-room"] = 4, ["service-room"] = 5, ["shop"] = 6, ["condo"] = 7,
        ["cinema"] = 8, ["event-hall"] = 9, ["parking"] = 10, ["utility-room"] = 11,
        ["security-room"] = 12, ["public-restroom"] = 13, ["subway"] = 14, ["dock"] = 15
    };

    public static int InteriorCell(string id) => InteriorCells.GetValueOrDefault(id, -1);
}
