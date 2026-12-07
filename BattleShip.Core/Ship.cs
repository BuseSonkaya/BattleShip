namespace BattleShip.Core;

public enum Orientation { Horizontal, Vertical }

public class Ship
{
    public int Size { get; }
    public Coordinate Origin { get; }
    public Orientation Orientation { get; }

    //Boyut, başlangıç hücresi ve yön
    public Ship(int size, Coordinate origin, Orientation orientation)
    {
        Size = size;
        Origin = origin;
        Orientation = orientation;
    }

    public IReadOnlyList<Coordinate> Cells
    {
        get
        {
            var cells = new List<Coordinate>();
            for (int i = 0; i < Size; i++)
            {
                // Yatay ise:  new Coordinate(Origin.Row, Origin.Col + i)  → listeye ekle
                if (Orientation == Orientation.Horizontal)
                    cells.Add(new Coordinate(Origin.Row, Origin.Col + i));

                // Dikey ise:  satır i kadar artar, sütun aynı kalır       → listeye ekle
                else if (Orientation == Orientation.Vertical)
                    cells.Add(new Coordinate(Origin.Row+i, Origin.Col));
            }
            return cells;
        }
    }

    private readonly HashSet<Coordinate> _hits = new();

    public bool RegisterHit(Coordinate target)
    {
        // 1. Gemi bu hücreyi kaplamıyorsa false döndür.  
        if (!Cells.Contains(target))
            return false;

        // 2. Kaplıyorsa _hits'e ekle ve true döndür.
        // hücreyi _hits'e ekle
        _hits.Add(target);
        return true;
    }

    public bool IsSunk => _hits.Count == Size;

    public Ship Rotated()
    {
        var pivot = Cells[Size-1];

        if (Orientation == Orientation.Horizontal)
        {
            var newOrigin = new Coordinate(
                pivot.Row - (Size - 1),
                pivot.Col
            );

            return new Ship(Size, newOrigin, Orientation.Vertical);
        }
        else
        {
            var newOrigin = new Coordinate(
                pivot.Row,
                pivot.Col - (Size - 1)
            );

            return new Ship(Size, newOrigin, Orientation.Horizontal);
        }
    }

}