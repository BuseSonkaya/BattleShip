namespace BattleShip.Core;

public class Game
{
    private readonly Player _first, _second;
    private readonly IBoardTarget _firstBoard, _secondBoard;

    public Player Current { get; private set; }
    public Player Opponent => Current == _first ? _second : _first;
    public Player? Winner { get; private set; }
    public bool IsOver => Winner != null;

    public bool RadarUsedThisTurn { get; private set; }      // R5
    public bool TorpedoUsedThisTurn { get; private set; }    // P6

    // first: zarı kazanan, oyuna başlayan oyuncu (S1).
    // Board'lar ayrı veriliyor: ağ oyununda rakibin tahtası bir RemoteBoard olacak.
    public Game(Player first, IBoardTarget firstBoard, Player second, IBoardTarget secondBoard)
    {
        _first = first; _firstBoard = firstBoard;
        _second = second; _secondBoard = secondBoard;
        Current = first;
    }

    private IBoardTarget BoardOf(Player p) => p == _first ? _firstBoard : _secondBoard;

    // ---------- Normal atış ----------
    public ShotResult Fire(Player shooter, Coordinate target)
    {
        EnsureTurn(shooter);
        if (!shooter.Target.CanFireAt(target))                          // S5
            throw new InvalidOperationException($"{target} hücresine ateş edilemez.");

        var result = BoardOf(Opponent).ReceiveShot(target);
        shooter.Target.ApplyShot(target, result);

        if (!CheckWinner(shooter) && result.Outcome == ShotOutcome.Miss)  // S4
            EndTurn();

        return result;
    }

    // ---------- Radar ----------
    public IReadOnlyList<Coordinate> UseRadar(Player user, Coordinate topLeft)
    {
        EnsureTurn(user);
        if (RadarUsedThisTurn)                                          // R5
            throw new InvalidOperationException("Bu turda radar zaten kullanıldı.");

        var area = AreaRules.RadarArea(topLeft)                         // R6–R7
            ?? throw new ArgumentException($"{topLeft} köşesinden radar alanı tahtadan taşıyor.");

        user.ConsumeRadar();                                            // R1
        var shipCells = BoardOf(Opponent).Scan(area);
        user.Target.ApplyScan(area, shipCells);
        RadarUsedThisTurn = true;
        return shipCells;                                               // R4: sıra geçmez
    }

    // ---------- Torpido ----------
    public IReadOnlyList<(Coordinate Cell, ShotResult Result)> UseTorpedo(Player user, Coordinate center)
    {
        EnsureTurn(user);
        if (TorpedoUsedThisTurn)                                        // P6
            throw new InvalidOperationException("Bu turda torpido zaten kullanıldı.");
        if (!user.Target.CanFireAt(center))                             // P2
            throw new InvalidOperationException($"Torpido merkezi {center} daha önce atış yapılmış bir hücre.");

        user.ConsumeTorpedo();                                          // P1
        TorpedoUsedThisTurn = true;

        var results = new List<(Coordinate, ShotResult)>();
        foreach (var cell in AreaRules.TorpedoArea(center))             // P4: kırpılmış alan
        {
            if (!user.Target.CanFireAt(cell))                           // P3: atış yapılmış hücreler atlanır
                continue;

            var result = BoardOf(Opponent).ReceiveShot(cell);
            user.Target.ApplyShot(cell, result);
            results.Add((cell, result));
        }

        bool newHit = results.Any(r => r.Item2.Outcome != ShotOutcome.Miss);
        if (!CheckWinner(user) && !newHit)                              // P5
            EndTurn();

        return results;
    }

    // ---------- Yardımcılar ----------
    private void EnsureTurn(Player p)
    {
        if (IsOver)
            throw new InvalidOperationException("Oyun bitti.");
        if (p != Current)
            throw new InvalidOperationException($"Sıra {Current.Name} oyuncusunda.");
    }

    private bool CheckWinner(Player shooter)                            // E1
    {
        if (BoardOf(Opponent).AllShipsSunk)
            Winner = shooter;
        return IsOver;
    }

    private void EndTurn()                                              // S3
    {
        Current = Opponent;
        RadarUsedThisTurn = false;
        TorpedoUsedThisTurn = false;
    }

    // Hamleyi türüne göre ilgili metoda yönlendirir.
    public void Apply(Player player, Move move)
    {
        switch (move.Type)
        {
            case MoveType.Fire: Fire(player, move.Target); break;
            case MoveType.Radar: UseRadar(player, move.Target); break;
            case MoveType.Torpedo: UseTorpedo(player, move.Target); break;
        }
    }

}