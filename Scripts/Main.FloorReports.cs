using Godot;
using VerticalDistrict.Core.Simulation;

namespace VerticalDistrict.Game;

public partial class Main
{
    private readonly FloorReports _floorJobs = new();
    private FloorReport? _floorReport;
    private AnalyticsScope? _floorScope;
    private long? _floorGeneration;
    private int _floorWorkers;
    private int _floorStamp;
    private bool _floorFinanceAvailable, _pendingFinanceAvailable;
    private string? _floorError;

    private void ResetFloorReports()
    {
        // A running job holds only detached counters. Take will discard its old generation.
        _floorGeneration = null;
        _floorScope = null;
        _floorReport = null;
        _floorError = null;
    }

    private void ShutdownFloorReports()
    {
        try { _floorJobs.Dispose(); }
        catch (Exception ex) { GD.PushError(ex.GetBaseException().Message); }
    }

    private void UpdateFloorReports(long generation, int workers)
    {
        if (_floorGeneration != generation)
        {
            ResetFloorReports();
            _floorGeneration = generation;
        }
        _floorWorkers = Math.Clamp(workers, 0, 4);
        bool visible = AnalyticsOpen && _analyticsTab == "Overview";
        if (_floorJobs.Pending)
        {
            try
            {
                if (_floorJobs.Take(generation) is { } result)
                {
                    _floorReport = result;
                    _floorFinanceAvailable = _pendingFinanceAvailable;
                    _floorError = null;
                }
            }
            catch (Exception ex) { _floorError = ex.GetBaseException().Message; }
            if (visible && !_floorJobs.Pending) RefreshFloorLabels();
        }
        if (visible && !_floorJobs.Pending && _report.Tick == Session.Tick)
            RequestFloorReport();
    }

    // The existing Analytics refresh interval determines the sample boundary, including paused edits.
    private void RequestFloorReport()
    {
        if (_floorGeneration is not long generation || _floorJobs.Pending ||
            (_floorStamp == _analyticsStamp && _floorScope == _scope)) return;
        if (_floorScope != _scope)
        {
            _floorReport = null;
            _floorError = null;
        }
        _floorScope = _scope;
        _floorStamp = _analyticsStamp;
        try
        {
            var samples = Session.CaptureFloorSamples(_report);
            _pendingFinanceAvailable = _report.Finance.Available;
            // Below this size the measured dispatch cost exceeds the reduction savings.
            int workers = _report.Conditions.Rooms.Length < FloorReports.ParallelThreshold ? 0 : _floorWorkers;
            _floorJobs.Submit(samples, _report.Tick, generation, workers);
        }
        catch (Exception ex)
        {
            _floorError = ex.GetBaseException().Message;
            RefreshFloorLabels();
        }
    }

    private void AddFloorSummary(VBoxContainer parent, string key)
    {
        var label = Wrap("", 14, Accent);
        _analyticsControls[key] = label;
        parent.AddChild(label);
    }

    private void RefreshFloorLabels()
    {
        if (!_analyticsControls.TryGetValue("floor-totals", out var total)) return;
        string Summary(RoomCounters counters)
        {
            string gross = _floorFinanceAvailable ? FinanceMoney(counters.RevenueCents) : "—";
            string places = counters.Capacity == 0 ? "—" :
                $"{counters.Present:N0}/{counters.Capacity:N0} ({Score(counters.OccupancyPercent, "%")})";
            return $"Places {places}" +
                $"  ·  Room queues {counters.Waiting:N0}  ·  Demand {counters.Watts / 1000m:N2} kW\n" +
                $"Room score {Score(counters.SatisfactionPercent, "%")}  ·  Gross {gross}  ·  {PeriodLabel}";
        }

        string message = _floorScope == _scope && _floorError != null
            ? "Floor report unavailable. " + _floorError : "Updating floor report…";
        string all = message, detail = message;
        if (_floorScope == _scope && _floorReport is { } report && _floorError == null)
        {
            all = $"{ScopeName}  ·  {ClockAt(report.Tick)}\n" + Summary(report.Totals);
            foreach (var floor in report.Floors)
                if (floor.Level == _expandedFloor) detail = Summary(floor.Totals);
        }
        ((Label)total).Text = all;
        if (_analyticsControls.TryGetValue("floor-summary", out var expanded))
            ((Label)expanded).Text = detail;
    }
}
