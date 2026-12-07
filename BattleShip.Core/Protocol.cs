namespace BattleShip.Core;

// Ağ mesajlarının metin biçimi. Her mesaj tek satır.
// Geçersiz her mesaj FormatException fırlatır (N2).
public static class Protocol
{
    // ---------- Hamle ----------
    public static string Encode(Move move) =>
        $"MOVE {move.Type.ToString().ToUpperInvariant()} {move.Target}";

    public static Move DecodeMove(string line)
    {
        var parts = Split(line, "MOVE");
        if (parts.Length != 2)
            throw new FormatException($"Geçersiz hamle mesajı: '{line}'");

        var type = parts[0] switch
        {
            "FIRE" => MoveType.Fire,
            "RADAR" => MoveType.Radar,
            "TORPEDO" => MoveType.Torpedo,
            _ => throw new FormatException($"Bilinmeyen hamle türü: '{line}'")
        };
        return new Move(type, Coordinate.Parse(parts[1]));
    }

    // ---------- Atış sonucu ----------
    public static string Encode(ShotResult result) => result.Outcome switch
    {
        ShotOutcome.Miss => "RESULT MISS",
        ShotOutcome.Hit => "RESULT HIT",
        _ => "RESULT SUNK " + string.Join(" ", result.SunkShipCells!)
    };

    public static ShotResult DecodeShotResult(string line)
    {
        var parts = Split(line, "RESULT");
        if (parts.Length == 1 && parts[0] == "MISS") return new ShotResult(ShotOutcome.Miss);
        if (parts.Length == 1 && parts[0] == "HIT") return new ShotResult(ShotOutcome.Hit);
        if (parts.Length >= 3 && parts[0] == "SUNK")                          // en küçük gemi 2 hücre
            return new ShotResult(ShotOutcome.Sunk, parts.Skip(1).Select(Coordinate.Parse).ToList());

        throw new FormatException($"Geçersiz sonuç mesajı: '{line}'");
    }

    // ---------- Radar sonucu ----------
    public static string EncodeScan(IReadOnlyList<Coordinate> shipCells) =>
        shipCells.Count == 0 ? "SCAN" : "SCAN " + string.Join(" ", shipCells);

    public static IReadOnlyList<Coordinate> DecodeScan(string line) =>
        Split(line, "SCAN").Select(Coordinate.Parse).ToList();

    // ---------- Zar ----------
    public static string Encode(StartRoll roll) => $"DICE {roll.FirstPlayerRoll} {roll.SecondPlayerRoll}";

    public static StartRoll DecodeDice(string line)
    {
        var parts = Split(line, "DICE");
        if (parts.Length != 2
            || !int.TryParse(parts[0], out int a) || !int.TryParse(parts[1], out int b)
            || a is < 1 or > 6 || b is < 1 or > 6 || a == b)                  // S2: eşit zar gönderilmez
            throw new FormatException($"Geçersiz zar mesajı: '{line}'");
        return new StartRoll(a, b);
    }

    // "KEYWORD a b c" → ["a", "b", "c"]. Keyword tutmazsa FormatException.
    private static string[] Split(string line, string keyword)
    {
        var parts = (line ?? "").Split(' ');
        if (parts[0] != keyword)
            throw new FormatException($"'{keyword}' mesajı bekleniyordu: '{line}'");
        return parts.Skip(1).ToArray();
    }
}