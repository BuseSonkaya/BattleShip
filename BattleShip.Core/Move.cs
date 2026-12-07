namespace BattleShip.Core;

public enum MoveType { Fire, Radar, Torpedo }

public record Move(MoveType Type, Coordinate Target);

// Hamlenin kaynağı: insan (UI), bilgisayar ya da ağdaki rakip.
public interface IPlayerController
{
    Task<Move> GetNextMoveAsync(Game game, Player self);
}