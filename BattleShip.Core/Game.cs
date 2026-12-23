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
    // Board'lar ayrı veriliyor: ağ oyununda rakibin tahtası bir RemoteBoard olur.
    public Game(Player first, IBoardTarget firstBoard, Player second, IBoardTarget secondBoard)
    {
        _first = first; _firstBoard = firstBoard;
        _second = second; _secondBoard = secondBoard;
        Current = first;
    }

    private IBoardTarget BoardOf(Player p) => p == _first ? _firstBoard : _secondBoard;

    // ---------- Kurallar ----------

    // Hamle kurallara uygun mu? Oyunun durumunu DEĞİŞTİRMEZ.
    // Ağ oyununda geçersiz bir hamlenin rakibe hiç gönderilmemesi için kullanılır.
    public bool CanApply(Player player, Move move, out string error)
    {
        try
        {
            Validate(player, move);
            error = "";
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            error = ex.Message;
            return false;
        }
    }

    // Bütün hamle kuralları tek yerde. Kural ihlalinde exception fırlatır.
    private void Validate(Player player, Move move)
    {
        if (IsOver)
            throw new InvalidOperationException("Oyun bitti.");
        if (player != Current)
            throw new InvalidOperationException($"Sıra {Current.Name} oyuncusunda.");

        switch (move.Type)
        {
            case MoveType.Fire:
                if (!player.Target.CanFireAt(move.Target))                               // S5
                    throw new InvalidOperationException($"{move.Target} hücresine ateş edilemez.");
                break;

            case MoveType.Radar:
                if (RadarUsedThisTurn)                                                   // R5
                    throw new InvalidOperationException("Bu turda radar zaten kullanıldı.");
                if (AreaRules.RadarArea(move.Target) == null)                            // R6–R7
                    throw new ArgumentException($"{move.Target} köşesinden radar alanı tahtadan taşıyor.");
                if (player.RadarsLeft == 0)                                              // R1
                    throw new InvalidOperationException("Radar hakkı kalmadı.");
                break;

            case MoveType.Torpedo:
                if (TorpedoUsedThisTurn)                                                 // P6
                    throw new InvalidOperationException("Bu turda torpido zaten kullanıldı.");
                if (!player.Target.CanFireAt(move.Target))                               // P2
                    throw new InvalidOperationException($"Torpido merkezi {move.Target} daha önce atış yapılmış bir hücre.");
                if (player.TorpedoesLeft == 0)                                           // P1
                    throw new InvalidOperationException("Torpido hakkı kalmadı.");
                break;
        }
    }

    // ---------- Hamleler ----------

    // Hamleyi uygular ve sonucunu döndürür (TC-10: kayıt satırı radar ve torpido sonucunu da yazabilsin).
    public MoveResult Apply(Player player, Move move) => move.Type switch
    {
        MoveType.Radar => new MoveResult(ScannedShipCells: UseRadar(player, move.Target)),
        MoveType.Torpedo => new MoveResult(TorpedoShots: UseTorpedo(player, move.Target)),
        _ => new MoveResult(Shot: Fire(player, move.Target))
    };

    public ShotResult Fire(Player shooter, Coordinate target)
    {
        Validate(shooter, new Move(MoveType.Fire, target));

        var result = BoardOf(Opponent).ReceiveShot(target);
        shooter.Target.ApplyShot(target, result);

        if (!CheckWinner(shooter) && result.Outcome == ShotOutcome.Miss)   // S4
            EndTurn();

        return result;
    }

    public IReadOnlyList<Coordinate> UseRadar(Player user, Coordinate topLeft)
    {
        Validate(user, new Move(MoveType.Radar, topLeft));   // hak, bütün kontrollerden SONRA tüketilir (R6)

        var area = AreaRules.RadarArea(topLeft)!;
        user.ConsumeRadar();
        var shipCells = BoardOf(Opponent).Scan(area);
        user.Target.ApplyScan(area, shipCells);
        RadarUsedThisTurn = true;
        return shipCells;                                    // R4: sıra geçmez
    }

    public IReadOnlyList<(Coordinate Cell, ShotResult Result)> UseTorpedo(Player user, Coordinate center)
    {
        Validate(user, new Move(MoveType.Torpedo, center));

        user.ConsumeTorpedo();
        TorpedoUsedThisTurn = true;

        var results = new List<(Coordinate, ShotResult)>();
        foreach (var cell in AreaRules.TorpedoArea(center))  // P4: kırpılmış alan
        {
            if (!user.Target.CanFireAt(cell))                // P3: atış yapılmış hücreler atlanır
                continue;

            var result = BoardOf(Opponent).ReceiveShot(cell);
            user.Target.ApplyShot(cell, result);
            results.Add((cell, result));
        }

        bool newHit = results.Any(r => r.Item2.Outcome != ShotOutcome.Miss);
        if (!CheckWinner(user) && !newHit)                   // P5
            EndTurn();

        return results;
    }

    // ---------- Yardımcılar ----------

    private bool CheckWinner(Player shooter)                 // E1
    {
        if (BoardOf(Opponent).AllShipsSunk)
            Winner = shooter;
        return IsOver;
    }

    private void EndTurn()                                   // S3
    {
        Current = Opponent;
        RadarUsedThisTurn = false;
        TorpedoUsedThisTurn = false;
    }
}