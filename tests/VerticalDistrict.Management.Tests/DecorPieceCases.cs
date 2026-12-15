using VerticalDistrict.Core;
using VerticalDistrict.Core.Persistence;
using VerticalDistrict.Core.Simulation;
using VerticalDistrict.Core.Transport;

public static partial class Program
{
    private static void RegisterDecorPieceCases(Action<string, Action> test)
    {
        test("Decor pieces: all 48 at minimum height, utility response and save replay", () =>
        {
            Check(DecorCatalog.Pieces.Count == 48 && DecorCatalog.Pieces.Sum(d => d.Seats) == 15
                && DecorCatalog.Pieces.Count(d => d.Powered) == 12 && DecorCatalog.Pieces.Count(d => d.Fps > 0) == 10,
                "Unexpected piece catalogue.");
            foreach (var group in DecorCatalog.Pieces.GroupBy(d => d.Height))
            {
                var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
                Succeed(game.BuildLobby(0, 0, 128, group.Key));
                long host = game.World.Rooms.Single().Id;
                long starting = game.World.CashMinor;
                int x = 4;
                foreach (var design in group)
                {
                    Succeed(game.BuildPiece(design.Id, x, 0));
                    x += design.Width;
                }
                Check(game.World.CashMinor == starting - group.Sum(d => d.CostMinor)
                    && game.PieceUpkeep(host) == group.Sum(d => d.UpkeepMinor), "Invalid piece pricing.");
                Succeed(game.SetOpen(host, false));
                Check(game.DecorPieces.All(p => game.PiecePowered(p) != DecorCatalog.Get(p.DefinitionId).Powered),
                    "A disconnected fixture was still lit.");
                Succeed(game.SetOpen(host, true));
                Check(game.DecorPieces.All(game.PiecePowered), "Fixtures did not relight.");
                Check(Restore(game).DecorPieces.SequenceEqual(game.DecorPieces), "Installed furniture was not preserved.");
            }
        });
        test("Decor pieces: layered clearances, fixture reservations, lift queues and ranks", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(game.BuildLobby(0, 0, 18, 1));
            Succeed(game.World.BuildFloor(1));
            Succeed(game.Transport.InstallBank(new BankDefinition(1, 10, 0, 1, [0, 1]), Rules.ElevatorCostMinor));
            Succeed(game.BuildPiece("lobby-runner", 4, 0));
            Succeed(game.BuildPiece("oak-bench", 4, 0));
            Succeed(game.BuildPiece("direction-arrow", 4, 0));
            var saved = game.Serialize();
            Check(!game.BuildPiece("mosaic-inlay", 5, 0).Success && !game.BuildPiece("bistro-table", 4, 0).Success
                && !game.BuildPiece("oak-bench", 9, 0).Success && !game.BuildPiece("reading-chair", 2, 0).Success
                && !game.BuildPiece("hotel-sign", 0, 0).Success && !game.BuildPiece("reading-nook", 17, 0).Success
                && !game.BuildPiece("atrium-palm", 12, 0).Success && !game.BuildPiece("floor-lamp", 20, 0).Success
                && !game.Transport.InstallBank(new BankDefinition(2, 4, 0, 1, [0, 1]), Rules.ElevatorCostMinor).Success
                && game.Serialize() == saved, "A placement crossed an opening, overlap, installation or support boundary.");

            var tall = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(tall.BuildLobby(0, 0, 18, 3));
            Succeed(tall.BuildPiece("atrium-palm", 5, 1));
            Check(!tall.BuildPiece("cascade-chandelier", 5, 2).Success, "Chandelier crossed a palm.");
            var chandelier = tall.BuildPiece("cascade-chandelier", 9, 0);
            Succeed(chandelier);
            Check(tall.PieceFor(chandelier.EntityId!.Value)?.Floor == 1, "Ceiling attachment did not snap to the top.");
            Succeed(tall.BuildPiece("reading-chair", 9, 2));
            var gated = NewGame();
            Succeed(gated.BuildLobby(0, 0, 18, 1));
            Check(!gated.BuildPiece("reading-nook", 5, 0).Success, "Rank gate bypass.");
        });
        test("Decor pieces: undo, move, daily bill and stable identity", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            var host = game.BuildLobby(0, 0, 16, 1).EntityId!.Value;
            var cash = game.World.CashMinor;
            long nook = game.BuildPiece("reading-nook", 5, 0).EntityId!.Value;
            Check(game.World.CashMinor == cash - 59_000 && game.PieceUpkeep(host) == 800, "Nook cost.");
            var failed = game.Serialize();
            Check(!game.MovePiece(nook, 15, 0).Success && game.Serialize() == failed, "A failed move changed state.");
            Succeed(game.MovePiece(nook, 6, 0));
            Succeed(game.UndoPiece());
            Check(game.PieceFor(nook)?.X == 5 && game.World.CashMinor == cash - 59_000, "Move undo.");
            Succeed(game.RemovePiece(nook));
            Check(game.World.CashMinor == cash - 29_500 && game.PieceUpkeep(host) == 0 &&
                !game.RemovePiece(nook).Success, "Duplicate salvage.");
            Succeed(game.UndoPiece());
            Check(game.PieceFor(nook)?.X == 5 && !game.CanUndoPiece && game.World.CashMinor == cash - 59_000,
                "Undo removal failed to reverse the refund.");
            Succeed(game.BuildPiece("lobby-runner", 6, 0));
            Succeed(game.UndoPiece());
            var copy = Restore(game);
            Check(copy.DecorPieces.Single().Id == nook && copy.World.CashMinor == cash - 59_000,
                "Replay did not preserve the nook.");
            Until(copy, () => copy.Day == 2, 86_400, "Midnight.");
            var upkeep = copy.World.Ledger.Single(e => e.Category == "Operations.FacilityUpkeep");
            Check(upkeep.EntityId == host && upkeep.AmountMinor == -Rules.For("lobby")!.UpkeepMinor - 800,
                "Decor upkeep was omitted or billed twice.");
            Check(Restore(copy).Serialize() == copy.Serialize(), "Recurring bill changed across restore.");
        });
        test("Decor pieces: signs, lobby extension, parent quote and stale consent", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            long host = game.BuildLobby(0, 8, 24, 1).EntityId!.Value;
            long office = Build(game, "office", 35, 0);
            long arrow = game.BuildPiece("direction-arrow", 15, 0).EntityId!.Value;
            Succeed(game.ConfigureSign(arrow, true, office));
            Succeed(game.BuildPiece("fern-stand", 9, 0));
            Check(!game.QuoteLobby(0, 7, 24, 1).Check.Success, "Reception would overwrite a piece.");
            var proposal = game.QuoteLobby(0, 4, 24, 1);
            Succeed(proposal.Check);
            Check(game.World.Rooms.Single(r => r.Id == host).X == 8, "Lobby preview changed the layout.");
            Succeed(game.BuildLobby(0, 4, 24, 1));
            game = Restore(game);
            Check(game.PieceFor(arrow) is { X: 15, Left: true } sign && sign.HostId == host &&
                sign.TargetId == office, "Sign changed on extension.");
            Succeed(game.DemolishRoom(office, game.QuoteDemolition(office)));
            Check(Restore(game).PieceFor(arrow) is { TargetId: null, Left: true }, "Dead sign still linked.");
            var stale = game.QuoteDemolition(host);
            Succeed(game.MovePiece(arrow, 16, 0));
            Check(!game.DemolishRoom(host, stale).Success, "Changed attachments bypassed confirmation.");
            var quote = game.QuoteDemolition(host);
            long before = game.World.CashMinor;
            Check(quote.NeedsConfirmation && quote.SalvageMinor == game.World.RoomConstructionCost(game.World.Rooms.Single()) / 2
                + game.DecorPieces.Sum(game.PieceRefund), "Incorrect demolition quote.");
            Succeed(game.DemolishRoom(host, quote));
            Check(game.World.CashMinor == before + quote.SalvageMinor && Restore(game).DecorPieces.Count == 0
                && !game.UndoPiece().Success, "Attachment salvage failed.");
        });
        test("Decor pieces: utility allocation switches a powered fixture without advancing time", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            Succeed(game.BuildLobby(0, 0, 7, 1));
            Succeed(game.World.BuildFloor(1));
            for (int i = 0; i < 15; i++) Build(game, "office", 10 + 5 * i, 0);
            long host = Build(game, "atrium", 100, 0);
            long plant = Build(game, "utility-room", 110, 0);
            Succeed(game.SetStaff(plant, 1));
            Succeed(game.BuildPiece("wall-sconce", 103, 1));
            var fixture = game.DecorPieces.Single();
            Check(game.PiecePowered(fixture), "Connected lamp stayed dark.");
            Succeed(game.SetOpen(plant, false));
            Check(!game.HasUtilities(host) && !game.PiecePowered(fixture) && game.Tick == 0,
                "Lamp ignored the outage.");
            Succeed(game.SetOpen(plant, true));
            Check(game.PiecePowered(fixture) && game.Tick == 0, "Lamp failed to recover.");
        });
        test("Decor pieces: undo recovers attendance without reclaiming departing visitors", () =>
        {
            var game = new GameSession(Catalog, Rules, Locations, sandbox: true);
            var host = game.BuildLobby(0, 0, 12, 1).EntityId!.Value;
            Build(game, "office", 13, 0);
            Build(game, "office", 18, 0);
            long bench = game.BuildPiece("oak-bench", 6, 0).EntityId!.Value;
            Until(game, () => game.DecorUseFor(host, bench).Occupied == 2, 1800, "Empty bench.");
            var attendance = game.DecorUseFor(host, bench).Visits;
            Succeed(game.RemovePiece(bench));
            Succeed(game.UndoPiece());
            var usage = Restore(game).DecorUseFor(host, bench);
            Check(usage.Visits == attendance && usage is { Occupied: 0, Reserved: 0, AvailableSeats: 2 },
                "Undo teleported a visitor or erased attendance.");
        });
        test("Decor pieces: malformed history rejected", () =>
        {
            var game = NewGame();
            Succeed(game.BuildLobby(0, 0, 10, 1));
            Succeed(game.BuildPiece("oak-bench", 4, 0));
            var root = System.Text.Json.Nodes.JsonNode.Parse(game.Serialize())!;
            var edit = root["world"]!["ledger"]!.AsArray().Last()!;
            edit["decor"]!["x"] = 0;
            try { GameSession.Deserialize(Catalog, Rules, Locations, root.ToJsonString()); }
            catch (SaveValidationException) { return; }
            throw new InvalidOperationException("Placed a bench in the doorway during load.");
        });
    }
}
