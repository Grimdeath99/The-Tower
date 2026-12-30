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
            for (int i = 0; i < LiftMaintenance.UnitsPerPoint * 2; i++)
            {
                Build(game.Transport.RequestJourney(9001, i % 2, 25, 1 - i % 2, 25, false, 1200));
                for (int t = 0; t < 120 && game.Transport.JourneyFor(9001)?.State != JourneyState.Arrived; t++) game.Step();
                Build(game.Transport.ForgetJourney(9001));
                if (i == 0)
                {
                    Refresh();
                    Check(_maintainLift.Disabled && _liftCondition.Text == "100%", "First trip already caused visible wear.");
                }
            }
            Refresh();
            long price = game.LiftServicePrice(false);
            Check(_liftCondition.Text == "99%" && !_maintainLift.Disabled && _maintainLift.Text.Contains(Money(price)), "Heavy traffic cap and service quote");
            long balance = World.CashMinor;
            OpenLiftManagement(1, configureBank: true);
            Check(_lmConditionBar.Value == 99 && !_lmMaintain.Disabled && _lmMaintain.Text.Contains(Money(price)),
                "Bank tab should show condition and maintenance quote");
            _lmMaintain.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_lmConfirm.Visible && _lmNotice.Text.Contains(Money(price)), "Review maintenance cost");
            _lmCancel.EmitSignal(BaseButton.SignalName.Pressed);
            Check(game.Transport.MaintenanceFor(1)?.WorkRemaining == 0 && World.CashMinor == balance, "Cancel maintenance");
            _lmWindow.Hide();
            await ClickPlacementControl(_maintainLift);
            Check(game.Transport.MaintenanceFor(1)?.WorkRemaining == LiftMaintenance.ServiceMinutes
                && _maintainLift.Disabled && _findLiftCrew.Visible && World.CashMinor == balance, "Queued service without a crew");
            OpenLiftManagement(1, configureBank: true);
            Check(_lmMaintain.Disabled && _lmCondition.Text.Contains("Waiting for a crew"), "Show pending service in bank editor");
            _lmWindow.Hide();
            await ClickPlacementControl(_findLiftCrew);
            Check(_sidebarCategory == "Utilities" && _roomList.HasNode("service-room"), "Crew link");
            var depot = game.BuildRoom("service-room", 8, 0);
            Build(depot);
            Build(game.SetStaff(depot.EntityId!.Value, 1));
            game.Advance(60);
            SelectBank(1);
            Check(_liftServiceInfo.Text.Contains("1 on elevator duty") &&
                game.StaffSummaries.Single() is { Available: 0, ElevatorCrew: 1, Working: 1 }, "Elevator crew allocation");
            game.Advance(600);
            SelectBank(1);
            Check(_maintainLift.Disabled && !_findLiftCrew.Visible && _liftCondition.Text == "100%" &&
                game.Transport.MaintenanceFor(1)?.WorkRemaining == 0, "Restored condition");
            Check(World.Ledger.Single(e => e.Description.Contains("Bank 1 elevator parts")).AmountMinor == -price,
                "Parts must be billed once at completion.");
            GD.Print("ELEVATOR_MAINTENANCE_PASS: paced wear, priority crew assignment, inspector order and one charge at completion.");
        }
        finally
        {
            Session = original;
            ResetSessionView();
            ShowSidebarHome(false);
        }
    }
}
