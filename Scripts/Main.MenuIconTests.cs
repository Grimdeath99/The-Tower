using Godot;

namespace VerticalDistrict.Game;

public partial class Main
{
    // --construction-smoke --menu-icons-smoke uses a real renderer for texture readback.
    private void VerifyMenuIcons()
    {
        const string navigation = """
            district location globe cube layers office storefront dining residential home bed bolt plant hammer lift stairs escalator subway
            bus traffic people service clinic book parcel cup barbell gamepad sky-wheel film chart dollar wrench edit
            upgrade trash search expand plus pause play fast fastest folder save info power settings monitor audio
            keyboard interface background cpu back refresh recover import export cash population smile star sun moon bell
            bell-active pause-menu status
            """;
        const string facilities = "lobby utility-room security-room parking dock billboard public-restroom cafe shop cinema hotel-room event-hall studio";
        var menu = navigation.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var rooms = facilities.Split(' ');
        // Local rooms use category marks alongside their individual cutaways.
        var shops = Catalog.Definitions.Where(d => d.Local == null && d.Shop != null).Select(d => d.Id).ToArray();
        var dining = Catalog.Definitions.Where(d => d.Local == null && d.Dining != null).Select(d => d.Id).ToArray();

        const int pitch = 60, columns = 16, margin = 14;
        int Rows(int count) => (count + columns - 1) / columns;
        int menuCount = menu.Length + rooms.Length;
        int height = (Rows(menuCount) + Rows(shops.Length) + Rows(dining.Length)) * pitch + margin * 4;
        using var sheet = Image.CreateEmpty(columns * pitch + 2 * margin, height, false, Image.Format.Rgba8);
        sheet.Fill(new Color("091627"));
        int n = 0, top = margin;
        void Draw(string name, Texture2D texture, HashSet<string>? unique = null)
        {
            using var image = texture.GetImage();
            if (image == null || image.GetUsedRect().Size.X < 3 || image.GetUsedRect().Size.Y < 3)
                throw new InvalidOperationException($"Missing or empty icon for {name}. Run with the desktop renderer.");
            if (unique != null && !unique.Add(Convert.ToBase64String(image.GetData())))
                throw new InvalidOperationException($"Duplicate catalogue icon for {name}.");
            var cell = new Vector2I(margin + (n % columns) * pitch, top + (n / columns) * pitch);
            sheet.FillRect(new Rect2I(cell + new Vector2I(2, 2), new Vector2I(pitch - 4, pitch - 4)), new Color("152b43"));
            sheet.BlendRect(image, new Rect2I(Vector2I.Zero, image.GetSize()), cell + (Vector2I.One * pitch - image.GetSize()) / 2);
            n++;
        }
        foreach (var name in menu)
        {
            string ink = name switch
            {
                "star" or "sun" => "ffc667", "bell" or "bell-active" => "ffa293",
                "smile" => "72dbed", "moon" => "c2caff", _ => "c4e1fc"
            };
            var icon = HudIcon(name, 34, ink);
            if (MenuArtwork(name).Length == 0 || !ReferenceEquals(icon, HudIcon(name, 34, ink)))
                throw new InvalidOperationException($"Missing artwork or cache entry for {name}.");
            Draw(name, icon);
        }
        foreach (var id in rooms) Draw(id, DistrictIcons.For(id));
        void CatalogueRow(string[] keys)
        {
            top += Rows(n) * pitch + margin;
            n = 0;
            var seen = new HashSet<string>();
            foreach (var id in keys) Draw(id, FacilityIcon(Catalog.Get(id), 28), seen);
        }
        CatalogueRow(shops);
        CatalogueRow(dining);
        System.IO.Directory.CreateDirectory(ProjectSettings.GlobalizePath("res://artifacts/menus"));
        if (sheet.SavePng("res://artifacts/menus/icons.png") != Error.Ok)
            throw new InvalidOperationException("Failed to save the menu icon preview.");
        GD.Print($"MENU_ICONS_SMOKE_PASS: {menuCount} menu and facility icons, {shops.Length} shops and {dining.Length} dining venues.");
    }
}
