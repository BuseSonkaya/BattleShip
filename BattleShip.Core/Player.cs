namespace BattleShip.Core;

public class Player
{
    public const int InitialRadars = 3;      // R1
    public const int InitialTorpedoes = 2;   // P1

    public string Name { get; }
    public Board Board { get; } = new();
    public TargetGrid Target { get; } = new();

    public int RadarsLeft { get; private set; } = InitialRadars;
    public int TorpedoesLeft { get; private set; } = InitialTorpedoes;

    public Player(string name)
    {
        Name = name;
    }

    public void ConsumeRadar()
    {
        if (RadarsLeft == 0)
            throw new InvalidOperationException("Radar hakkı kalmadı.");
        RadarsLeft--;
    }

    public void ConsumeTorpedo()
    {
        if (TorpedoesLeft == 0)
            throw new InvalidOperationException("Torpido hakkı kalmadı.");
        TorpedoesLeft--;
    }
}