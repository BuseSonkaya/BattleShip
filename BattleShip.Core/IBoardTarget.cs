namespace BattleShip.Core;

public interface IBoardTarget
{
    ShotResult ReceiveShot(Coordinate target);
    IReadOnlyList<Coordinate> Scan(IEnumerable<Coordinate> area);
    bool AllShipsSunk { get; }
}