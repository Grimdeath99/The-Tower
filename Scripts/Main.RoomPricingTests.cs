using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task VerifyRoomPricing()
    {
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Room pricing: " + detail);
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

        void Filter(string query)
        {
            _pricingSearch.Text = query;
            _pricingSearch.EmitSignal(LineEdit.SignalName.TextChanged,query);
        }
        async Task Capture(string name)
        {
            if (DisplayServer.GetName() == "headless" || !OS.GetCmdlineUserArgs().Contains("--pricing-captures")) return;
            await Layout();
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var shot = GetViewport().GetTexture().GetImage();
            Check(shot.SavePng($"res://artifacts/pricing-{name}.png") == Error.Ok,"Screen capture");
        }
        void StartTower()
        {
            Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
            ResetSessionView();
            _runner.SetSpeed(0);
            Check(Session.BuildLobby(0,0,4,1).Success,"Lobby");
        }
        void Until(Func<bool> done, int seconds)
        {
            while (!done() && seconds-- > 0) Session.Step();
            Check(done(),"No move-in or arrival within the test window.");
        }
        long Build(string name, int bay)
        {
            var result = Session.BuildRoom(name,bay,0);
            Check(result.Success,result.Message);
            return result.EntityId!.Value;
        }
        long Ask(long id) => Session.OperationFor(id)!.PriceMinor;
        async Task CloseEditor()
        {
            Press("Close");
            await Layout();
        }
        void Reload()
        {
            var saved = Session.Serialize();
            Session = GameSession.Deserialize(Catalog,_rules,_locations,saved);
            Check(Session.Serialize() == saved,"Reload changed a listing or its contracts.");
            ResetSessionView();
            _runner.SetSpeed(0);
        }

        StartTower();
        long first = Build(HotelRoomTypes.Double,8);
        Until(() => Session.HotelBookingFor(first)?.Status == HotelBookingStatus.CheckedIn,13*3600);
        long second = Build(HotelRoomTypes.Double,11);
        Until(() => Session.HotelBookingFor(second)?.Status == HotelBookingStatus.Reserved,5*3600);
        long third = Build(HotelRoomTypes.Double,14), twin = Build(HotelRoomTypes.Twin,17);
        Build("service-room",20);
        var stay = Session.HotelBookingFor(first)!;
        var reserved = Session.HotelBookingFor(second)!;
        Refresh();
        ShowSidebarHome(true);
        await Layout();
        _manageControls["nav-Pricing"].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(EditingOffers && _offerSelected != 0,"Open without offices");
        Press("PricesOffices");
        Check(!_offerDraft.Editable && _offerSingle.Disabled,"Empty offices");
        Press("PricesHotel");
        Press("Suite"+first);
        Filter("No such guest");
        Check(!_offerDraft.IsVisibleInTree() && _offerAll.Disabled,"No matches");
        Filter($"Guest #{stay.PersonId}");
        await Layout();
        Check(_offerSelected == first && _offerAll.Text.EndsWith("(3)") && _hiddenPrices.Visible &&
            _hiddenPrices.Text.StartsWith("2 of 3") && _pricingScope.Text.Contains("reserved"),"Hidden matches or status breakdown");
        Press("PriceSort");
        Type("215");
        Check(_offerFeedback.Text.Contains("$215/night") && _offerChance.Text.Contains(Session.RoomProspect(first,21_500).Chance+"%"),
            "Nightly rate or forecast");
        await Capture("hotel");
        Press("ApplyType");
        Check(new[]{ first,second,third }.All(id => Ask(id) == 21_500) && Ask(twin) == 20_000 &&
            Session.HotelBookingFor(first) == stay && Session.HotelBookingFor(second) == reserved,"Guest terms changed");
        await CloseEditor();
        Reload();
        OpenPricing(second);
        await Layout();
        Check(_offerSelected == second && _offerDraft.Text == "215","Saved booking selection");
        Filter("Reserved");
        Check(_offerSelected == second && _hiddenPrices.Visible,"Reserved search");
        Press("ApplyType");
        await CloseEditor();
        Until(() => Session.HotelBookingFor(second)?.Status == HotelBookingStatus.CheckedIn &&
            Session.HotelBookingFor(third)?.Status == HotelBookingStatus.CheckedIn,6*3600);
        Check(Session.HotelBookingFor(second)!.AgreedNightlyPriceMinor == 20_000 &&
            Session.HotelBookingFor(third)!.AgreedNightlyPriceMinor == 21_500 &&
            new[]{first,second,third}.All(id => World.Ledger.Count(e => e.EntityId == id && e.Category == "Sales.Hotel") == 1),
            "Check-in and settlement");

        StartTower();
        Build("service-room",4);
        long home = Build("studio",8);
        Until(() => Session.TenantFor(home)?.LastOccupiedDay == 1,14*3600);
        long next = Build("studio",12), last = Build("studio",16), other = Build("micro-studio",20);
        long original = Session.TenantFor(home)!.AgreedRentMinor, otherPrice = Ask(other);
        Build("one-bedroom-condo",22);
        Refresh();
        OpenPricing(home);
        await Layout();
        Check(_offerSingle.Text.EndsWith("home"),"Rental category");
        Type("71");
        KeyPress(Key.Enter);
        Check(Ask(home) == 7100 && Ask(next) == original && Ask(last) == original,"Enter changed another apartment");
        await CloseEditor();
        Reload();
        OpenPricing(home);
        await Layout();
        Check(_offerDraft.Text == "71" && !_offerAll.Disabled && _offerAll.Text.EndsWith("(3)"),"Copy existing listing");
        await Capture("residential");
        Press("ApplyType");
        Check(Ask(next) == 7100 && Ask(last) == 7100 && Ask(other) == otherPrice &&
            Session.TenantFor(home)!.AgreedRentMinor == original,"Bulk home terms");
        Press("Suite"+other);
        Type("0");
        Press("ApplyOne");
        Check(Ask(other) == 0,"Free unit");
        Type("$92,233,720,368,547,758.07");
        Press("ApplyOne");
        Check(Ask(other) == long.MaxValue,"Maximum listing");
        Type("12,34");
        Check(_offerSingle.Disabled && _offerAll.Disabled,"Invalid grouped amount");
        KeyPress(Key.Escape);
        await Layout();
        Reload();
        Check(Ask(other) == long.MaxValue && Ask(home) == 7100,"Reloaded amounts");
        Check(Session.BuildFloorSpan(1,0,60).Success,"Upper floor");
        long duplex = Build("family-duplex",32);
        OpenPricing(RoomAt(32,1)!.Id);
        await Layout();
        Check(_offerSelected == duplex && _offerAll.Text.EndsWith("(1)"),"Parent identity");
        Press("Pick80");
        Type("99.50");
        Press("PricesHotel");
        Press("PricesResidential");
        Check(_offerSelected == duplex && _offerDraft.Text == OfferDollars(Ask(duplex)),"Tab memory or forgotten draft");
        Press("Suite"+home);
        Type("81");
        Check(Session.DemolishRoom(last).Success,"Remove stale target");
        long replacement = Build("studio",16);
        Press("ApplyType");
        Check(Ask(home) == 7100 && Ask(next) == 7100 && Ask(replacement) == original &&
            _offerFeedback.Text.Contains("No prices changed"),"Stale batch");
        Press("Suite"+replacement);
        Check(_offerSelected == replacement,"Missing replacement");
        await CloseEditor();

        StartTower();
        const string condo = "one-bedroom-condo";
        long owner = Build(condo,8);
        Until(() => Session.CondoStateFor(owner) == CondoAvailability.PendingSale,14*3600);
        long listed = Build(condo,12), neighbor = Build(condo,16);
        var signedSale = Session.OwnershipFor(owner)!.AgreedPriceMinor;
        Reload();
        OpenPricing(listed);
        await Layout();
        Check(_offerAll.Text.EndsWith("(3)"),"Pending listing missing");
        Type("$25,000.01");
        Until(() => Session.CondoStateFor(owner) == CondoAvailability.Owned,600);
        var before = Session.Serialize();
        Press("ApplyType");
        Check(_offerAll.Text.EndsWith("(2)") && Session.Serialize() == before,"Sale did not invalidate the bulk preview");
        Type("$25,000.01");
        await Capture("condo");
        Press("ApplyType");
        Press("Suite"+owner);
        Check(!_offerDraft.Editable && !_offerSingle.IsVisibleInTree() && Ask(listed) == 2_500_001 &&
            Ask(neighbor) == 2_500_001 && Session.OwnershipFor(owner)!.AgreedPriceMinor == signedSale,"Sale record");
        await CloseEditor();
        Reload();
        OpenPricing(owner);
        await Layout();
        Check(!_offerDraft.Editable && World.Ledger.Count(e => e.EntityId == owner && e.Category == "Sales.Condo") == 1 &&
            !World.Ledger.Any(e => e.EntityId == owner && e.Category == "Lease.Home"),"Saved ownership");
        await CloseEditor();
        GD.Print("ROOM_PRICING_PASS: real unit searches, mixed bulk scope, exact cents, sale and replacement checks, saved agreements and check-in.");
    }
}
