using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyElevatorMaintenance()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Elevator maintenance · " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        var original = Session;
        try
        {
            ShowSidebarHome(false);
            if (OS.GetCmdlineUserArgs().Contains("--transit-captures") && DisplayServer.GetName() != "headless")
            {
                Session = MorningDistrictScenario.Create(Catalog, _rules, _locations);
                ResetSessionView();
                _runner.SetSpeed(0);
                SelectBank(1);
                for (int i = 0; i < 6; ++i) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Check(!_maintainLift.Disabled, "Morning rush should have a working, worn bank.");
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = GetViewport().GetTexture().GetImage();
                Check(image.SavePng("res://artifacts/transit-maintenance.png") == Error.Ok, "Capture failed.");
            }

            var game = new GameSession(Catalog, _rules, _locations);
            Build(game.World.BuildFloor(1));
            Build(game.BuildRoom("lobby", 0, 0));
            Build(game.Transport.InstallBank(new BankDefinition(1, 25, 0, 1, [0, 1], 8, 2, 1), _rules.ElevatorCostMinor));
            Session = game;
            ResetSessionView();
            _runner.SetSpeed(0);
            SelectBank(1);
            Check(_maintainLift.IsVisibleInTree() && _maintainLift.Disabled && _liftCondition.Text == "100%", "New bank");
            Build(game.Transport.RequestJourney(9001, 0, 25, 1, 25, false, 1200));
            for (int t = 0; t < 120 && game.Transport.JourneyFor(9001)?.State != JourneyState.Arrived; t++) game.Step();
            Build(game.Transport.ForgetJourney(9001));
            Refresh();
            long price = game.LiftServicePrice(false);
            Check(!_maintainLift.Disabled && _maintainLift.Text.Contains(Money(price)), "Service quote");
            long balance = World.CashMinor;
            await ClickPlacementControl(_maintainLift);
            Check(game.Transport.MaintenanceFor(1)?.WorkRemaining == LiftMaintenance.ServiceMinutes
                && _maintainLift.Disabled && _findLiftCrew.Visible && World.CashMinor == balance, "Queued service without a crew");
            await ClickPlacementControl(_findLiftCrew);
            Check(_sidebarCategory == "Utilities" && _roomList.HasNode("service-room"), "Crew link");
            var depot = game.BuildRoom("service-room", 8, 0);
            Build(depot);
            Build(game.SetStaff(depot.EntityId!.Value, 1));
            game.Advance(660);
            SelectBank(1);
            Check(_maintainLift.Disabled && !_findLiftCrew.Visible && _liftCondition.Text == "100%" &&
                game.Transport.MaintenanceFor(1)?.WorkRemaining == 0, "Restored condition");
            Check(World.Ledger.Single(e => e.Description.Contains("Bank 1 elevator parts")).AmountMinor == -price,
                "Parts must be billed once at completion.");
            GD.Print("ELEVATOR_MAINTENANCE_PASS: inspector order, crew link, condition and one charge at completion.");
        }
        finally
        {
            Session = original;
            ResetSessionView();
            ShowSidebarHome(false);
        }
    }
}
