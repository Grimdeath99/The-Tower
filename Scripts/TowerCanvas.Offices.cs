using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    internal static double OfficeAspect(int width,int height) =>
        (width/OfficeCatalog.BayPixels*Bay-3)*(double)height /
        ((height/OfficeCatalog.FloorPixels*Story-8)*width);

    // One sign on the suite's top fascia. The visible-room pass controls culling.
    // The cache changes only with a new tenant, spelling, overlay width or topology.
    private readonly Dictionary<long, (string Name, int Limit, TextLine Text, int Width)> _companySigns = new();
    private int _companySignTopology = -1;

    private void ClearCompanySigns()
    {
        foreach (var sign in _companySigns.Values) sign.Text.Dispose();
        _companySigns.Clear();
    }

    public override void _ExitTree() => ClearCompanySigns();

    private void DrawCompanySign(RoomPresentation view, int x, int y, int width)
    {
        long roomId = view.Room.Id;
        bool selected = OwnerGame.SelectedId == roomId;
        if (view.State == RoomVisualState.Construction || OwnerGame.Overlay is not ("None" or "Tenants")
            || Zoom < (selected ? .6f : .85f)) return;
        if (_companySignTopology != OwnerGame.World.TopologyVersion)
        {
            ClearCompanySigns();
            _companySignTopology = OwnerGame.World.TopologyVersion;
        }
        // Leave the occupancy badge visible on the Tenants overlay.
        int inset = OwnerGame.Overlay == "Tenants" ? 45 : 3;
        var room = view.Room;
        int height = OwnerGame.World.RoomHeight(room);
        if (height > 1 && _passages.Count != 0)
        {
            // Stay on the same fascia, but move the company sign clear of the shaft.
            var band = RoomSpans(room.X, room.Floor + height - 1, OwnerGame.World.RoomWidth(room))
                .DefaultIfEmpty().MaxBy(span => span.End - span.Start);
            x = band.Start * Bay + 2;
            width = (band.End - band.Start) * Bay - 3;
            if (band.Start > room.X) inset = 3;
            if (width - inset < 28) return;
        }
        int available = width - inset - 12;
        string company = OwnerGame.Session.OfficeCompany(roomId);
        if (!_companySigns.TryGetValue(roomId, out var sign) || sign.Name != company || sign.Limit != available)
        {
            sign.Text?.Dispose();
            var text = new TextLine { Width = available, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
            text.AddString(company.Length == 0 ? "Vacant" : company, Main.PixelHeading, 15);
            sign = (company, available, text, Math.Min(available, Mathf.CeilToInt(text.GetLineWidth())));
            _companySigns[roomId] = sign;
        }
        int left = x + inset;
        string stripe = selected ? "ffcf75" : company.Length == 0 ? "7b9abb" : "59d5ec";
        Rect(left, y + 1, sign.Width + 10, 15, "0b1c31ed");
        Rect(left, y + 1, 2, 15, stripe);
        sign.Text.Draw(GetCanvasItem(), new Vector2(left + 6, y + 1), C(company.Length == 0 ? "b8cfe4" : "ebf8ff"));
    }

    private Texture2D OfficeInterior(FacilityDefinition d, RoomPresentation view)
    {
        string state = view.State switch
        {
            RoomVisualState.Construction => "construction",
            RoomVisualState.Vacant => "vacant",
            RoomVisualState.Closed => "closed",
            _ => "quiet"
        };
        int phase=RoomMotion ? OfficeArt.PreviewFrame(d,_decorSeconds) : 0;
        return OfficeArt.Interior(d.Office!,phase,state);
    }

    private bool OfficePost(RoomPresentation view, PersonState person, OfficeDefinition office,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        position=default;
        pose=PersonPose.Stand;
        left=false;
        if (person.Activity!=PersonActivity.Visiting) return false;
        int index=OwnerGame.Session.OfficeMemberIndex(person.Id);
        if ((uint)index>=office.Capacity) return false;
        var marker=OfficeLayout.For(office).Markers[index];
        // Art uses hips for chairs. The host actor sheet places both standing
        // and seated sprites by their feet, with the same whole-room transform.
        var room=view.Room;
        var local=new Vector2(marker.X,marker.FeetY) *
            new Vector2(office.Width*Bay-3,office.Height*Story-8) /
            new Vector2(office.Width*OfficeCatalog.BayPixels,office.Height*OfficeCatalog.FloorPixels);
        position=new Vector2(room.X*Bay+2,-(room.Floor+office.Height)*Story+3)+local.Round();
        left=marker.FaceLeft;
        pose=marker.Activity switch
        {
            "Meeting" => PersonPose.Read,
            "Draft" => PersonPose.Play,
            "Lounge" => PersonPose.Dine,
            "Coffee" => PersonPose.Cup,
            "Briefing" => PersonPose.Consult,
            "Files" => PersonPose.File,
            _ => view.Powered ? PersonPose.Keys : PersonPose.Read
        };
        return true;
    }
}
