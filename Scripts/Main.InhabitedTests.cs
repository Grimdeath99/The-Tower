using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyInhabited()
    {
        static void Check(bool success, string message)
        {
            if (!success) throw new InvalidOperationException("Inhabited district: " + message);
        }
        StartDistrict(new(DistrictScenario.Inhabited));
        Check(Session.Tick == 0 && World.Rooms.Count == 11 && Session.Operations.Count == World.Rooms.Count,
            "Missing room registrations.");
        SwitchSpeed(1);
        _Process(0.5);
        Check(Session.Tick == 30, "The game clock did not advance at normal speed.");
        SwitchSpeed(0);
        _Process(1);
        Check(Session.Tick == 30, "The paused session advanced.");
        Session.Advance(285);
        Refresh();
        Check(Session.RegisteredPopulation == 8 && Session.PhysicalPopulation >= 8, "Missing first shift.");
        await CaptureManagementView("inhabited-morning");

        var control = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
        var cafe = World.Rooms.Single(r => r.DefinitionId == "cafe");
        var office = World.Rooms.Single(r => r.DefinitionId == "office");
        var staff = Session.TenantFor(office.Id)!.MemberIds;
        Canvas.Pan(new Vector2(-3900, 0));
        Session.Advance(14340);
        for (int i = 0; i < 2700 && !Session.FoodOrders.Any(o => staff.Contains(o.PersonId)
                 && o.Status == FoodOrderStatus.Serving); i++) Session.Step();
        var lunch = Session.FoodOrders.First(o => staff.Contains(o.PersonId) && o.Status == FoodOrderStatus.Serving);
        var money = Session.WalletBalance(lunch.PersonId);
        Check(Session.OutingFor(lunch.PersonId)?.OriginRoomId == office.Id && money >= lunch.AgreedPriceMinor,
            "Lunch had no assignment or budget.");
        var path = System.IO.Path.Combine(_saveDirectory, "break.json");
        Check(SaveTo(path), "Could not save an active break.");
        LoadFrom(path);
        Canvas.ResetView();
        SelectedId = cafe.Id;
        Refresh();
        await CaptureManagementView("inhabited-lunch");
        Session.Advance(checked((int)(lunch.CompletesAt - Session.Tick + 1)));
        Check(Session.Activity.Served >= Session.FoodOrders.Count(o => o.Status == FoodOrderStatus.Completed)
            + Session.RetailOrders.Count(o => o.Status == FoodOrderStatus.Completed), "Services missing from diagnostics.");
        Check(Session.WalletBalance(lunch.PersonId) == money - lunch.AgreedPriceMinor, "Worker debit mismatch.");
        for (int i = 0; i < 3600 && Session.OutingFor(lunch.PersonId) != null; i++) Session.Step();
        Check(Session.People.Any(p => p.Id == lunch.PersonId && p.RoomId == office.Id && p.Activity == PersonActivity.Visiting),
            "Employee failed to return from lunch.");
        control.Advance((int)(Session.Tick - control.Tick));
        Check(control.Serialize() == Session.Serialize(), "Offscreen or reloaded activity diverged.");
        OpenManagementLoop();
        _managementView.Select(3);
        RefreshManagementLoop();
        await CaptureManagementView("inhabited-activity");
        _managementDialog.Hide();
        GD.Print($"INHABITED_SMOKE_PASS worker {lunch.PersonId}, order {lunch.Id}, " +
            $"balance {money} to {Session.WalletBalance(lunch.PersonId)}, resumed shift at {Session.ClockText}. " +
            $"Same state after panning away and loading during service. {Session.Activity}");
    }
}
