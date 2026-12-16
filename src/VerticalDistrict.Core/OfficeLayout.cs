using System.Runtime.CompilerServices;

namespace VerticalDistrict.Core;

/// <summary>Native 40 by 48 pixels per bay and level. The origin is at the
/// upper left. Y is the hip for a chair and the foot for a standing position.
/// FloorOffset is counted upwards from the room's bottom entrance.</summary>
public readonly record struct OfficeMarker(int X, int Y, int FloorOffset, bool Seated, string Activity, bool FaceLeft)
{
    public int FeetY => Y + (Seated ? 7 : 0);
    public int Bay => X / OfficeCatalog.BayPixels;
}

/// <summary>One immutable layout per design shared by job assignments, routes,
/// the cutaway and the catalogue. Worker indices stay stable through absences.</summary>
public sealed class OfficeLayout
{
    private static readonly ConditionalWeakTable<OfficeDefinition,OfficeLayout> Cache = new();
    public static OfficeLayout For(OfficeDefinition definition) =>
        Cache.GetValue(definition, static d => new OfficeLayout(d));

    public IReadOnlyList<OfficeMarker> Markers { get; }
    public int ExhibitX { get; }
    public int ExhibitWidth { get; }
    public int ExhibitLevels { get; }
    public int WorkingWidth(int floorOffset) => ExhibitX + (floorOffset < ExhibitLevels ? 0 : ExhibitWidth);
    public bool IsVoid(int bay, int floorOffset) =>
        floorOffset > 0 && floorOffset < ExhibitLevels &&
        bay*OfficeCatalog.BayPixels >= ExhibitX && bay*OfficeCatalog.BayPixels < ExhibitX+ExhibitWidth;

    private OfficeLayout(OfficeDefinition d)
    {
        // The exhibit terminates the floor on the right, leaving the full
        // working area reachable from the entrance at the left of each level.
        (int bays, int levels, int standing) = d.PackId switch
        {
            "open_plan" => (2, 1, 2),
            "accounting" => (2, 1, 2),
            "newsroom" => (2, 1, 3),
            "architecture" => (2, 1, 3),
            "software" => (2, 1, 3),
            "design" => (2, 1, 3),
            "legal_duplex" => (3, 1, 7),
            "media_duplex" => (2, 1, 6),
            "engineering" => (2, 1, 8),
            "logistics" => (2, 1, 8),
            "games_studio" => (2, 1, 9),
            "data_science" => (3, 1, 10),
            "insurance" => (2, 1, 11),
            "publishing" => (2, 1, 12),
            "regional_bank" => (3, 2, 12),
            "robotics" => (2, 2, 14),
            "energy" => (5, 2, 11),
            "aerospace" => (5, 2, 16),
            "tech_hq" => (3, 2, 17),
            "creative_hq" => (3, 2, 18),
            "financial_hq" => (4, 2, 19),
            "mobility_hq" => (4, 2, 21),
            "regional_hq" => (5, 2, 26),
            "global_hq" => (5, 2, 34),
            _ => throw new ArgumentOutOfRangeException(nameof(d), d.PackId, "No office layout.")
        };
        ExhibitWidth = bays * OfficeCatalog.BayPixels;
        ExhibitX = (d.Width-bays) * OfficeCatalog.BayPixels;
        ExhibitLevels = levels;

        // Reserve the door and end wall. Apportion by usable length, so a
        // double-height gallery contributes neither desks nor standing places.
        const int door = 21, endWall = 5;
        int total = (d.Width*OfficeCatalog.BayPixels-door-endWall)*d.Height - ExhibitWidth*levels;
        int previous=0, accumulated=0;
        var floors = new OfficeMarker[d.Height][];
        for (int level=0;level<d.Height;level++)
        {
            int length=WorkingWidth(level)-door-endWall;
            accumulated += length;
            int through = (accumulated*d.Capacity+total/2)/total;
            int count=through-previous;
            floors[level] = new OfficeMarker[count];
            int top=(d.Height-level-1)*OfficeCatalog.FloorPixels;
            for (int col=0;col<count;col++)
            {
                int i=previous+col;
                bool seated = i*standing/d.Capacity == (i+1)*standing/d.Capacity;
                string use=Activity(d.PackId,level,col,count,seated);
                bool left=use=="Meeting" ? (col%2==1) : (level%2==1);
                int x = door + (2*col+1)*length/(2*count);
                if (use=="Desk" || use=="Draft") x+=left ? 3 : -3;
                floors[level][col] = new(x,top+(seated?34:43),level,seated,use,left);
            }
            previous=through;
        }
        // Spread the first arrivals across the building instead of filling
        // the lowest level first. Persisted member order defines the binding.
        var positions = new List<OfficeMarker>(d.Capacity);
        for (int column=0;positions.Count<d.Capacity;column++)
            foreach (var floor in floors)
                if (column<floor.Length) positions.Add(floor[column]);
        Markers=positions.AsReadOnly();
    }

    private static string Activity(string id,int level,int col,int count,bool seated)
    {
        if (!seated) return ((col+level)%3) switch { 0=>"Briefing", 1=>"Files", _=>"Coffee" };
        if (col >= count-3 && level>0) return "Lounge";
        if ((col+2*level)%10 is 2 or 3) return "Meeting";
        if (id is "architecture" or "design" or "creative_hq" or "engineering" or "robotics" or "aerospace"
            && (col+level)%4<2) return "Draft";
        return "Desk";
    }
}
