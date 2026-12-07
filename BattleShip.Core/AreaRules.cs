namespace BattleShip.Core;

public static class AreaRules
{
    public const int RadarSize = 4;
    public const int TorpedoSize = 3;

    // R6–R7: tıklanan hücre 4×4 alanın sol üst köşesi. Alan taşıyorsa geçersiz (null).
    public static IReadOnlyList<Coordinate>? RadarArea(Coordinate topLeft)
    {
        var cells = Square(topLeft.Row, topLeft.Col, RadarSize);
        return cells.All(c => c.IsInside) ? cells : null;
    }

    // P4: tıklanan hücre 3×3 alanın merkezi. Taşan hücreler kırpılır.
    public static IReadOnlyList<Coordinate> TorpedoArea(Coordinate center)
    {
        return Square(center.Row - 1, center.Col - 1, TorpedoSize)
            .Where(c => c.IsInside)
            .ToList();
    }

    public static List<Coordinate> Square(int top, int left, int size)
    {
        var cells = new List<Coordinate>();
        for (int r = top; r < top + size; r++)
            for (int c = left; c < left + size; c++)
                cells.Add(new Coordinate(r, c));
        return cells;
    }
}