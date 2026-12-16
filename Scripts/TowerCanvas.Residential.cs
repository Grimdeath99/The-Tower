using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class TowerCanvas
{
    // Both artwork and poses use these native coordinates. Leave a strip for
    // the entrance on the ground level and a matching window on the upper one.
    private readonly record struct HomeBay(char Code, int Level, int X, int Width)
    {
        public int Center => X + Width / 2;
        public bool DeskFacesRight => Code == 'O' && X == 15;
        public int StepX(int step) => X + 3 + (Width - 7) * (step <= 8 ? step : 16 - step) / 8;
    }

    private readonly record struct HomePost(int X, int Level, int Lift, PersonPose Pose, bool Left = false);
    private sealed record HomePlan(HomeBay[] Bays, HomePost[] Daytime, HomePost[] Beds,
        HomeBay? Stair, bool Foldaway, bool Owned, int Rank);
    private readonly Dictionary<string, HomePlan> _homePlans = [];
    private bool HomeBedtime => OwnerGame.Session.Hour is >= 22 or < 6;

    private HomePlan HomePlanFor(FacilityDefinition definition)
    {
        if (_homePlans.TryGetValue(definition.Id, out var cached)) return cached;
        var plan = definition.Residential!;
        List<HomeBay> bays = [];
        List<HomePost> beds = [], daytime = [], reading = [];
        HomeBay? stair = null;
        int span = definition.Width * Bay - 18;
        for (int level = 0; level < definition.Height; level++)
        {
            string row = plan.Level(level);
            for (int i = 0; i < row.Length; i++)
            {
                int start = span * i / row.Length;
                var bay = new HomeBay(row[i], level, 15 + start, span * (i + 1) / row.Length - start);
                bays.Add(bay);
                int c = bay.Center;
                switch (bay.Code)
                {
                    case 'U':
                        if (level == 0) stair = bay;
                        continue;
                    case 'B':
                        beds.Add(new(c - 2, level, -1, PersonPose.Sleep));
                        beds.Add(new(c - 2, level, 18, PersonPose.Sleep));
                        break;
                    case 'D':
                        beds.Add(new(c - 5, level, 3, PersonPose.Sleep));
                        beds.Add(new(c + 5, level, 3, PersonPose.Sleep, true));
                        break;
                    case 'X' or 'S':
                        beds.Add(new(c, level, 3, PersonPose.Sleep));
                        break;
                }
                // Use activity spaces first. A second person can read on the
                // bed edge in a compact home with fewer chairs than people.
                if (bay.Code is 'D' or 'B' or 'S')
                {
                    reading.Add(new(c, level, 6, PersonPose.Read));
                    continue;
                }
                daytime.Add(bay.Code switch
                {
                    'K' => new(c - 3, level, 0, PersonPose.Cook),
                    'T' => new(c - 4, level, 0, PersonPose.Eat),
                    'O' or 'X' or 'M' => new(c + (bay.DeskFacesRight ? -4 : 4), level, 0,
                        PersonPose.Keys, !bay.DeskFacesRight),
                    'L' => new(c, level, 0, PersonPose.Dine),
                    'R' => new(c, level, 0, PersonPose.Read),
                    'Y' => new(c - 3, level, -2, PersonPose.Watch),
                    'A' => new(c - 4, level, 0, PersonPose.Sketch),
                    'F' => new(c - 3, level, 3, PersonPose.Cycle),
                    'G' => new(c, level, 0, PersonPose.Watch),
                    'P' => new(c - 4, level, 0, PersonPose.Water),
                    'W' => new(c - 4, level, 0, PersonPose.Tinker),
                    _ => new(c, level, 0, PersonPose.Order)
                });
            }
        }
        daytime.AddRange(reading.Take(Math.Max(0, beds.Count - daytime.Count)));
        // Keep the 16-pixel actor envelope inside even the narrowest end bay.
        HomePost Fit(HomePost post) => post with { X = Math.Min(post.X, definition.Width * Bay - 11) };
        return _homePlans[definition.Id] = new(bays.ToArray(), daytime.Select(Fit).ToArray(), beds.Select(Fit).ToArray(),
            stair, bays.Any(b => b.Code == 'X'), definition.Operations.Model == "Condo", definition.MinimumRank);
    }

    private bool TryHomePost(RoomPresentation view, PersonState person,
        out Vector2 position, out PersonPose pose, out bool left)
    {
        var room = view.Room;
        var session = OwnerGame.Session;
        var definition = OwnerGame.Catalog.Get(room.DefinitionId);
        var plan = HomePlanFor(definition);
        var origin = new Vector2(room.X * Bay + 2, -room.Floor * Story - 8);
        position = origin;
        pose = PersonPose.Stand;
        left = false;
        if (person.Activity == PersonActivity.Working)
        {
            if (session.ServiceTaskForWorker(person.Id) is not { Status: ServiceTaskStatus.InProgress } job ||
                job.WorkerPersonId != person.Id || person.ServiceTargetId != room.Id) return false;
            bool upstairs = plan.Stair.HasValue && job.WorkDueTick is long due &&
                due - session.Tick < session.Tick - job.UpdatedTick && session.CanUsePrivateStair(room.Id, person.Id);
            var target = plan.Bays.First(b => b.Level == (upstairs ? 1 : 0) && b.Code != 'U');
            int width = definition.Width * Bay - 3;
            int workerX = job.Kind switch
            {
                ServiceTaskKind.Assistance => 8,
                ServiceTaskKind.Recycling => width/2,
                ServiceTaskKind.Linen => width-9,
                _ => target.X+2
            };
            position += new Vector2(workerX, 3 - target.Level * Story);
            pose = ServicePose(job.Kind);
            return true;
        }

        int index = session.ResidentialMemberIndex(room.Id, person.Id);
        if (index < 0 || index >= plan.Beds.Length || person.Activity != PersonActivity.Visiting) return false;
        // A member's place is tied to their contract position, never the number
        // currently at home. No frame history, camera state or RNG is involved.
        HomePost At(int halfHour)
        {
            if (halfHour is >= 44 or < 12) return plan.Beds[index];
            int first = halfHour is 36 or 12 ? 0 : (halfHour + (int)(room.Id % plan.Daytime.Length)) % plan.Daytime.Length;
            return plan.Daytime[(index + first) % plan.Daytime.Length];
        }
        int period = session.Hour * 2 + session.Minute / 30;
        var post = At(period);
        if (plan.Stair is { } stair)
        {
            long elapsed = (session.Tick + session.ClockOriginSeconds) % 1800;
            int freeWidth = definition.Width * Bay - 18 - stair.Width;
            int waitX = 15 + freeWidth * (2 * index + 1) / (2 * plan.Beds.Length);
            if (waitX >= stair.X) waitX += stair.Width;
            waitX = Math.Min(waitX, definition.Width * Bay - 11);
            var previous = person.CreatedAt >= session.Tick - elapsed
                ? new HomePost(waitX, 0, 0, PersonPose.Stand)
                : At((period + 47) % 48);
            long seconds = elapsed - index * 16;
            bool crossing = previous.Level != post.Level && seconds < 16 && !OwnerGame.EnvironmentPreferences.ReducedMotion;
            if ((post.Level > 0 || crossing) && !session.CanUsePrivateStair(room.Id, person.Id)) return false;
            if (crossing)
            {
                // Wake in turn or wait in the foreground while the stair is
                // occupied. A new sitter can use the vacated furniture.
                if (seconds < 0) post = previous.Pose == PersonPose.Sleep ? previous :
                    previous with { Lift = -3, Pose = PersonPose.Stand };
                else
                {
                    int step = previous.Level == 0 ? (int)seconds : 16 - (int)seconds;
                    position += new Vector2(stair.StepX(step), -4 * step);
                    pose = PersonPose.Walk;
                    left = previous.Level == 0 ? step >= 8 : step < 8;
                    return true;
                }
            }
        }
        position += new Vector2(post.X, -post.Level * Story - post.Lift);
        pose = !view.Powered && post.Pose is PersonPose.Keys or PersonPose.Cook ? PersonPose.Read : post.Pose;
        left = post.Left;
        return true;
    }
}
