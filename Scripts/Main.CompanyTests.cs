using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

namespace VerticalDistrict.Game;

public partial class Main
{
    private async Task CompanySmoke()
    {
        bool capture = OS.GetCmdlineUserArgs().Contains("--company-capture") && DisplayServer.GetName() != "headless";
        if (DisplayServer.GetName() == "headless") GetWindow().Size = new(1672,940);
        static void Check(bool success, string detail)
        {
            if (!success) throw new InvalidOperationException("Company names: " + detail);
        }
        static void Build(CommandResult result) => Check(result.Success, result.Message);
        async Task Layout()
        {
            for (int i=0;i<4;i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Capture(string name)
        {
            if (!capture) return;
            _statusPanel.Hide();
            await Layout();
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.SavePng($"res://artifacts/company-{name}.png") == Error.Ok, "Capture "+name);
        }
        T Field<T>(string key) where T : Control => (T)_companyNamesDialog!.FindChild(key,true,false)!;
        void Press(string key) => Field<Button>(key).EmitSignal(BaseButton.SignalName.Pressed);
        void Choose(string key, int index)
        {
            var list = Field<OptionButton>(key);
            list.Select(index);
            list.EmitSignal(OptionButton.SignalName.ItemSelected,index);
        }
        void Type(string value)
        {
            var draft = Field<LineEdit>("NewName");
            draft.Text = value;
            draft.EmitSignal(LineEdit.SignalName.TextChanged,value);
        }
        string[] Suggestions() => Enumerable.Range(0,6).Select(i => Field<Button>("Suggestion"+i).Text).ToArray();
        void Submit() => _companyNamesDialog!.EmitSignal(AcceptDialog.SignalName.Confirmed);

        Session = new GameSession(Catalog,_rules,_locations,sandbox:true);
        ResetSessionView();
        ShowSidebarHome(false);
        ShowBuildCategory("Offices");
        await Layout();
        var original = Session.Serialize();
        _runner.SetSpeed(4);
        _browseCompanyNames.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(SimulationPaused && _companyNamesDialog!.Visible && _companyNamesDialog.GetOkButton().Disabled &&
            Field<OptionButton>("Tenant").ItemCount == 1 && Field<OptionButton>("Location").ItemCount == 14 &&
            Field<OptionButton>("OfficeType").ItemCount == 25 + ThemedRooms.Count(r => r.Role == "Office"),"Empty tower browsing");
        var localAuto = Suggestions();
        Choose("Location",0);
        Check(!localAuto.SequenceEqual(Suggestions()),"Location did not change suggestions");
        Check(Field<Button>("Local").Disabled,"Global local pool");
        Choose("Location",2);
        Press("Modern");
        var modern = Suggestions();
        Press("Local");
        Check(!modern.SequenceEqual(Suggestions()),"Style did not change suggestions");
        var before = Suggestions();
        Press("Shuffle");
        Check(!before.SequenceEqual(Suggestions()) && Suggestions().Distinct().Count() == 6,"Shuffle");
        Press("Suggestion2");
        Check(Field<LineEdit>("NewName").Text == Suggestions()[2] && !Field<Button>("Copy").Disabled,"Select and copy");
        _companyNamesDialog!.Hide();
        Check(_runner.Speed == 4 && !SimulationPaused && original == Session.Serialize(),"Browsing, cancel or clock hold");
        _runner.SetSpeed(0);
        await Layout();

        Build(Session.BuildLobby(0,0,14,1));
        for (int floor=1; floor<=6; floor++) Build(Session.BuildFloorSpan(floor,0,30));
        for (int level=0; level<6; level++) Build(Session.Transport.BuildStair(level,5,_rules.StairCostMinor));
        Build(Session.Transport.InstallBank(new BankDefinition(1,3,0,6,Enumerable.Range(0,7).ToArray()),_rules.ElevatorCostMinor));
        Build(Session.BuildRoom("office-legal-duplex",6,1));
        Build(Session.BuildRoom("office-engineering",18,1));
        Build(Session.BuildRoom("office",6,3));
        Build(Session.BuildRoom("office-accounting",13,3));
        Build(Session.BuildRoom("office-publishing",6,4));
        Build(Session.BuildRoom("office-software",19,4));
        Build(Session.BuildRoom("local-osaka-office-1",0,1));
        Build(Session.BuildRoom("service-room",0,2));
        Build(Session.BuildRoom("cafe",14,0));
        Session.Advance(86400 + 10*3600 + 30*60 - Session.ClockOriginSeconds);
        ResetSessionView();
        ShowSidebarHome(false);
        Canvas.ChangeZoom(1.13f/Canvas.Zoom);
        Canvas.Pan(new Vector2(Canvas.Size.X*.46f,Canvas.Size.Y*.54f)-Canvas.CellCenter(15,3));
        long id = RoomAt(6,1)!.Id, other = RoomAt(6,3)!.Id;
        var lease = Session.TenantFor(id)!;
        var small = Session.OfficeCompany(other);
        Check(lease != null && small.Length != 0,"Signing");
        long kitchen = RoomAt(0,1)!.Id;
        OpenCompanyNames(kitchen);
        await Layout();
        var types = Field<OptionButton>("OfficeType");
        Check(Field<OptionButton>("Tenant").Selected > 0 && types.GetItemText(types.Selected) == "Sakai Test Kitchen",
            "Cross-city tenant selection");
        _companyNamesDialog!.Hide();
        await Layout();
        OpenOfficeControls(id);
        await Layout();
        _manageControls["company-names"].EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(Field<LineEdit>("NewName").Text == Session.OfficeCompany(id) &&
            Field<OptionButton>("OfficeType").GetItemText(Field<OptionButton>("OfficeType").Selected) == "Law Firm",
            "Wrong initial contract");
        int law = Field<OptionButton>("Tenant").Selected;
        Choose("OfficeType",0);
        Press("Suggestion0");
        Check(Field<OptionButton>("Tenant").Selected == 0 && _companyNamesDialog!.GetOkButton().Disabled,
            "Browsing another type retained the old target");
        Choose("Tenant",law);
        Press("Classic");
        Press("Suggestion0");
        Field<Button>("Suggestion0").GrabFocus();
        await Capture("names");
        Choose("Location",2);
        Press("UseSite");
        Check(Session.CompanySite == _locations.Locations[1].Id && Session.LocationId == "tokyo" &&
            Session.CompanyName(lease!.CompanyId) == Session.OfficeCompany(id), "Region policy");
        Type(small.ToUpperInvariant().Replace(" ","-")+"!");
        Check(_companyNamesDialog!.GetOkButton().Disabled && Field<Label>("Feedback").Text.Length != 0,"Duplicate accepted");
        Type(new string('A',41));
        Check(_companyNamesDialog.GetOkButton().Disabled,"Length limit");
        const string custom = "Chen & Hayashi Legal Partners";
        Type("  Chen  & Hayashi Legal Partners ");
        Submit();
        await Layout();
        Check(_companyNamesDialog == null && Session.OfficeCompany(id) == custom && Session.OfficeCompany(other)==small &&
            Session.TenantFor(id)?.CompanyId == lease!.CompanyId && Session.TenantFor(id)?.AgreedRentMinor == lease.AgreedRentMinor &&
            _directoryReport.Rows.Any(r => r.RoomId==id && r.Name==custom), "Rename or isolation");
        ShowSidebarHome(false);
        SelectedId = id;
        Refresh();
        await Layout();
        Check(_propertyCompany.Visible && _propertyTenant.Text == custom,"Inspector");
        await Capture("inspector");
        ApplyInterfaceTextSize(20);
        SelectedId = other;
        Refresh();
        _propertyCompany.EmitSignal(BaseButton.SignalName.Pressed);
        await Layout();
        Check(Field<LineEdit>("NewName").Text == small,"Original compact office");
        Type("Étoile 京都 " + new string('W',30));
        Check(!_companyNamesDialog!.GetOkButton().Disabled,"Unicode name");
        Submit();
        await Layout();
        Check(_propertyTenant.Text == Session.OfficeCompany(other) && _propertyTenant.Text.StartsWith("Étoile 京都") &&
            _propertyTenant.Visible && _propertyTenant.AutowrapMode == TextServer.AutowrapMode.WordSmart &&
            _propertyTenant.GetLineCount() > 1 && _propertyTenant.Size.Y >= _propertyTenant.GetCombinedMinimumSize().Y, "Long name at large type");
        ApplyInterfaceTextSize(15);
        OpenCompanyNames(id);
        Type("Wrong tenant");
        Build(Session.EndTenancy(id));
        Submit();
        Check(_companyNamesDialog?.Visible == true && Session.CompanyName(lease!.CompanyId)==custom, "Stale edit");
        _companyNamesDialog!.Hide();
        GD.Print("COMPANY_SMOKE_PASS: empty tower, region policy, selection, shuffle, pause, original and expanded companies, Unicode, duplicate, stale changes and two text sizes.");
    }
}
