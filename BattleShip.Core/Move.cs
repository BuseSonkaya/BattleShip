namespace BattleShip.Core;

public enum MoveType { Fire, Radar, Torpedo }

public record Move(MoveType Type, Coordinate Target);

// Uygulanan bir hamlenin sonucu. Hamlenin türüne göre alanlardan yalnızca biri doludur.
public record MoveResult(
    ShotResult? Shot = null,                                                  // normal atış
    IReadOnlyList<Coordinate>? ScannedShipCells = null,                       // radar: alandaki gemi hücreleri
    IReadOnlyList<(Coordinate Cell, ShotResult Result)>? TorpedoShots = null) // torpido: atış yapılan hücreler
{
    // Kayıt satırının "→" sonrasındaki kısmı. Örnek: "isabet", "3 gemi hücresi", "E6 isabet, F6 battı!, 6 ıska".
    public string Describe()
    {
        if (Shot != null) return Word(Shot.Outcome);
        if (ScannedShipCells != null)
            return ScannedShipCells.Count == 0 ? "gemi yok" : $"{ScannedShipCells.Count} gemi hücresi";
        if (TorpedoShots != null)
        {
            var hits = TorpedoShots.Where(t => t.Result.Outcome != ShotOutcome.Miss)
                                   .Select(t => $"{t.Cell} {Word(t.Result.Outcome)}").ToList();
            int misses = TorpedoShots.Count - hits.Count;
            if (misses > 0) hits.Add($"{misses} ıska");
            return hits.Count == 0 ? "atış yapılacak hücre yok" : string.Join(", ", hits);
        }
        return "";
    }

    private static string Word(ShotOutcome o) => o switch
    {
        ShotOutcome.Miss => "ıska",
        ShotOutcome.Hit => "isabet",
        _ => "battı!"
    };
}

// Hamlenin kaynağı: insan (UI), bilgisayar ya da ağdaki rakip.
public interface IPlayerController
{
    Task<Move> GetNextMoveAsync(Game game, Player self);
}