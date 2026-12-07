namespace BattleShip.Core;

public enum CellState { Unknown, Water, ShipSpotted, Hit, Miss, Sunk }

// Oyuncunun rakip tahtası hakkında bildikleri. Gemi bilgisi yok, sadece hücre durumları.
public class TargetGrid
{
    private readonly CellState[,] _cells = new CellState[Coordinate.BoardSize, Coordinate.BoardSize];

    public CellState this[Coordinate c] => _cells[c.Row, c.Col];

    // Atış yapılmış hücre: isabet, ıska ya da batmış gemi.
    private bool IsFiredAt(Coordinate c) =>
        this[c] is CellState.Hit or CellState.Miss or CellState.Sunk;

    // S5 + S6: atış yapılmamış her hücreye ateş edilebilir (radarın gösterdiği su ve gemi noktası dahil).
    public bool CanFireAt(Coordinate c) => c.IsInside && !IsFiredAt(c);

    public void ApplyShot(Coordinate target, ShotResult result)
    {
        switch (result.Outcome)
        {
            case ShotOutcome.Miss:
                _cells[target.Row, target.Col] = CellState.Miss;
                break;
            case ShotOutcome.Hit:
                _cells[target.Row, target.Col] = CellState.Hit;
                break;
            case ShotOutcome.Sunk:
                // R3: gemi batınca tüm hücreleri, yani şekli ortaya çıkar.
                foreach (var cell in result.SunkShipCells!)
                    _cells[cell.Row, cell.Col] = CellState.Sunk;
                break;
        }
    }

    // R2 + R8 + R9: radar sonucu işlenir. Daha önce atış yapılmış hücreler değişmez.
    public void ApplyScan(IEnumerable<Coordinate> area, IReadOnlyList<Coordinate> shipCells)
    {
        foreach (var cell in area)
        {
            if (IsFiredAt(cell))
                continue;

            _cells[cell.Row, cell.Col] = shipCells.Contains(cell) ? CellState.ShipSpotted : CellState.Water;
        }
    }
}