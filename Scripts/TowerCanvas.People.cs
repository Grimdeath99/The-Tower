using Godot;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    private static readonly string[] HairTones = ["312a29", "574239", "766249", "3e3734", "61514b"];

    private void DrawResident(PersonState person, JourneyView journey, Vector2 feet)
    {
        int variant = (int)(person.Id % 8);
        bool walking = journey.State == JourneyState.Walking;
        int pose = walking ? (int)((OwnerGame.Session.Tick / 4 + person.Id) % 4) : 0;
        bool sitting = person.Activity == PersonActivity.Visiting &&
            (person.Role is "Audience" or "Attendee" || (person.Role == "Worker" && OwnerGame.Session.OutingFor(person.Id)?.Purpose != "Restroom"));
        string uniform = person.Role switch { "Staff" => "58768b", "Guest" => "8c788f", _ => CoatColors[variant % CoatColors.Length] };
        var sprite = Art($"person-{variant}-{uniform}-{pose}-{sitting}", 16, 29, p =>
        {
            string skin = SkinTones[variant % SkinTones.Length];
            string hair = HairTones[variant % HairTones.Length];
            int head = sitting ? 5 : 1;
            p.R(5, head + 1, 5, 6, hair); p.R(6, head + 1, 3, 5, skin);
            p.R(6, head, 3, 1, hair); p.R(8, head + 3, 2, 2, skin);
            if (variant % 3 == 0) p.R(5, head + 1, 2, 7, hair);
            p.R(7, head + 6, 2, 2, skin);
            p.R(5, head + 8, 5, 8, uniform); p.R(4, head + 9, 7, 5, uniform);
            p.R(6, head + 8, 2, 3, "d7d0bc"); p.R(9, head + 9, 1, 6, "5b6363");
            p.R(4, head + 13, 2, 3, uniform); p.R(4, head + 16, 2, 2, skin);
            p.R(6, head + 16, 4, 2, "3b4248");
            if (sitting)
            {
                p.R(5, 22, 7, 2, "4c565d"); p.R(10, 23, 2, 4, "36454e"); p.R(10, 27, 4, 2, "232b30");
                p.R(6, 24, 2, 4, "49555b"); p.R(6, 27, 3, 2, "272e32");
            }
            else
            {
                int stride = pose == 1 ? 2 : pose == 3 ? -2 : 0;
                p.R(5, 18, 2, 5, "414c56"); p.R(5 - stride, 22, 2, 5, "414c56");
                p.R(8, 18, 2, 5, "53606a"); p.R(8 + stride, 22, 2, 5, "53606a");
                p.R(5 - stride, 27, 3, 2, "202b33"); p.R(8 + stride, 27, 4, 2, "273238");
                if (variant % 4 == 2) { p.R(1, 18, 5, 4, "665447"); p.R(2, 17, 3, 1, "88735a"); }
            }
        });
        var at = (feet - new Vector2(8, 29)).Round();
        Rect(at.X + 2, at.Y + 27, 12, 2, "10151e75");
        bool left = walking && journey.RemainingRoute?.FirstOrDefault() is { } leg && leg.ToX < leg.FromX;
        if (left) DrawTextureRect(sprite, new Rect2(at, new Vector2(-16, 29)), false);
        else DrawTexture(sprite, at);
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
        else if (journey.State == JourneyState.Waiting || person.Activity == PersonActivity.WaitingForService)
        {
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
