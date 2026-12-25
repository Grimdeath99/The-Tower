using System.Text.Json.Nodes;
using VerticalDistrict.Core.Simulation;

public static partial class Program
{
    private const string DoubleId = "hotel-standard-double", TwinId = "hotel-standard-twin";

    private static void RegisterRoomPricing(Action<string, Action> test)
    {
        test("Room pricing: exact cents, malformed input, all homes and all guest types", PricingInventory);
        test("Room pricing: three apartments keep the old daily rent until the next term", PricingRental);
        test("Room pricing: a pending sale survives repricing and a completed sale leaves bulk scope", PricingCondo);
        test("Room pricing: two protected stays and a new booking on the third double", PricingHotel);
        test("Room pricing: zero and extreme nightly offers do not overflow or rebill", PricingHotelLimits);
        test("Room pricing: demolished, replaced, newly built and cross-tower targets are atomic", PricingStale);
        test("Room pricing: percentage-only listings migrate once", PricingMigration);
    }

    private static GameSession PricingTower(SimulationRules? rules = null, string location = "tokyo")
    {
        var g = new GameSession(Catalog, rules ?? Rules, Locations, location, sandbox: true);
        Succeed(g.BuildLobby(0, 0, 4, 1));
        return g;
    }

    private static void PricingInventory()
    {
        Check(GameSession.TryParseRoomPrice("$1,275.09", out long cents) && cents == 127_509 &&
            GameSession.TryParseRoomPrice("$92,233,720,368,547,758.07", out cents) && cents == long.MaxValue &&
            GameSession.TryParseRoomPrice("0", out cents) && cents == 0, "Room price precision or zero was lost.");
        foreach (string value in new[] { "", " ", "-1", "$-1", "1.230", "1,23", "1,234,", "92,233,720,368,547,758.08", "1e2" })
            Check(!GameSession.TryParseRoomPrice(value, out _), "Invalid listing accepted: " + value);

        int homes = 0, hotels = 0;
        foreach (var d in Catalog.Definitions.Where(d => d.Operations.Model is "Home" or "Condo" or "Hotel"))
        {
            bool guest = d.Operations.Model == "Hotel";
            if (guest) hotels++; else homes++;
            var g = PricingTower(location: d.Local?.OriginId ?? "tokyo");
            if (d.Height == 2) Succeed(g.BuildFloorSpan(1, 0, 32));
            string tab = guest ? "Hotel" : "Residential";
            Succeed(g.ValidateRoom(d.Id, 8, 0));
            Check(g.RoomOffers(tab).Count == 0, d.Id + " preview became editable.");
            long room = Build(g, d.Id, 8, 0);
            var snapshot = g.RoomOffers(tab);
            var only = snapshot.Single();
            Check(only.RoomId == room && only.DefinitionId == d.Id && only.Model == d.Operations.Model &&
                only.Editable && only.Category == tab && only.SignedMinor == null &&
                only.AskingMinor == Rules.For(d.Id)!.PriceMinor && g.RoomOffers("Offices").Count == 0 &&
                g.RoomOffers(guest ? "Residential" : "Hotel").Count == 0, d.Id + " inventory or base amount.");
            Succeed(g.ApplyRoomOffer(snapshot, room, long.MaxValue, true));
            var loaded = Restore(g);
            Check(loaded.OperationFor(room)!.PriceMinor == long.MaxValue &&
                loaded.RoomProspect(room, long.MaxValue).Chance == 0 && loaded.Serialize() == g.Serialize(),
                d.Id + " unaffordable price was rounded, capped or accepted by the market.");
            Succeed(loaded.ApplyRoomOffer(loaded.RoomOffers(tab), room, 0, false));
            Check(Restore(loaded).OperationFor(room)!.PriceMinor == 0, d.Id + " rejected a free listing.");
        }
        Check(homes == 83 && hotels == 75, "Missing residential or hotel designs.");
    }

    private static void PricingRental()
    {
        // Use the supported one-day term to cross two real billing boundaries in this fixture.
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Data, "simulation.rules.json")))!;
        json["management"]!["leaseDays"] = 1;
        var g = PricingTower(SimulationRules.Load(json.ToJsonString(), Catalog));
        // Keep homes in service through the second midnight. Unclean homes suspend rent.
        Build(g, "service-room", 4, 0);
        long first = Build(g, "studio", 8, 0);
        Until(g, () => g.TenantFor(first)?.LastOccupiedDay == 1, 14 * 3600, "No household moved in.");
        var signed = g.TenantFor(first)!;
        long second = Build(g, "studio", 12, 0), third = Build(g, "studio", 16, 0);
        long other = Build(g, "micro-studio", 20, 0), condo = Build(g, "one-bedroom-condo", 22, 0);
        long original = signed.AgreedRentMinor;
        var before = g.RoomOffers("Residential");
        Check(before.Single(r => r.RoomId == first).SignedMinor == original &&
            before.Single(r => r.RoomId == second).SignedMinor == null, "Mixed occupancy fixture.");
        Succeed(g.ApplyRoomOffer(before, first, 7100, false));
        Check(g.OperationFor(first)!.PriceMinor == 7100 && g.OperationFor(second)!.PriceMinor == original &&
            g.OperationFor(third)!.PriceMinor == original, "One-room edit reached another listing.");
        g = Restore(g);
        Succeed(g.ApplyRoomOffer(g.RoomOffers("Residential"), first, 7100, true));
        Check(new[] { first, second, third }.All(id => g.OperationFor(id)!.PriceMinor == 7100) &&
            g.OperationFor(other)!.PriceMinor == Rules.For("micro-studio")!.PriceMinor &&
            g.OperationFor(condo)!.PriceMinor == Rules.For("one-bedroom-condo")!.PriceMinor &&
            g.TenantFor(first)!.AgreedRentMinor == original, "Bulk applied to a different design or an existing contract.");
        var due = g.RoomProspect(first, 7100).DueTick;
        Check(due > g.Tick && g.RoomOffers("Residential").Single(r => r.RoomId == first).DueTick == due,
            "The schedule missed the incumbent household's renewal.");
        g.Advance(checked((int)(due - g.Tick - 1)));
        Check(g.World.Ledger.Single(e => e.EntityId == first && e.Category == "Lease.Home").AmountMinor == original &&
            g.TenantFor(first)!.AgreedRentMinor == original, "The old term used the proposed price.");
        Check(g.RoomProspect(first, 7100).Chance == 100, "An affordable renewal was not predicted.");
        var replay = Restore(g);
        g.Step(); replay.Step();
        var renewed = g.TenantFor(first)!;
        Check(g.Serialize() == replay.Serialize() && renewed.Id == signed.Id && renewed.RenewalDay > signed.RenewalDay &&
            renewed.MemberIds.SequenceEqual(signed.MemberIds) && renewed.AgreedRentMinor == 7100,
            "A renewal rerolled, replaced its household or lost the custom amount.");
        g.Advance(6 * 3600);
        long[] charges = g.World.Ledger.Where(e => e.EntityId == first && e.Category == "Lease.Home")
            .Select(e => e.AmountMinor).ToArray();
        Check(charges.SequenceEqual([original, 7100L]),
            $"Expected a single charge per night of {original}, then 7100 cents. Got [{string.Join(", ", charges)}].");
    }

    private static void PricingCondo()
    {
        const string design = "one-bedroom-condo";
        var g = PricingTower();
        long first = Build(g, design, 8, 0);
        Until(g, () => g.CondoStateFor(first) == CondoAvailability.PendingSale, 14 * 3600, "No accepted condo offer.");
        var pending = g.OwnershipFor(first)!;
        var quote = g.RoomOffers("Residential");
        Check(quote.Single().Editable && quote.Single().SignedMinor == pending.AgreedPriceMinor,
            "The accepted offer should have protected terms and an editable future listing.");
        Succeed(g.ApplyRoomOffer(quote, first, 123_456, false));
        Check(g.OwnershipFor(first)!.AgreedPriceMinor == pending.AgreedPriceMinor, "The buyer's price changed.");
        long second = Build(g, design, 12, 0), third = Build(g, design, 16, 0);
        g = Restore(g);
        var stale = g.RoomOffers("Residential");
        Until(g, () => g.CondoStateFor(first) == CondoAvailability.Owned, 600, "Sale never settled.");
        string purchased = g.Serialize();
        Check(!g.ApplyRoomOffer(stale, second, 100, true).Success && purchased == g.Serialize(),
            "A sale since preview partially changed the batch.");
        var current = g.RoomOffers("Residential");
        var sold = current.Single(r => r.RoomId == first);
        Check(!sold.Editable && sold.SignedMinor == pending.AgreedPriceMinor && current.Count(r => r.Editable) == 2 &&
            !g.ApplyRoomOffer(current, first, 0, false).Success && purchased == g.Serialize(), "An owner was repriced.");
        Succeed(g.ApplyRoomOffer(current, second, 2_500_001, true));
        g = Restore(g);
        Check(g.OperationFor(first)!.PriceMinor == 123_456 && g.OperationFor(second)!.PriceMinor == 2_500_001 &&
            g.OperationFor(third)!.PriceMinor == 2_500_001 && g.OwnershipFor(first)!.Id == pending.Id &&
            g.World.Ledger.Single(e => e.EntityId == first && e.Category == "Sales.Condo").AmountMinor == pending.AgreedPriceMinor &&
            g.World.Ledger.All(e => e.EntityId != first || e.Category != "Lease.Home"), "Sale, owner or eligible listing changed scope.");
        long cash = g.World.CashMinor;
        Succeed(g.BuyBackCondo(first));
        Check(g.World.CashMinor == cash - pending.AgreedPriceMinor &&
            !g.RoomOffers("Residential").Single(r => r.RoomId == first).Editable, "Buyback or departure protections failed.");
    }

    private static void PricingHotel()
    {
        var g = PricingTower();
        long first = Build(g, DoubleId, 8, 0);
        Until(g, () => g.HotelBookingFor(first)?.Status == HotelBookingStatus.CheckedIn, 13 * 3600,
            "The first guest did not check in.");
        long second = Build(g, DoubleId, 11, 0);
        Until(g, () => g.HotelBookingFor(second)?.Status == HotelBookingStatus.Reserved, 5 * 3600,
            "The second guest did not reserve.");
        long third = Build(g, DoubleId, 14, 0), twin = Build(g, TwinId, 17, 0);
        Build(g, "service-room", 20, 0);
        var occupied = g.HotelBookingFor(first)!;
        var reserved = g.HotelBookingFor(second)!;
        var snapshot = g.RoomOffers("Hotel");
        Check(snapshot.Count == 4 && snapshot.Count(row => row.DefinitionId == DoubleId) == 3 &&
            snapshot.Count(row => row.SignedMinor == 20_000) == 2 &&
            snapshot.Single(row => row.RoomId == third).SignedMinor == null, "Guest inventory mixed paid, reserved or free rooms.");
        var state = g.HotelStateFor(third);
        var ledger = g.World.Ledger.Count;
        Succeed(g.ApplyRoomOffer(snapshot, first, 21_500, true));
        Check(g.World.Ledger.Count == ledger && g.HotelBookingFor(first) == occupied && g.HotelBookingFor(second) == reserved &&
            g.HotelStateFor(third) == state && g.OperationFor(twin)!.PriceMinor == 20_000 &&
            new[] { first, second, third }.All(id => g.OperationFor(id)!.PriceMinor == 21_500),
            "Nightly rate damaged the neighboring twin, existing agreements, payments or readiness.");
        g = Restore(g);
        var saved = g.Serialize();
        Succeed(g.ApplyRoomOffer(g.RoomOffers("Hotel"), first, 21_500, true));
        Check(saved == g.Serialize(), "Repeating the nightly amount changed the schedule.");
        var replay = Restore(g);
        Until(g, () => g.HotelBookingFor(second)?.Status == HotelBookingStatus.CheckedIn &&
            g.HotelBookingFor(third)?.Status == HotelBookingStatus.CheckedIn, 6 * 3600, "New or reserved guest did not check in.");
        replay.Advance(checked((int)(g.Tick - replay.Tick)));
        Check(g.Serialize() == replay.Serialize() && g.HotelBookingFor(first) == occupied &&
            g.HotelBookingFor(second) is { AgreedNightlyPriceMinor: 20_000 } checkedIn && checkedIn.Id == reserved.Id &&
            checkedIn.PersonId == reserved.PersonId && checkedIn.ReservedAt == reserved.ReservedAt &&
            g.HotelBookingFor(third)!.AgreedNightlyPriceMinor == 21_500, "Replayed guests lost a quote, date or booking.");
        foreach (long id in new[] { first, second, third })
        {
            var stay = g.HotelBookingFor(id)!;
            var charge = g.World.Ledger.Single(e => e.EntityId == id && e.Category == "Sales.Hotel");
            Check(charge.AmountMinor == stay.Nights * stay.AgreedNightlyPriceMinor && charge.TimestampTicks == stay.CheckedInAt,
                "Stay should settle once at its own rate for the entire room.");
        }
        g = Restore(g);
        g.Advance(checked((int)(occupied.CheckoutAt - g.Tick)));
        Check(g.HotelBookings.Single(b => b.Id == occupied.Id).Status == HotelBookingStatus.CheckedOut &&
            g.OperationFor(first)!.Dirty && g.World.Ledger.Count(e => e.EntityId == first && e.Category == "Sales.Hotel") == 1,
            "Checkout failed, bypassed housekeeping or charged another night.");
        var task = g.ServiceTaskForRoom(first);
        Succeed(g.ApplyRoomOffer(g.RoomOffers("Hotel"), first, 8000, false));
        Check(g.OperationFor(first)!.Dirty && g.ServiceTaskForRoom(first) == task, "Changing a nightly rate reset housekeeping.");
    }

    private static void PricingHotelLimits()
    {
        var g = PricingTower();
        long room = Build(g, "hotel-room", 8, 0);
        Succeed(g.ApplyRoomOffer(g.RoomOffers("Hotel"), room, long.MaxValue, false));
        g = Restore(g);
        g.Advance(8 * 3600);
        Check(g.HotelBookingFor(room) == null && !g.AffordableForVisitor(room) &&
            g.OperationFor(room)!.PriceMinor == long.MaxValue, "Unaffordable stay overflowed, booked or lost precision.");
        Succeed(g.ApplyRoomOffer(g.RoomOffers("Hotel"), room, 0, false));
        Until(g, () => g.HotelBookingFor(room)?.Status == HotelBookingStatus.CheckedIn, 6 * 3600, "Zero-rate guest never arrived.");
        var stay = g.HotelBookingFor(room)!;
        Check(stay.AgreedNightlyPriceMinor == 0 && stay.ChargedMinor == 0 &&
            Restore(g).HotelBookingFor(room) == stay && g.RoomOffers("Hotel").Single().SignedMinor == 0,
            "A free checked-in stay was lost or treated as a vacancy.");
    }

    private static void PricingStale()
    {
        var g = PricingTower();
        long a = Build(g, "studio", 8, 0), b = Build(g, "studio", 12, 0);
        var snapshot = g.RoomOffers("Residential");
        void Reject(GameSession game, long value)
        {
            string before = game.Serialize();
            Check(!game.ApplyRoomOffer(snapshot, a, value, true).Success && before == game.Serialize(),
                "Invalid or stale submission partially committed.");
        }
        Reject(g, -1);
        Reject(Restore(g), 7100);
        long initial = g.OperationFor(b)!.PriceMinor;
        Succeed(g.SetPrice(b,initial + 1));
        Succeed(g.SetPrice(b,initial));
        Reject(g, 7100);
        snapshot = g.RoomOffers("Residential");
        Succeed(g.DemolishRoom(b));
        Reject(g, 7100);
        Build(g, "studio", 12, 0);
        Reject(g, 7100);
        snapshot = g.RoomOffers("Residential");
        Build(g, "studio", 16, 0);
        Reject(g, 7100);
    }

    private static void PricingMigration()
    {
        var g = PricingTower();
        long home = Build(g, "micro-studio", 8, 0), hotel = Build(g, DoubleId, 12, 0);
        var root = JsonNode.Parse(g.Serialize())!.AsObject();
        foreach (var op in root["operations"]!.AsArray().OfType<JsonObject>())
        {
            long room = op["roomId"]!.GetValue<long>();
            if (room != hotel && room != home) continue;
            op.Remove("priceMinor");
            op["askingPercent"] = room == hotel ? 120 : 80;
        }
        foreach (var value in new[] { "\"80\"", "80.5", "130" })
        {
            var bad = root.DeepClone();
            bad["operations"]!.AsArray().First(o => o!["askingPercent"] != null)!["askingPercent"] = JsonNode.Parse(value);
            try
            {
                GameSession.Deserialize(Catalog, Rules, Locations, bad.ToJsonString());
                throw new InvalidOperationException("Malformed percentage accepted.");
            }
            catch (VerticalDistrict.Core.Persistence.SaveValidationException) { }
        }
        var migrated = GameSession.Deserialize(Catalog, Rules, Locations, root.ToJsonString());
        Check(migrated.OperationFor(home)!.PriceMinor == 26_800 && migrated.OperationFor(hotel)!.PriceMinor == 24_000 &&
            !migrated.Serialize().Contains("askingPercent"), "Percentage-only offers did not use the original rounded daily or nightly amount.");
        Succeed(migrated.ApplyRoomOffer(migrated.RoomOffers("Residential"), home, 26_801, false));
        Check(Restore(migrated).OperationFor(home)!.PriceMinor == 26_801, "Reloading applied the old tier again.");
    }
}
