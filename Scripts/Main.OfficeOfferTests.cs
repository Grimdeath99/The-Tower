using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyRenewalOffers()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Office offers: " + detail);
        }
        async Task Layout()
        {
            for (int i = 0; i < 4; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        void Type(string amount)
        {
            _offerDraft.Text = amount;
            _offerDraft.EmitSignal(LineEdit.SignalName.TextChanged,amount);
        }
        void Press(string name) =>
            _offerWindow!.FindChild(name,true,false)!.EmitSignal(BaseButton.SignalName.Pressed);
        void KeyPress(Key key)
        {
            foreach (bool down in new[] {true,false})
            {
                if (!EditingOffers) return;
                using var input = new InputEventKey { Keycode = key, Pressed = down };
                _offerWindow!.PushInput(input,true);
            }
        }
        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        ResetSessionView();
        _runner.SetSpeed(0);
        ShowSidebarHome(true);
        ChangeDirectory("Tenants");
        await Layout();
        _offerEntry.GrabFocus();
        _offerEntry.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(EditingOffers && !_offerDraft.Editable && _offerSingle.Disabled && _offerAll.Disabled,"Empty portfolio");
        Press("Close");
        await Layout();
        Check(!EditingOffers && _offerEntry.HasFocus() && _runner.Speed == 0,"Return to paused directory");

        const string law = "office-legal-duplex";
        Check(Session.BuildLobby(0,0,4,1).Success && Session.BuildFloorSpan(1,0,120).Success &&
            Session.Transport.BuildStair(0,5,_rules.StairCostMinor).Success,"Lobby and second floor");
        long Build(string name, int bay)
        {
            var result = Session.BuildRoom(name,bay,0);
            Check(result.Success,result.Message);
            return result.EntityId!.Value;
        }
        long first = Build(law,8), second = Build(law,20);
        Session.SetOfficeAsk(second,80);
        Session.Advance(14*3600);
        long vacant = Build(law,32), other = Build("office-engineering",44);
        Session.Advance(3600);
        long engineering = Session.OperationFor(other)!.PriceMinor;
        var signed = Session.TenantFor(first)!.AgreedRentMinor;

        Refresh();
        RefreshManage();
        _runner.SetSpeed(2);
        OpenRenewals();
        long tick = Session.Tick;
        await Layout();
        Check(_offerSelected == second && Session.Tick == tick && BlocksWorldInput, "Order and pause");
        Type("125.50");
        Press("Suite"+first);
        await Layout();
        Check(_offerAll.Text.EndsWith("(3)") && _offerDraft.Text == OfferDollars(signed),"Same-type count or discarded draft");
        foreach (string invalid in new[] {"", "-2", "1,23", "7.001", "92233720368547758.08"})
        {
            Type(invalid);
            Check(_offerSingle.Disabled && _offerAll.Disabled && _offerFeedback.Text.Length > 0,"Validation " + invalid);
        }
        foreach (string valid in new[] { "0", "$1,250", "92233720368547758.07", "625" })
        {
            Type(valid);
            Check(!_offerSingle.Disabled && !_offerAll.Disabled && _offerDraft.Text == valid,"Precision " + valid);
        }
        Check(_offerChance.Text.Contains(Session.OfficeProspect(first,62_500).Chance + "%"), "Preview shares decision logic");
        await Layout();
        if (DisplayServer.GetName() != "headless" && OS.GetCmdlineUserArgs().Contains("--offices-capture"))
        {
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var shot = GetViewport().GetTexture().GetImage();
            Check(shot.SavePng("res://artifacts/renewal-offers.png") == Error.Ok,"Screen capture");
        }
        KeyPress(Key.Enter);
        await Layout();
        Check(Session.OperationFor(first)!.PriceMinor == 62_500 && Session.OperationFor(vacant)!.PriceMinor != 62_500 &&
            Session.TenantFor(first)!.AgreedRentMinor == signed, "Enter must affect one next offer");
        Press("ApplyType");
        await Layout();
        Check(new[] {first,second,vacant}.All(id => Session.OperationFor(id)!.PriceMinor == 62_500) &&
            Session.OperationFor(other)!.PriceMinor == engineering && Session.TenantFor(vacant) == null &&
            Session.Tick == tick && _offerSelected == first, "Same definition scope or clock");
        Type("0");
        KeyPress(Key.Escape);
        Check(!EditingOffers && _runner.Speed == 2 && Session.OperationFor(first)!.PriceMinor == 62_500,"Escape and running clock");
        _runner.SetSpeed(0);
        await Layout();
        for (int i = 0; i < 6; i++) Build("office",56 + i * 5);
        Build("office-open-plan",88);
        var tail = Session.OfficeOffers().Last();
        OpenRenewals();
        await Layout();
        Press("Suite"+tail.RoomId);
        await Layout();
        Check(_offerSchedule.ScrollVertical > 0 && _offerSelected == tail.RoomId,"Scroll to selected office");
        Press("Close");
        await Layout();
        GD.Print("OFFICE_RENEWALS_PASS: keyboard, focus, pause, scrolling, projected decision, exact prices, mixed occupancy and bulk scope.");
    }
}
