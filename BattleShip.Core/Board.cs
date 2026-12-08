namespace BattleShip.Core;

public class Board : IBoardTarget
{
    private readonly List<Ship> _ships = new();
    private readonly HashSet<Coordinate> _shotsReceived = new();

    public IReadOnlyList<Ship> Ships => _ships;
    public IReadOnlyCollection<Coordinate> ShotsReceived => _shotsReceived;

    // ===================== Yerleştirme (T6–T12) =====================

    // T12: oyun başlayınca yerleşim kilitlenir.
    public bool IsLocked { get; private set; }
    public void Lock() => IsLocked = true;

    // Arayüzde tıklanan hücredeki gemiyi bulmak için.
    public Ship? ShipAt(Coordinate cell) => _ships.FirstOrDefault(s => s.Cells.Contains(cell));

    // Yeni gemi yerleştirme (T11).
    public bool TryPlace(Ship ship)
    {
        if (IsLocked || !CanPlace(ship, null))
            return false;

        _ships.Add(ship);
        return true;
    }

    // Gemiyi taşıma (T6).
    public bool TryMove(Ship ship, Coordinate newOrigin)
    {
        var moved = new Ship(ship.Size, newOrigin, ship.Orientation);
        return TryReplace(ship, moved);
    }

    // Sürükleme önizlemesi için: gemi oraya taşınabilir mi? (Tahtayı değiştirmez.)
    public bool CanMove(Ship ship, Coordinate newOrigin) =>
        !IsLocked && _ships.Contains(ship) &&
        CanPlace(new Ship(ship.Size, newOrigin, ship.Orientation), ship);

    // Gemiyi döndürme (T8–T10).
    public bool TryRotate(Ship ship) => TryReplace(ship, RotatedInside(ship));

    // Döndürme önizlemesi için: döndürülüp tahtanın içine kaydırılmış hali (T8–T9).
    public static Ship RotatedInside(Ship ship) => ShiftInside(ship.Rotated());

    // T5: otomatik yerleştirmeden önce tahtayı temizlemek için.
    public void Clear()
    {
        if (IsLocked)
            throw new InvalidOperationException("Yerleşim kilitli.");
        _ships.Clear();
        _shotsReceived.Clear();
    }

    // Ortak kontrol: candidate gemi tahtaya konabilir mi?
    // ignore: kontrol sırasında göz ardı edilecek gemi (taşınan ya da döndürülen geminin kendisi).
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

    // Tahtadaki oldShip'i candidate ile değiştirmeyi dener. Taşıma ve döndürmenin ortak kısmı.
    private bool TryReplace(Ship oldShip, Ship candidate)
    {
        if (IsLocked)
            return false;                       // T12

        int index = _ships.IndexOf(oldShip);
        if (index == -1)
            return false;                       // gemi tahtada değil

        if (!CanPlace(candidate, oldShip))
            return false;                       // taşma ya da başka gemiyle çakışma

        _ships[index] = candidate;
        return true;
    }

    // Tahtadan taşan gemiyi, taşmayacak şekilde tahtanın içine kaydırır (T9).
    private static Ship ShiftInside(Ship ship)
    {
        int height = ship.Orientation == Orientation.Vertical ? ship.Size : 1;
        int width = ship.Orientation == Orientation.Horizontal ? ship.Size : 1;

        int row = Math.Clamp(ship.Origin.Row, 0, Coordinate.BoardSize - height);
        int col = Math.Clamp(ship.Origin.Col, 0, Coordinate.BoardSize - width);

        return new Ship(ship.Size, new Coordinate(row, col), ship.Orientation);
    }

    // ===================== Oyun (IBoardTarget) =====================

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
}