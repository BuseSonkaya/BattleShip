namespace BattleShip.Core;

public enum ShotOutcome { Miss, Hit, Sunk }

public record ShotResult(ShotOutcome Outcome, IReadOnlyList<Coordinate>? SunkShipCells = null);