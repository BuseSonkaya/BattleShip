namespace BattleShip.Core;

public class ComputerController : IPlayerController
{
    private readonly Random _random;

    public ComputerController(Random random) { _random = random; }

    public Task<Move> GetNextMoveAsync(Game game, Player self) =>
        Task.FromResult(ChooseMove(game, self));

    // Sadece kendi TargetGrid'ine bakar: rakibin tahtasını görmez (hile yok).
    public Move ChooseMove(Game game, Player self)
    {
        var grid = self.Target;
        var all = AllCells();

        // 1. Hedef modu: batmamış isabetlerin komşularına ateş et.
        var hits = all.Where(c => grid[c] == CellState.Hit).ToList();
        if (hits.Count > 0)
        {
            var candidates = hits.SelectMany(Neighbors)
                                 .Where(grid.CanFireAt)
                                 .Where(c => grid[c] != CellState.Water)
                                 .Distinct().ToList();
            var spottedNearHit = candidates.Where(c => grid[c] == CellState.ShipSpotted).ToList();
            if (spottedNearHit.Count > 0) return Fire(Pick(spottedNearHit));
            if (candidates.Count > 0) return Fire(Pick(candidates));
        }

        // 2. Radar bilgisi: gemi noktalarına ateş et, kümelenmişse torpido kullan.
        var spotted = all.Where(c => grid[c] == CellState.ShipSpotted).ToList();
        if (spotted.Count > 0)
        {
            if (self.TorpedoesLeft > 0 && !game.TorpedoUsedThisTurn)
            {
                var best = spotted.OrderByDescending(c => SpottedAround(grid, c)).First();
                if (SpottedAround(grid, best) >= 2)
                    return new Move(MoveType.Torpedo, best);
            }
            return Fire(Pick(spotted));
        }

        // 3. Av modu: önce radar, sonra satranç deseninde rastgele atış.
        if (self.RadarsLeft > 0 && !game.RadarUsedThisTurn)
        {
            var corners = all.Where(c => AreaRules.RadarArea(c) != null).ToList();
            var bestCorner = corners.OrderByDescending(c => UnknownCount(grid, AreaRules.RadarArea(c)!)).First();
            if (UnknownCount(grid, AreaRules.RadarArea(bestCorner)!) >= 8)
                return new Move(MoveType.Radar, bestCorner);
        }

        var unknown = all.Where(c => grid[c] == CellState.Unknown).ToList();
        var pool = unknown.Where(c => (c.Row + c.Col) % 2 == 0).ToList();
        if (pool.Count == 0) pool = unknown;
        if (pool.Count == 0) pool = all.Where(grid.CanFireAt).ToList();   // geriye sadece su kaldıysa
        return Fire(Pick(pool));
    }

    // ---------- Yardımcılar ----------
    private static Move Fire(Coordinate c) => new(MoveType.Fire, c);

    private Coordinate Pick(List<Coordinate> cells) => cells[_random.Next(cells.Count)];

    private static List<Coordinate> AllCells()
    {
        var cells = new List<Coordinate>();
        for (int r = 0; r < Coordinate.BoardSize; r++)
            for (int c = 0; c < Coordinate.BoardSize; c++)
                cells.Add(new Coordinate(r, c));
        return cells;
    }

    private static IEnumerable<Coordinate> Neighbors(Coordinate c) =>
        new[] { new Coordinate(c.Row - 1, c.Col), new Coordinate(c.Row + 1, c.Col),
                new Coordinate(c.Row, c.Col - 1), new Coordinate(c.Row, c.Col + 1) }
        .Where(n => n.IsInside);

    private static int SpottedAround(TargetGrid grid, Coordinate center) =>
        AreaRules.TorpedoArea(center).Count(c => grid[c] == CellState.ShipSpotted);

    private static int UnknownCount(TargetGrid grid, IEnumerable<Coordinate> area) =>
        area.Count(c => grid[c] == CellState.Unknown);
}