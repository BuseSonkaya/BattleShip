namespace BattleShip.Core;

public static class Fleet
{
    public static readonly IReadOnlyList<int> Sizes = new[] { 5, 4, 3, 3, 2 };   // T2
}

public class AutoPlacer
{
    private readonly Random _random;

    public AutoPlacer(Random random) { _random = random; }   // test için dışarıdan verilir

    // T4–T5: tahtayı temizler ve filonun tamamını rastgele yerleştirir.
    //Başlangıç noktası, gemi tahtaya sığacak aralıktan seçiliyor
    public void PlaceFleet(Board board)
    {
        board.Clear();
        foreach (int size in Fleet.Sizes)
        {
            Ship ship;
            do
            {
                var orientation = _random.Next(2) == 0 ? Orientation.Horizontal : Orientation.Vertical;
                int height = orientation == Orientation.Vertical ? size : 1;
                int width = orientation == Orientation.Horizontal ? size : 1;
                var origin = new Coordinate(
                    _random.Next(Coordinate.BoardSize - height + 1),
                    _random.Next(Coordinate.BoardSize - width + 1));
                ship = new Ship(size, origin, orientation);
            }
            while (!board.TryPlace(ship));   // çakışırsa yeni bir rastgele konum dene
        }
    }
}