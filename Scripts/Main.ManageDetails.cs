using Godot;
using VerticalDistrict.Core;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private string _roomDetailTab = "Overview";
    private long? _roomDetailSelection;

    private void RenderManageDetails(VBoxContainer body, DirectoryRow row)
    {
        long id = row.RoomId;
        var room = World.Rooms.FirstOrDefault(r => r.Id == id);
        if (room == null || Session.OperationFor(id) is not { } op || Session.Rules.For(room.DefinitionId) is not { } rule)
        {
            body.AddChild(Wrap("This room is no longer available. Select another room.", 15, Muted));
            return;
        }
        var tenant = Session.TenantFor(id);
        var tasks = Session.OpenServiceTasksFor(id).ToArray();
        var service = ServiceCatalog.Find(room.DefinitionId);
        string context = HotelCatalog.Find(room.DefinitionId)?.IsService == true ? "Hotel" : service != null ? service.IsOperations ? "Crew" : "Visits" : rule.Model switch
        {
            "Office" when OfficeCatalog.IsRoom(room.DefinitionId) => "Lease",
            "Office" or "Home" => tenant == null ? "Terms" : "Lease",
            "Condo" => "Owners", "Hotel" => "Booking", "Food" or "Shop" => "Orders",
            "Service" => "Crew", "Leisure" => "Tickets", "Utility" when UtilityCatalog.IsRoom(room.DefinitionId) => "Network", _ => "Activity"
        };
        string[] tabs = ["Overview", context, "Money", "Service"];
        if (_roomDetailSelection != id || !tabs.Contains(_roomDetailTab))
        {
            _roomDetailSelection = id;
            _roomDetailTab = "Overview";
        }
        RoomDetailIdentity(body, row, tenant);
        RoomDetailIssues(body, row, tasks);

        var navigation = Row(3);
        foreach (var tab in tabs)
        {
            var button = ManageButton("detail-tab-" + tab, tab == "Money" ? "Finances" : tab, () =>
            {
                _roomDetailTab = tab;
                RefreshManage();
                _manageDetailScroll.ScrollVertical = 0;
            }, selected: _roomDetailTab == tab);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            button.CustomMinimumSize = new(0, ScaledTextSize(34));
            navigation.AddChild(button);
        }
        body.AddChild(navigation);
        if (_roomDetailTab is "Overview" or "Network" && UtilityCatalog.Find(room.DefinitionId) is { } utility)
        {
            UtilityControls(body, room, utility, op, _roomDetailTab == "Network");
            return;
        }
        if (_roomDetailTab == "Overview" && _managePage == "Health")
            UtilityConsumerCard(body, id);
        if (_roomDetailTab is "Overview" or "Lease" && OfficeCatalog.Find(room.DefinitionId) is { } office &&
            Session.OfficeFor(id) is { } report)
        {
            if (_roomDetailTab == "Lease")
            {
                OfficeLease(body,room,office,report,tenant);
                FormerEmployers(body, id);
            }
            else OfficeOverview(body,room,office,report,tenant,op);
            return;
        }
        switch (_roomDetailTab)
        {
            case "Overview": RoomOverview(body, row, room, rule, op, tenant); break;
            case "Lease": case "Terms":
                RoomAgreement(body, room, op, tenant);
                if (rule.Model == "Office") FormerEmployers(body, id);
                break;
            case "Owners": RoomDeed(body, id, op); break;
            case "Hotel": ManageHotelService(body,room,op); break;
            case "Booking": RoomBooking(body, id, op); break;
            case "Orders": RoomOrders(body, room, rule, op); break;
            case "Visits": case "Crew" when service != null: ServiceControls(body, room, op); break;
            case "Crew": RoomCrew(body, id); break;
            case "Tickets": LeisureTickets(body, room, rule, op); break;
            case "Activity": RoomOperations(body, room, rule, op); break;
            case "Money": RoomPayments(body, id, rule, op); break;
            case "Service": RoomService(body, row, op, tasks); break;
        }
    }

    private void FormerEmployers(VBoxContainer body, long roomId)
    {
        bool first = true;
        foreach (var lease in Session.PreviousEmployers(roomId, 4))
        {
            if (first) body.AddChild(Heading("Previous employers", 22));
            first = false;
            body.AddChild(Wrap(Session.CompanyName(lease.CompanyId), 16, Ink));
            RoomNote(body, $"Company #{lease.CompanyId}  ·  Lease #{lease.Id}  ·  Left {DetailClock(lease.EndedAtTick)}");
        }
    }

    private void RoomDetailIdentity(VBoxContainer body, DirectoryRow row, TenantContract? tenant)
    {
        var id = row.RoomId;
        string icon = row.Model switch
        {
            "Office" => "office", "Home" or "Condo" => "home", "Food" => "cup",
            "Shop" => "storefront", "Utility" => "bolt", "Terminal" or "Parking" => "bus",
            "Leisure" => "film", "Service" or "Security" => "wrench", "Public" => "district", _ => "service"
        };
        var view = Session.PresentationFor(id);
        string status = row.Model switch
        {
            "Home" when tenant == null => view.State == RoomVisualState.Vacant ? "For rent" : "Unavailable",
            "Home" or "Office" => tenant?.Status switch
            {
                TenancyStatus.Active => "Leased", TenancyStatus.Notice => "On notice",
                TenancyStatus.Departing => "Leaving", _ => "Vacant"
            },
            "Condo" => Session.CondoStateFor(id) switch
            {
                CondoAvailability.Available => "For sale", CondoAvailability.PendingSale => "Offer held",
                CondoAvailability.Owned => "Owned", CondoAvailability.Evacuating => "Leaving", _ => "Unavailable"
            },
            "Hotel" => Session.HotelBookingFor(id)?.Status switch
            {
                HotelBookingStatus.Reserved => "Reserved", HotelBookingStatus.CheckedIn => "Occupied",
                _ => Session.HotelStateFor(id).ToString()
            },
            _ => view.ClosureReason switch
            {
                "" => "Open", "Outside opening hours" => "Off hours",
                "Closed by manager" => "Closed", _ => "Blocked"
            }
        };
        var identity = Row(10);
        var definition = Catalog.Get(view.Room.DefinitionId);
        if (definition.Utility != null && Session.UtilityInfo(id) is { } meter) status = meter.State;
        var profile = definition.Shop;
        var operation = Session.ServiceFor(id);
        var office = definition.Office == null ? null : Session.OfficeFor(id);
        if (office != null && tenant == null) status = office.Status;
        if (operation != null) status = operation.State switch
        {
            "construction" => "Building", "closed" => "Closed", _ when operation.Paused => "Paused", _ => "Open"
        };
        string markTint = "87daff";
        if (definition.Id == "subway") (icon, markTint) = ("subway", SubwayColor);
        if (definition.Service is { } service) (icon, markTint) = ServiceMark(service);
        if (definition.Leisure is { } venue) (icon, markTint) = LeisureMark(venue);
        var symbol = profile != null ? ShopMark(profile.Icon, ScaledTextSize(39)) : PropertyIcon(icon, ScaledTextSize(39), markTint);
        var emblem = PropertyFrame(symbol, "133759", "386f98", 2, 9, 8);
        emblem.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        identity.AddChild(emblem);
        var text = Column(1);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var title = Heading(tenant?.Kind == "Office" ? Session.CompanyName(tenant.CompanyId) : row.Name, 28);
        title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.AddChild(title);
        var subtitle = definition.Office is { } suite ? $"{suite.Group}  ·  {suite.Hours}" :
            tenant?.Kind == "Office" ? OfficeTenantIdentity(tenant).Industry : row.Facility;
        text.AddChild(Wrap(definition.Id == "subway" ? SubwayLine : definition.Service?.Group ?? definition.Leisure?.Group ?? definition.Dining?.Group ?? profile?.Group ?? (subtitle == row.Name ? row.Category : subtitle), 15, Muted));
        identity.AddChild(text);
        var badge = Row(6);
        string tint = status is "Owned" or "Open" or "Leased" or "Occupied" ? Green :
            status is "On notice" or "Leaving" or "Dirty" or "Blocked" or "Paused" or "Closed" ? Gold : Blue;
        badge.AddChild(Glyph("status", 14, tint));
        badge.AddChild(Text(status, 14, new Color(tint)));
        var state = PropertyFrame(badge, "112b3f", "36546e", 2, 8, 4);
        state.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        identity.AddChild(state);
        body.AddChild(identity);

        var address = Row(7);
        address.AddChild(PropertyFrame(Text(row.Address, 14, Accent), "15334c", "315878", 2, 6, 3));
        string activity = operation == null ? RoomNow(view) :
            $"{operation.Staff} on duty  ·  {view.StaffInside} visiting crew  ·  {operation.Completed} completed today";
        var information = Wrap(office == null ? $"{row.Facility} #{id}  ·  Floor {FloorName(row.Floor)}\n" + activity :
            $"{row.Facility} #{id}  ·  {OfficeSpan(row.Floor, office.Levels.Length)}\n{office.Status}  ·  {office.AttendanceNote}", 14, Ink);
        information.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        information.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        address.AddChild(information);
        body.AddChild(address);
        var links = Row(5);
        void Link(string key, string symbol, string label, Action action, string hint)
        {
            var button = ManageButton("detail-" + key, label, action, hint);
            button.Icon = HudIcon(symbol, ScaledTextSize(16), Blue);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            links.AddChild(button);
        }
        Link("locate", "search", "Locate", () => LocateManagedRoom(id), "Focus this room in the cutaway");
        Link("inspect", "cube", "Inspect", () => ShowManageInspector(id), "Open the room inspector");
        if (office != null) Link("reports", "chart", "Office report", OpenOfficesReport, "Compare occupancy, arrivals and returns");
        else Link("reports", "chart", "View reports", () => ShowRoomReport(id), "Review this location in Analytics");
        body.AddChild(links);
    }

    private void RoomDetailIssues(VBoxContainer body, DirectoryRow row, ServiceTask[] tasks)
    {
        if (row.Severity == 0 && tasks.Length == 0) return;
        var content = Column(5);
        if (row.Severity != 0)
        {
            var issue = Row(7);
            var reason = Wrap((row.Severity == 2 ? "Urgent · " : "Attention · ") + row.Issue, 15, IssueColor(row.Severity));
            reason.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            issue.AddChild(reason);
            issue.AddChild(ManageButton("detail-issues", "Inspect issue", () => ManageIssues(row.RoomId)));
            content.AddChild(issue);
        }
        foreach (var task in tasks)
        {
            var job = Row(7);
            string assignee = task.WorkerPersonId is long person ? $"Worker #{person}" : "Awaiting assignment";
            var title = Wrap($"{GameSession.DirectoryWork(task.Kind)} #{task.Id}  ·  {assignee}", 15, Accent);
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            job.AddChild(title);
            string key = task == tasks[0] ? "detail-task" : $"detail-task-{task.Id}";
            job.AddChild(ManageButton(key, "View task", () => ManageTask(task.Id)));
            content.AddChild(job);
        }
        body.AddChild(PropertyFrame(content, row.Severity == 0 ? "0d263b" : "29252c",
            row.Severity == 0 ? "315878" : "755247", 2, 9, 6));
    }

    private static void RoomFact(VBoxContainer group, string label, string value, string icon = "", int? score = null)
    {
        var line = Row(8);
        line.CustomMinimumSize = new(0, 27);
        if (icon.Length != 0) line.AddChild(Glyph(icon, 19, "aed2fa"));
        var name = Wrap(label, 15, Muted);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(name);
        if (score.HasValue)
        {
            var bar = new ProgressBar
            {
                Value = score.Value, ShowPercentage = false, CustomMinimumSize = new(74, 6),
                SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore
            };
            bar.AddThemeStyleboxOverride("background", SidebarStyle("28405a", "28405a"));
            var color = icon == "smile" ? Green : Blue;
            bar.AddThemeStyleboxOverride("fill", SidebarStyle(color, color));
            line.AddChild(bar);
        }
        var result = Text(value, 15, Ink);
        result.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(result);
        group.AddChild(line);
    }

    private static string RoomHours(BusinessRule rule) =>
        rule.OpenHour == 0 && rule.CloseHour == 24 ? "All day" : $"{rule.OpenHour:00}:00–{rule.CloseHour:00}:00";

    private void RoomOverview(VBoxContainer body, DirectoryRow row, RoomInstance room, BusinessRule rule,
        RoomOperation op, TenantContract? tenant)
    {
        var id = room.Id;
        var view = Session.PresentationFor(id);
        int present = view.VisitorsInside, capacity = view.Capacity;
        if (room.DefinitionId is "shop" or "electronics") present += view.OutsideQueue;
        var metrics = Column(4);
        void Fact(string caption, string value, string icon) => RoomFact(metrics, caption, value, icon);
        if (ServiceCatalog.Find(room.DefinitionId) is { } service && Session.ServiceFor(id) is { } current)
        {
            ServiceFacts(metrics, service, current, op);
            Fact("Daily hours", ServiceHours(current.OpenHour, current.CloseHour), "sun");
        }
        else switch (rule.Model)
        {
            case "Office": case "Home":
                Fact(rule.Model == "Office" ? "Assigned workers" : "Assigned residents",
                    $"{WithCapacity(tenant?.MemberIds.Length ?? 0, capacity)} places", "people");
                Fact(rule.Model == "Office" ? "Workers here" : "Residents here", present.ToString("N0"), "home");
                Fact(tenant == null ? "Daily asking rent" : "Daily agreed rent",
                    FinanceMoney(tenant?.AgreedRentMinor ?? op.PriceMinor), "dollar");
                if (tenant is { Status: TenancyStatus.Active or TenancyStatus.Notice })
                {
                    Fact("Daily renewal offer", FinanceMoney(op.PriceMinor), "dollar");
                    Fact("Renewal review", DistrictDate(tenant.RenewalDay), "status");
                }
                break;
            case "Condo":
                var owner = Session.OwnershipFor(id);
                Fact("Assigned residents", $"{WithCapacity(owner?.ResidentIds.Length ?? 0, capacity)} places", "people");
                Fact("Residents at home", present.ToString("N0"), "home");
                Fact(owner == null ? "Asking price" : "Agreed sale price", FinanceMoney(owner?.AgreedPriceMinor ?? op.PriceMinor), "dollar");
                if (owner?.Status == CondoOwnershipStatus.PendingSale && Session.RoomEdits(id).Contains(RoomEdit.Price))
                    Fact("Next listing", FinanceMoney(op.PriceMinor), "dollar");
                break;
            case "Hotel":
                Fact("Guest in room", WithCapacity(present, capacity), "people");
                Fact("Nightly asking rate", FinanceMoney(op.PriceMinor), "dollar");
                if (Session.HotelBookingFor(id) is { } booking)
                    Fact("Agreed nightly rate", FinanceMoney(booking.AgreedNightlyPriceMinor), "status");
                Fact("Housekeeping", op.Dirty ? "Due" : $"{op.Cleanliness}% clean", "wrench");
                break;
            case "Leisure" when Session.LeisureFor(id) is { } report:
                Fact("Admitted guests", WithCapacity(report.Occupied, report.Capacity), "people");
                Fact("Ticket price", FinanceMoney(op.PriceMinor), "dollar");
                Fact("Session staff", WithCapacity(report.Staff, rule.Staff), "service");
                Fact("Availability", $"{report.Available} bookable  ·  {report.Cleaning} cleaning", "wrench");
                Fact("Reservations", $"{report.Reserved}  ·  {report.Waiting} at door", "status");
                if (report.NextStartTick is long tick) Fact("Next start", LeisureTime(tick), "film");
                metrics.AddChild(Wrap(report.Status == report.Reason ? report.Status : $"{report.Status}  ·  {report.Reason}",
                    15, new Color(report.State == "closed" ? Gold : Green)));
                break;
            case "Food" when Catalog.Get(room.DefinitionId).Dining is { } venue:
                var kitchen = Session.DiningFor(id);
                metrics.AddChild(Wrap(Session.ProductForRoom(id)!.Name, 17, Accent));
                Fact("New order price", FinanceMoney(op.PriceMinor), "dollar");
                Fact("Staff assigned", WithCapacity(op.Staff, rule.Staff), "service");
                Fact("Service", venue.Seats == 0 ? "Takeaway only" : WithCapacity(kitchen.Seated, venue.Seats) + " seated", "people");
                Fact("Waiting / preparing / ready", $"{kitchen.Waiting} / {kitchen.Preparing} / {kitchen.Ready}", "cup");
                if (!string.IsNullOrEmpty(kitchen.Constraint))
                    metrics.AddChild(Wrap(kitchen.Constraint, 15, new Color(kitchen.Constraint == "Operating" ? Green : Gold)));
                break;
            case "Food": case "Shop":
                Fact("Customers here", WithCapacity(present, capacity), "people");
                Fact("New order price", FinanceMoney(op.PriceMinor), "dollar");
                Fact("Staff assigned", $"{op.Staff}  ·  {rule.Staff} required", "service");
                break;
            case "Service":
                if (Session.StaffSummaries.FirstOrDefault(s => s.DepotRoomId == id) is { } crew)
                {
                    Fact("Crew available", WithCapacity(crew.Available, crew.Hired), "people");
                    Fact("Workers dispatched", crew.Dispatched.ToString("N0"), "service");
                    Fact("Daily wages", FinanceMoney(crew.DailyWagesMinor), "dollar");
                }
                break;
            case "Terminal" when room.DefinitionId == "subway":
                Fact("Station levels", SubwaySize(room), "layers");
                Fact("Station capacity", SubwayCapacity(rule), "people");
                Fact("Staff assigned", WithCapacity(op.Staff, rule.Staff), "people");
                Fact("At station", SubwayLoad(id), "people");
                Fact("Train service", Session.OperatingWarning(id) == "Operating" ? SubwayFlow(rule) : "Closed", "subway");
                if (op.LastSubwayArrivals is int visitors)
                    Fact("Last train", FormattableString.Invariant($"{visitors:N0} visitors"), "people");
                RoomNote(metrics, SubwayEntrance(room));
                break;
            case "Parking":
                Fact("Vehicles parked", $"{WithCapacity(view.Workload, view.WorkCapacity)} spaces", "bus");
                Fact("Fee for new visits", FinanceMoney(op.PriceMinor), "dollar");
                Fact("Staff assigned", $"{op.Staff}  ·  {rule.Staff} required", "people");
                break;
            default:
                if (rule.Model == "Utility")
                    Fact("Tower utility demand", $"{World.Rooms.Count} / {Session.UtilityCapacity} slots", "bolt");
                if (rule.Model is "Security" or "Utility")
                    Fact("Installed capacity", $"{rule.Capacity} " + (rule.Model == "Utility" ? "slots" : "people"), "service");
                if (rule.Model is "Cinema" or "Event" || room.DefinitionId == "public-restroom")
                    Fact("Visitors here", $"{WithCapacity(present, capacity)} places", "people");
                if (rule.Staff > 0) Fact("Staff assigned", $"{op.Staff}  ·  {rule.Staff} required", "people");
                if (rule.Model is "Cinema" or "Event") Fact("Admission", FinanceMoney(op.PriceMinor), "dollar");
                if (rule.Model == "Advertising") Fact("Daily contract rate", FinanceMoney(op.PriceMinor), "dollar");
                Fact("Access from lobby", Session.IsAccessible(id) ? "Connected" : "No route", "layers");
                break;
        }
        if (rule.Model is "Home" or "Condo" && Session.RoomEdits(id).Contains(RoomEdit.Price))
        {
            Fact("Applicant budget limit", HomeBudget(rule.Model), "dollar");
            if (op.PriceMinor > Session.HousingBudgetLimit(rule.Model))
                metrics.AddChild(Wrap("Lower the asking price to attract a household.", 15, new Color(Gold)));
        }
        if (rule.Model == "Shop")
            Fact("Trading hours today", $"{rule.OpenHour:00}:00–{Session.ShopCloseHour(id):00}:00", "sun");
        else if (rule.Model is "Food" or "Parking" or "Hotel" or "Cinema" or "Event" or "Leisure" or "Terminal")
            Fact(rule.Model == "Hotel" ? "Booking hours" : "Opening hours", RoomHours(rule), "sun");
        PropertyLine(metrics);
        RoomFact(metrics, "Room satisfaction", $"{row.Satisfaction} / 100", "smile", row.Satisfaction);
        RoomFact(metrics, "Condition", $"{op.Condition}%", "wrench", op.Condition);
        body.AddChild(Surface(metrics, "0e2238", 11, 8));

        body.AddChild(Heading("Quick actions", 22));
        if (ServiceCatalog.Find(room.DefinitionId) is { } svc)
            body.AddChild(ManageButton("service-controls", svc.IsOperations ? "Dispatch and hours" : "Visits and hours",
                () => OpenServiceControls(id)));
        AddManageActions(body, id);
        var secondary = Row(10);
        var preview = new TextureRect
        {
            Texture = room.LegacyCinema ? Canvas.RoomArtwork(view) :
                room.LegacySubway ? SubwayArt.Compact(Session.LocationId) :
                room.DefinitionId == "subway" || rule.Model == "Leisure" || ServiceCatalog.IsRoom(room.DefinitionId)
                    ? PropertyPhoto(room.DefinitionId) : Canvas.RoomArtwork(view),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = rule.Model is "Home" or "Condo" or "Leisure" || ServiceCatalog.IsRoom(room.DefinitionId) || room.DefinitionId is "subway" or "shop" or "electronics"
                ? TextureRect.StretchModeEnum.KeepAspectCentered : TextureRect.StretchModeEnum.KeepAspectCovered,
            CustomMinimumSize = new(116, 64), ClipContents = true, TextureFilter = TextureFilterEnum.Nearest,
            SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore
        };
        secondary.AddChild(preview);
        var info = Column(1);
        info.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        info.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        info.AddChild(Text("Room footprint", 15, Accent));
        int width = World.RoomWidth(room), height = World.RoomHeight(room);
        info.AddChild(Wrap($"Bay {room.X + 1}  ·  {width} {(width == 1 ? "bay" : "bays")} wide  ·  {height}F high", 14, Muted));
        if (room.DefinitionId == "subway")
            info.AddChild(Wrap($"Entrance {FloorName(room.Floor)}  ·  Demolish as one station", 14, Muted));
        if (height == 2 && rule.Model is "Home" or "Condo")
            info.AddChild(Wrap($"Entrance on {FloorName(room.Floor)} · Private stair to {FloorName(room.Floor + 1)}", 14, Muted));
        secondary.AddChild(info);
        body.AddChild(Surface(secondary, "10243a", 9, 6));
    }
}
