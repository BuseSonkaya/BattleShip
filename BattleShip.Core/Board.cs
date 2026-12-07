namespace BattleShip.Core;

public class Board : IBoardTarget
{
    private readonly List<Ship> _ships = new();

    public IReadOnlyList<Ship> Ships => _ships;

    // Ortak kontrol: candidate gemi tahtaya konabilir mi?
    // ignore == kontrol sırasında göz ardı edilecek gemi.
    private bool CanPlace(Ship candidate, Ship? ignore)
    {
        foreach (var cell in candidate.Cells)
        {
            // Hücre tahtanın içinde mi?
            if (!cell.IsInside)
                return false;

            foreach (var existingShip in _ships)
            {
                // Taşınan geminin kendisini kontrol etme.
                if (existingShip == ignore)
                    continue;

                // Başka bir gemiyle çakışıyor mu?
                if (existingShip.Cells.Contains(cell))
                    return false;
            }
        }

        return true;
    }

    // Yeni gemi yerleştirme
    public bool TryPlace(Ship ship)
    {
        if (!CanPlace(ship, null))
            return false;

        _ships.Add(ship);
        return true;
    }

    // Tahtadan taşan gemiyi, taşmayacak şekilde tahtanın içine kaydırır.
    private static Ship ShiftInside(Ship ship)
    {
        int height = ship.Orientation == Orientation.Vertical ? ship.Size : 1;
        int width = ship.Orientation == Orientation.Horizontal ? ship.Size : 1;

        int row = Math.Clamp(ship.Origin.Row, 0, Coordinate.BoardSize - height);
        int col = Math.Clamp(ship.Origin.Col, 0, Coordinate.BoardSize - width);

        return new Ship(ship.Size, new Coordinate(row, col), ship.Orientation);
    }

    // Gemiyi taşıma (T6)
    public bool TryMove(Ship ship, Coordinate newOrigin)
    {
        var moved = new Ship(ship.Size, newOrigin, ship.Orientation);
        return TryReplace(ship, moved);
    }

    // Gemiyi döndürme (T8–T10)
    public bool TryRotate(Ship ship)
    {
        var rotated = ShiftInside(ship.Rotated());
        return TryReplace(ship, rotated);
    }

    // Tahtadaki oldShip'i candidate ile değiştirmeyi dener.
    // Taşıma ve döndürmenin ortak kısmı.
    private bool TryReplace(Ship oldShip, Ship candidate)
    {
        int index = _ships.IndexOf(oldShip);
        if (index == -1)
            return false;                       // gemi tahtada değil

        if (!CanPlace(candidate, oldShip))
            return false;                       // taşma ya da başka gemiyle çakışma

        _ships[index] = candidate;
        return true;
    }

    private readonly HashSet<Coordinate> _shotsReceived = new();

    public IReadOnlyCollection<Coordinate> ShotsReceived => _shotsReceived;

    public ShotResult ReceiveShot(Coordinate target)
    {
        // S5: daha önce atış yapılmış hücreye (isabet ya da ıska) tekrar atış yapılamaz.
        if (_shotsReceived.Contains(target))
            throw new InvalidOperationException($"{target} hücresine daha önce atış yapıldı.");

        _shotsReceived.Add(target);

        foreach (var ship in _ships)
        {
            if (ship.RegisterHit(target))
            {
                return ship.IsSunk
                    ? new ShotResult(ShotOutcome.Sunk, ship.Cells)
                    : new ShotResult(ShotOutcome.Hit);
            }
        }

        return new ShotResult(ShotOutcome.Miss);
    }

    // R2: alandaki gemi hücrelerini döndürür. Alanın geri kalanı su.
    public IReadOnlyList<Coordinate> Scan(IEnumerable<Coordinate> area)
    {
        return area.Where(cell => _ships.Any(ship => ship.Cells.Contains(cell))).ToList();
    }

    // E1: rakibin 17 hücresinin tamamı vurulduğunda oyun biter.
    public bool AllShipsSunk => _ships.Count > 0 && _ships.All(s => s.IsSunk);

    // T5: otomatik yerleştirmeden önce tahtayı temizlemek için.
    public void Clear()
    {
        _ships.Clear();
        _shotsReceived.Clear();
    }

}