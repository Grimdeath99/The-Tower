using Godot;
using System.Text.Json;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyTransportAccessInspection()
    {
        void Must(CommandResult result) { if (!result.Success) throw new Exception(result.Message); }
        // The panel converts the second lift into a rank-2 service bank.
        Session = new GameSession(Catalog, _rules, _locations, sandbox: true);
        Must(Session.World.BuildFloor(1));
        Must(Session.BuildRoom("lobby", 0, 0)); Must(Session.BuildRoom("service-room", 8, 0));
        var room = Session.BuildRoom("office", 0, 1); Must(room); var roomId = room.EntityId!.Value;
        Must(Session.SetOpen(roomId, false));
        Must(Session.Transport.InstallBank(new(1, 27, 0, 1, [0, 1]), _rules.ElevatorCostMinor));
        // Explicit worn acceptance fixture; production wear and money rules are unchanged.
        var worn = Session.CaptureSnapshot();
        worn = worn with { Operations = worn.Operations.Select(op => op.RoomId == roomId
            ? op with { Condition = 50, Cleanliness = 50 } : op).ToArray() };
        Session = GameSession.Deserialize(Catalog, _rules, _locations, JsonSerializer.Serialize(worn, SimulationRules.JsonOptions));
        ResetSessionView(); _runner.SetSpeed(0);
        if (Session.RepairRoom(roomId).Success || Session.DiagnoseServiceAccess(roomId).Status != RouteStatus.AccessDenied)
            throw new Exception("Public-only transport admitted a duty worker.");
        var taskId = Session.ServiceTaskForRoom(roomId)!.Id;
        SelectedId = roomId; OpenSelectedFacility(); RefreshFacilityLiveState();
        var before = Session.Serialize();
        if (!BlocksWorldInput || !_facilityLiveText.Text.Contains("Public access: connected · duty access from staffed depot: unreachable")
            || !_facilityLiveText.Text.Contains("Duty route:"))
            throw new Exception("Facility inspection concealed the activity-specific access failure.");
        await CaptureManagementView("transport-access-blocked"); _facility.Hide();
        if (Session.Serialize() != before) throw new Exception("Blocked-duty inspection changed paused state.");
        Must(Session.Transport.InstallBank(new(2, 25, 0, 1, [0, 1]), _rules.ElevatorCostMinor));
        SelectBank(2);
        _transportPanel.OpenFor(Session);
        ((Button)_transportPanel.FindChild("ConfigureBank", true, false)).EmitSignal(BaseButton.SignalName.Pressed);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!LiftManagementOpen || !_lmConfiguringBank || _lmBankId != 2 || _lmAccess.Disabled)
            throw new Exception("Transport did not open the selected bank in Elevator Management.");
        _lmAccess.Select(1);
        _lmAccess.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
        _lmApply.EmitSignal(BaseButton.SignalName.Pressed);
        if (!_lmConfirm.Visible || !_lmAccessInfo.Text.Contains("Housekeeping duty") || _lmBank.Definition.ServiceOnly)
            throw new Exception("Duty access should preview the affected routes before confirmation.");
        _lmConfirm.EmitSignal(BaseButton.SignalName.Pressed);
        if (!BlocksWorldInput || Session.DiagnoseServiceAccess(roomId).Status != RouteStatus.Reachable || !Session.IsAccessible(roomId))
            throw new Exception("Service access control did not preserve separate public and duty routes.");
        before = Session.Serialize(); await CaptureManagementView("transport-access-service"); _lmWindow.Hide();
        if (Session.Serialize() != before) throw new Exception("Transport access inspection changed paused state.");
        Must(Session.RepairRoom(roomId));
        var worker = Session.ServiceTaskForRoom(roomId)!.WorkerPersonId!.Value;
        SelectPerson(worker); OpenPeople();
        if (!_personDetails.Text.Contains("Journey purpose: Housekeeping duty"))
            throw new Exception("Person inspection omitted current duty purpose.");
        _peopleDialog.Hide();
        var resumed = GameSession.Deserialize(Catalog, _rules, _locations, Session.Serialize());
        for (var second = 0; second < 2400 && Session.People.Any(p => p.Id == worker); second++) { Session.Step(); resumed.Step(); }
        if (Session.Serialize() != resumed.Serialize() || Session.People.Any(p => p.Id == worker)
            || Session.ServiceTasks.Single(task => task.Id == taskId).Status != ServiceTaskStatus.Completed)
            throw new Exception("Permitted service failed work, physical return or saved continuation.");
        GD.Print("TRANSPORT_ACCESS_SMOKE_PASS: blocked public-only duty route, pure facility inspection, validated service access control, purpose readout, repaired work and exact saved return.");
    }
}
