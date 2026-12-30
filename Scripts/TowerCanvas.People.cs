using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // A prime number of outfits breaks up the repeated groups of eight office workers.
    // The same person keeps their silhouette, complexion and clothes on every journey.
    private readonly record struct Outfit(string Skin, string Hair, string Shine, string Coat, string Shade);
    private static readonly Outfit[] Wardrobe =
    [
        new("ffca91", "272135", "554563", "f24059", "99284c"),
        new("bc7144", "322034", "633843", "ffbd30", "b45b23"),
        new("ffdfb4", "9c4636", "ec8251", "2484ed", "293e9c"),
        new("d88759", "181c32", "444065", "35deaf", "147779"),
        new("f9b37c", "46314a", "956453", "ca64ed", "783988"),
        new("9b583d", "271c2f", "61334e", "f3f5ef", "799ccc"),
        new("fbd7a6", "d38637", "ffcf67", "2e5abc", "222e76"),
        new("c7804f", "1f2942", "5371a7", "fc6744", "aa3031"),
        new("ffce99", "75303a", "bd534d", "1fcedd", "19719b"),
        new("ad6648", "211933", "4d354c", "9ac840", "46804c"),
        new("eaa279", "433653", "957184", "ee4d9d", "a12763"),
        new("ffdeb5", "9c9398", "f1e4ce", "6458c5", "353472"),
        new("945238", "282034", "52456c", "3ca9fd", "344aad"),
        new("ffc18c", "65382c", "ab7049", "ff9829", "b34425"),
        new("f0b484", "212238", "49577e", "19af74", "126764"),
        new("ce8357", "322034", "90514a", "ffeb64", "d48238"),
        new("ffd8b0", "b55237", "ff9e56", "d83042", "862440")
    ];

    private readonly record struct PersonFrame(int Variant, bool Staff, PersonPose Pose, int Frame)
    {
        public bool ElevatorQueue { get; init; }
    }
    private readonly Dictionary<PersonFrame, ImageTexture> _personFrames = [];
    private ImageTexture? _walkSheet;

    // Corridors, halls and decks use exactly the same four-frame walk cycle.
    // Pack all 17 outfits and their staff versions into a single texture.
    private static ImageTexture CreateWalkSheet()
    {
        using var sheet = Image.CreateEmpty(4 * 16, Wardrobe.Length * 2 * 29, false, Image.Format.Rgba8);
        for (int row = 0; row < Wardrobe.Length * 2; row++)
        for (int frame = 0; frame < 4; frame++)
        {
            using var pixels = new PixelArt(16, 29);
            PaintResident(pixels, new PersonFrame(row % Wardrobe.Length, row >= Wardrobe.Length, PersonPose.Walk, frame));
            pixels.CopyTo(sheet, new Vector2I(frame * 16, row * 29));
        }
        return ImageTexture.CreateFromImage(sheet);
    }

    private void DrawOccupiedMonitor(CanvasItem surface, PersonVisual visual)
    {
        // The 11-pixel screen is mirrored with the desk in the office sprite.
        float x = visual.Position.X + (visual.FacingLeft ? -15 : 4), y = visual.Position.Y - 25;
        Rect(surface, x, y, 11, 6, "87c8cb");
        if (Zoom < .55f) return;
        Rect(surface, x, y, 11, 1, "d2ede1");
        Rect(surface, x + 1, y + 2, 6, 1, "4c858c");
        Rect(surface, x + 1, y + 4, 3 + RoomPhase(visual.Person.Id, 11, 5), 1, "e0f6da");
    }

    private void DrawResident(CanvasItem surface, PersonVisual visual)
    {
        // Seated ticket holders have already been drawn in depth order with their room.
        if (visual.Pose == PersonPose.Spectator) return;
        var (person, _, feet, pose, left) = visual;
        int variant = (int)(person.Id % Wardrobe.Length);
        if (pose is PersonPose.DecorSeat or PersonPose.DecorView)
        {
            DrawSmallDecorVisitor(surface, visual, variant);
            return;
        }
        int ticksPerFrame = pose switch
        {
            PersonPose.Walk => 4,
            PersonPose.Type or PersonPose.Wash or PersonPose.Keys or PersonPose.Cycle or PersonPose.Play or PersonPose.Dance => 9,
            PersonPose.Sweep or PersonPose.Repair => 16,
            PersonPose.Read or PersonPose.Wait or PersonPose.Watch => 50,
            _ => 26
        };
        int frame = pose is PersonPose.Stand or PersonPose.Sleep or PersonPose.EscalatorUp or PersonPose.EscalatorDown ? 0 : RoomPhase(person.Id, ticksPerFrame, 4);
        bool queued = visual.Journey.State == JourneyState.Waiting && _queueFigures.ContainsKey(person.Id);
        var key = new PersonFrame(variant, person.Role == "Staff", pose, frame) { ElevatorQueue = queued };
        var at = (feet - new Vector2(8, 29)).Round();
        if (pose != PersonPose.Sleep) Rect(surface, at.X + 2, at.Y + 27, 12, 2, "10151e9b");
        if (pose == PersonPose.Wait && person.Activity == PersonActivity.WaitingForService)
            Rect(surface, at.X + 4, at.Y + 29, 8, 1, "edbc75");
        if (pose == PersonPose.Walk)
        {
            int row = variant + (key.Staff ? Wardrobe.Length : 0);
            surface.DrawTextureRectRegion(_walkSheet ??= CreateWalkSheet(),
                new Rect2(at, new Vector2(left ? -16 : 16, 29)), new Rect2(frame * 16, row * 29, 16, 29));
            return;
        }
        var sprite = ResidentSprite(key);
        var tint = queued ? _queueFigures[person.Id].Tint : Colors.White;
        if (left) surface.DrawTextureRect(sprite, new Rect2(at, new Vector2(-16, 29)), false, tint);
        else surface.DrawTexture(sprite, at, tint);
    }

    private ImageTexture ResidentSprite(PersonFrame key)
    {
        if (!_personFrames.TryGetValue(key, out var sprite))
        {
            using var pixels = new PixelArt(16, 29);
            PaintResident(pixels, key);
            _personFrames.Add(key, sprite = pixels.Finish());
        }
        return sprite;
    }

    private const string PersonInk = "191b36";

    private static void PaintProfile(PixelArt p, PersonFrame key, Outfit look, int y)
    {
        int style = key.Variant % 7;
        // Stepped jaw, ear, nose and a single eye keep the profile legible when flipped.
        p.R(4, y + 1, 8, 6, PersonInk); p.R(6, y + 7, 5, 1, PersonInk);
        p.R(6, y + 2, 5, 5, look.Skin); p.R(11, y + 5, 1, 1, look.Skin);
        p.R(10, y + 4, 1, 1, PersonInk); p.R(8, y + 5, 1, 1, "e8815b");
        p.R(5, y, 6, 1, PersonInk); p.R(4, y + 1, 7, 2, look.Hair);
        p.R(4, y + 3, 3, 4, look.Hair); p.R(6, y + 4, 1, 2, look.Skin);
        p.R(6, y + 1, 3, 1, look.Shine);
        if (key.Staff)
        {
            p.R(4, y + 1, 7, 2, "307cc9"); p.R(7, y + 2, 6, 1, "192f67");
            p.R(9, y + 1, 2, 1, "fff4b1");
            return;
        }
        switch (style)
        {
            case 0: // Bob
                p.R(3, y + 2, 3, 7, look.Hair); p.R(4, y + 3, 1, 4, look.Shine);
                p.R(7, y + 3, 2, 1, look.Hair);
                break;
            case 1: // Curls
                p.R(3, y + 1, 3, 5, look.Hair); p.R(5, y, 4, 2, look.Hair);
                p.R(4, y + 2, 2, 1, look.Shine); p.R(9, y + 1, 3, 3, look.Hair);
                break;
            case 2: // High ponytail
                p.R(1, y + 2, 3, 3, look.Hair); p.R(1, y + 5, 2, 3, look.Hair);
                p.R(2, y + 3, 1, 3, look.Shine); p.R(4, y + 2, 1, 2, look.Coat);
                break;
            case 3: // Swept forelock
                p.R(7, y, 5, 2, look.Hair); p.R(8, y + 1, 3, 1, look.Shine);
                p.R(7, y + 3, 1, 2, look.Hair);
                break;
            case 4: // Spectacles
                p.R(7, y + 4, 5, 1, PersonInk); p.R(9, y + 3, 3, 3, PersonInk);
                p.R(10, y + 4, 2, 1, "c4f6ff");
                break;
            case 5: // Topknot
                p.R(2, y, 4, 4, look.Hair); p.R(3, y + 1, 2, 1, look.Shine);
                p.R(4, y + 3, 2, 1, "f9be48");
                break;
            case 6: // Side part and short beard
                p.R(7, y + 6, 1, 2, look.Hair); p.R(8, y + 7, 3, 1, look.Hair);
                p.R(8, y + 2, 2, 1, look.Shine);
                break;
        }
    }

    private static void PaintEscalatorRider(PixelArt p, PersonFrame key, Outfit look, string coat, string shade)
    {
        bool front = key.Pose == PersonPose.EscalatorDown;
        // Feet, trousers and sleeves. Keep the same wardrobe in both views.
        p.R(4, 17, 8, 11, PersonInk);
        for (int x = 4; x <= 9; x += 5)
        {
            p.R(x, 18, 3, 9, "313958"); p.R(x, 19, 1, 7, "596380");
            p.R(x - 1, 27, 5, 2, PersonInk); p.R(x, 27, 3, 1, "53506a");
        }
        p.R(3, 10, 10, 10, PersonInk); p.R(4, 9, 8, 10, shade); p.R(5, 10, 6, 8, coat);
        foreach (int x in new[] { 1, 12 })
        {
            p.R(x, 11, 3, 9, PersonInk); p.R(x, 12, 2, 6, shade);
            p.R(x + 1, 11, 1, 5, coat); p.R(x, 18, 2, 2, look.Skin);
        }
        p.R(6, 7, 4, 3, look.Skin);
        if (front)
        {
            p.R(6, 10, 4, 1, "faf2d7"); p.R(7, 11, 2, 5, key.Staff ? "ffe46a" : shade);
        }
        else if (key.Variant % 3 != 0)
        {
            p.R(5, 10, 1, 3, PersonInk); p.R(10, 10, 1, 3, PersonInk);
            p.R(4, 12, 8, 7, PersonInk); p.R(5, 12, 6, 6, "384965");
            p.R(5, 13, 6, 1, "7891ab"); p.R(6, 15, 4, 2, "25344e");
        }
        p.R(3, 2, 10, 6, PersonInk); p.R(4, 1, 8, 8, PersonInk);
        p.R(4, 2, 8, 6, look.Hair); p.R(5, 1, 6, 7, look.Hair); p.R(5, 2, 5, 1, look.Shine);
        if (front)
        {
            p.R(5, 4, 6, 4, look.Skin); p.R(6, 5, 1, 1, PersonInk); p.R(9, 5, 1, 1, PersonInk);
            p.R(7, 7, 2, 1, "ab5051"); p.R(5, 4, 2, 1, look.Hair);
        }
        if (key.Staff)
        {
            p.R(3, 1, 10, 3, "3471be"); p.R(4, 3, 8, 1, "152f6a"); p.R(7, 1, 2, 2, "ffe985");
        }
        else if (key.Variant % 3 == 2)
        {
            p.R(3, 5, 2, 6, look.Hair); p.R(11, 5, 2, 6, look.Hair);
            if (!front) p.R(4, 6, 8, 5, look.Hair);
        }
    }

    private static void PaintResident(PixelArt p, PersonFrame key)
    {
        var (variant, staff, pose, frame) = key;
        var look = Wardrobe[variant];
        string skin = look.Skin, coat = staff ? "378bd4" : look.Coat, shade = staff ? "23407c" : look.Shade;
        if (key.ElevatorQueue) { coat = "ffffff"; shade = "d1dce8"; }
        if (pose is PersonPose.EscalatorUp or PersonPose.EscalatorDown)
        {
            PaintEscalatorRider(p, key, look, coat, shade);
            return;
        }
        if (pose == PersonPose.Sleep)
        {
            // The mattress and duvet are part of the room. Just the resident's
            // head and collar are visible on the pillow above the folded hem.
            PaintProfile(p, key, look, 7);
            p.R(9, 11, 2, 1, PersonInk);
            p.R(5, 15, 7, 2, shade); p.R(6, 15, 5, 1, coat);
            p.R(4, 17, 9, 1, "fff6da");
            return;
        }
        bool seated = pose is PersonPose.Type or PersonPose.Read or PersonPose.Dine or PersonPose.Eat or PersonPose.AwaitPlate
            or PersonPose.Watch or PersonPose.Keys or PersonPose.Cycle or PersonPose.Play;
        int swing = frame == 1 ? 1 : frame == 3 ? -1 : 0;
        int shoulder = (seated ? 14 : 10) + variant % 3;
        int hip = seated ? 22 : 18;
        int back = variant % 4 == 1 ? 3 : 4;
        p.R(6, shoulder - 3, 4, 4, PersonInk); p.R(7, shoulder - 3, 2, 3, skin);
        PaintProfile(p, key, look, shoulder - 10 + (pose == PersonPose.Watch && frame == 3 ? 1 : 0));
        p.R(back - 1, shoulder, 13 - back, hip - shoulder, PersonInk);
        p.R(back, shoulder - 1, 11 - back, hip - shoulder, shade);
        p.R(back + 1, shoulder - 1, 10 - back, hip - shoulder - 2, coat);
        p.R(back + 1, shoulder - 1, 3, 1, "fff3da");
        if (staff)
        {
            p.R(8, shoulder, 2, hip - shoulder - 1, "ffb73a"); p.R(4, shoulder + 3, 7, 1, "ffeea9");
        }
        else if (variant % 3 == 0)
        {
            p.R(8, shoulder - 1, 2, 4, "ffefcc"); p.R(9, shoulder + 1, 1, 4, "2e3453");
        }
        else if (variant % 3 == 1)
            p.R(back, shoulder + 2, 11 - back, 1, "fff2d6");
        else
            p.R(8, shoulder - 1, 3, 2, "ffe697");
        if (pose == PersonPose.Cycle)
        {
            p.Line(7, 22, 10, 25 + swing * 2, "5264a4");
            p.Line(7, 22, 8, 25 - swing * 2, PersonInk);
            p.R(10, 25 + swing * 2, 4, 2, PersonInk);
            p.R(7, 25 - swing * 2, 4, 2, PersonInk);
        }
        else if (seated)
        {
            p.R(4, 21, 9, 3, PersonInk); p.R(10, 23, 3, 4, "364373"); p.R(10, 27, 5, 2, PersonInk);
            p.R(5, 22, 7, 1, "58669c"); p.R(6, 24, 3, 4, "303554"); p.R(6, 27, 4, 2, PersonInk);
            p.R(11, 24, 1, 3, "7283aa"); p.R(13, 27, 2, 1, "e7d5b8");
        }
        else
        {
            int stride = pose is PersonPose.Walk or PersonPose.Dance or PersonPose.Climb ? swing * 2 : 0;
            p.R(4, 18, 7, 4, PersonInk); p.R(4 - stride, 22, 3, 5, "282d4b");
            p.R(8, 18, 3, 5, "44547f"); p.R(8 + stride, 22, 3, 5, "44547f");
            p.R(4 - stride, 27, 4, 2, PersonInk); p.R(8 + stride, 27, 5, 2, PersonInk);
            p.R(11 + stride, 27, 2, 1, "f6dfc4");
            if (!staff && variant % 4 == 0)
            { p.R(3, 17, 9, 4, shade); p.R(3, 20, 9, 1, coat); }
            if (variant % 4 == 2 && pose == PersonPose.Walk)
            { p.R(0, 18, 6, 5, PersonInk); p.R(1, 19, 4, 3, "ac5735"); p.R(2, 19, 2, 1, "ffd569"); }
        }
        void Reach(int x, int y)
        {
            p.Line(6, shoulder + 5, x, y + 2, shade);
            p.R(5, shoulder, 2, 5, coat);
            p.Line(6, shoulder + 3, x, y, coat);
            p.Line(6, shoulder + 4, x, y + 1, coat);
            p.R(x, y, 2, 2, skin);
        }
        switch (pose)
        {
            case PersonPose.Stretch:
            case PersonPose.Dance:
            case PersonPose.Climb:
                int raised = pose == PersonPose.Stretch ? 2 : 6 + swing * 3;
                int other = pose == PersonPose.Stretch ? 2 : 6 - swing * 3;
                p.Line(4, shoulder, 1, other, coat);
                p.R(0, other, 2, 2, skin);
                Reach(13, raised);
                break;
            case PersonPose.Weights:
                int liftY = shoulder - 2 + swing * 3;
                p.R(8, liftY, 8, 2, "c4d2ec");
                p.R(8, liftY - 2, 2, 6, PersonInk);
                p.R(14, liftY - 2, 2, 6, PersonInk);
                Reach(11, liftY);
                break;
            case PersonPose.Racquet:
                int smash = 5 + swing * 3;
                p.Line(11, 12, 14, smash, "ffd550");
                p.Oval(13, smash, 2, 2, "b9ffe5");
                p.R(13, smash - 1, 1, 3, "5dbacd");
                Reach(11, 11);
                break;
            case PersonPose.Pool:
                p.Line(2, 7 + swing, 15, 17 + swing, "ffde89");
                Reach(11, 14 + swing);
                break;
            case PersonPose.Bowl:
                p.Oval(12, 19 + swing * 3, 3, 3, "563a91");
                p.R(12, 17 + swing * 3, 2, 1, "bf95eb");
                Reach(10, 16 + swing * 3);
                break;
            case PersonPose.Sing:
                p.Line(11, 13, 14, 8 + swing, PersonInk);
                p.Oval(13, 8 + swing, 2, 2, "89bed3");
                Reach(11, 12);
                break;
            case PersonPose.Golf:
                p.Line(10, 14, 13 + swing, 27, "cae2ee");
                p.R(12 + swing, 26, 3, 2, PersonInk);
                Reach(10, 14);
                break;
            case PersonPose.Play:
                Reach(13 + swing, 17 + frame % 2);
                break;
            case PersonPose.Keys:
                Reach(13 + swing, 13 + frame % 2);
                break;
            case PersonPose.Cook:
                p.Line(12 + swing, 12, 14 - swing, 16, "e6ce91");
                Reach(12 + swing, 12);
                break;
            case PersonPose.Sketch:
                p.Line(11, 12, 15, 9 + swing * 2, "713c34");
                p.R(14, 8 + swing * 2, 2, 2, "f06448");
                Reach(11, 12);
                break;
            case PersonPose.Water:
                p.R(9, 13, 5, 4, "3a8392"); p.Line(13, 14, 15, 12, "69cfcc");
                p.R(15, 14 + frame, 1, 2, "a9f6fc");
                Reach(9, 13);
                break;
            case PersonPose.Cycle:
                Reach(13, 16);
                break;
            case PersonPose.Tinker:
                p.Line(12, 14, 14 + swing, 10, "7a4538");
                p.R(12 + swing, 9, 4, 2, "8c9daa");
                Reach(12, 14);
                break;
            case PersonPose.Type:
                p.R(10, 15, 6, 1, "404753");
                Reach(12 + swing, 13 - frame % 2);
                break;
            case PersonPose.Read:
            case PersonPose.File:
                p.R(9, shoulder, 7, 5, pose == PersonPose.Read ? "964e3f" : "aa8458");
                p.R(9, shoulder, 3, 4, "f1dcb1"); p.R(13, shoulder, 3, 4, "fff4dd");
                p.R(10, shoulder + 1, 2, 1, "a69079");
                if (frame == 2) p.R(12, shoulder - 2, 2, 5, "fff1cf");
                Reach(10 + Math.Max(0, swing), shoulder + 3);
                break;
            case PersonPose.Eat:
                int bite = frame switch { 2 => 6, 1 or 3 => 3, _ => 0 };
                p.Line(11, shoulder + 3 - bite, 14, shoulder - bite, "cbdee3");
                p.R(13, shoulder - bite, 2, 2, "f8c56d");
                Reach(10, shoulder + 3 - bite);
                break;
            case PersonPose.Dine:
            case PersonPose.Cup:
                int lift = frame == 2 ? 5 : frame == 0 ? 0 : 2;
                int cupY = shoulder + 1 - lift;
                p.R(11, cupY, 4, 4, "f9eed1"); p.R(12, cupY, 2, 1, "754631");
                Reach(10, cupY + 2);
                break;
            case PersonPose.Parcel:
            case PersonPose.Linen:
            case PersonPose.Recycle:
                int packageY = shoulder + 1 + swing;
                p.R(8, packageY, 8, 7, PersonInk);
                p.R(9, packageY+1, 6, 5, pose == PersonPose.Linen ? "f6f7ed" :
                    pose == PersonPose.Recycle ? "5abc87" : "c88e54");
                if (pose == PersonPose.Linen)
                {
                    p.R(9, packageY+2, 6, 1, "80a6b0");
                    p.R(9, packageY+4, 6, 1, "80a6b0");
                }
                else p.R(11, packageY+1, 2, 3, pose == PersonPose.Recycle ? "d7ffb7" : "ffe5ac");
                Reach(10, packageY + 5);
                break;
            case PersonPose.Consult:
                p.R(10, 12, 6, 6, "3b4763"); p.R(11, 12, 5, 5, "efdeb6");
                p.R(12, 13, 3, 1, "7a6172"); Reach(10 + frame % 2, 14 + swing);
                break;
            case PersonPose.InspectDevice:
                int phone = 8 + swing * 2;
                p.R(11, phone, 4, 7, PersonInk); p.R(12, phone + 1, 2, 4, "80f1fd");
                p.R(12, phone + 1 + frame, 2, 1, "ffffff");
                Reach(10, phone + 4);
                break;
            case PersonPose.Compare:
                int held = 10 + swing * 2;
                p.R(10, held, 5, 5, "f39c49"); p.R(10, held, 5, 1, "ffeaac");
                p.R(11, held + 1, 2, 2, "c04638");
                Reach(10, held + 4);
                break;
            case PersonPose.Checkout:
                p.R(11 + swing, 11, 4, 3, "91def2"); p.R(11 + swing, 12, 4, 1, PersonInk);
                Reach(10 + swing, 13);
                break;
            case PersonPose.Browse:
                p.R(2, 17, 4, 4, "593f3d"); p.R(1, 19, 6, 5, "d87d54");
                p.R(1, 19, 6, 1, "ffd897"); p.R(3, 21, 2, 2, "ffbb79");
                Reach(12 + swing, 11 + 3 * swing);
                break;
            case PersonPose.Order:
            case PersonPose.Wash:
                Reach(11 + swing, 13 + swing);
                if (pose == PersonPose.Wash) p.R(13, 16 + swing, 1, 2, "90cee0");
                break;
            case PersonPose.Sweep:
                int mop = 12 + swing * 2;
                p.Line(10, 8, mop, 26, "795638"); p.R(mop - 3, 25, 5, 3, "84a3ad");
                p.R(mop - 3, 25, 5, 1, "e8e5c4"); Reach(10 + swing, 14);
                break;
            case PersonPose.Repair:
                p.R(1, 23, 7, 5, "8c5142"); p.R(1, 24, 7, 1, "e3b374");
                p.Line(10, 14, 13 + swing, 10, "aabec3");
                p.R(12 + swing, 9, 3, 2, "dce2d9"); Reach(10, 13);
                break;
            case PersonPose.Wait:
                Reach(9, frame == 2 ? 11 : 14);
                p.R(8, frame == 2 ? 11 : 14, 1, 2, "ffd886");
                break;
            default:
                Reach(pose == PersonPose.Walk ? 5 - 2 * swing : seated ? 9 : 5, shoulder + 6);
                break;
        }
    }

    // At room scale a small pixel glyph distinguishes queueing, timed work
    // and service from a person simply passing through the same room.
    private void DrawActivityMark(PersonState person, JourneyView journey, Vector2 feet)
    {
        float x = feet.X - 5, y = feet.Y - 40;
        if (person.Activity == PersonActivity.Stranded || journey.State is JourneyState.Unreachable or JourneyState.Abandoned)
        {
            Rect(x + 1, y, 8, 10, "301f2a");
            Rect(x + 4, y + 1, 2, 5, "ff9286"); Rect(x + 4, y + 7, 2, 2, "ff9286");
        }
        else if (journey.State == JourneyState.Waiting && _queueFigures.TryGetValue(person.Id, out var figure))
            DrawQueueMark(figure);
        else if (person.Activity == PersonActivity.WaitingForService)
        {
            // A full line shares one wait marker so the badges cannot cover the storefront.
            if (OwnerGame.Session.RoomForPerson(person.Id) is { OutsideQueue: > 1 } store &&
                HasStoreVariants(store.Room.DefinitionId) && store.WaitingOutside[0].Id != person.Id) return;
            Rect(x, y, 11, 7, "182638");
            for (int i = 0; i < 3; i++) Rect(x + 1 + i * 3, y + 2, 2, 2, "ffcc79");
        }
        else if (person.Activity is PersonActivity.BeingServed or PersonActivity.Working)
        {
            string tint = person.Activity == PersonActivity.Working ? "76ccff" : "88f6b6";
            Rect(x, y, 10, 10, "122537");
            Rect(x + 2, y + 1, 6, 1, tint); Rect(x + 2, y + 8, 6, 1, tint);
            Rect(x + 3, y + 2, 4, 1, tint); Rect(x + 4, y + 3, 2, 3, tint);
            Rect(x + 3, y + 6, 4, 2, tint);
        }
    }
}
