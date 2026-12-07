namespace BattleShip.Core;

public static class NetworkSetup
{
    public const string Ready = "READY";

    // T12: iki taraf da yerleşimi kilitleyince READY gönderir ve rakibin READY'sini bekler.
    public static void ExchangeReady(IMessageChannel channel)
    {
        channel.Send(Ready);
        var line = channel.Receive();
        if (line != Ready)
            throw new FormatException($"READY bekleniyordu: '{line}'");
    }

    // S1: iki zarı da sunucu atar ve istemciye gönderir.
    // StartRoll'da FirstPlayer = sunucu, SecondPlayer = istemci.
    public static StartRoll HostRollDice(IMessageChannel channel, IDice dice)
    {
        var roll = StartRoll.Decide(dice);
        channel.Send(Protocol.Encode(roll));
        return roll;
    }

    public static StartRoll ClientReceiveDice(IMessageChannel channel) =>
        Protocol.DecodeDice(channel.Receive());

    // Zar sonucuna göre oyunu kurar. İki tarafta da oyuncu sırası aynı olur.
    public static (Game Game, Player Remote) CreateGame(Player local, bool isHost, StartRoll roll, IMessageChannel channel)
    {
        var remote = new Player("Rakip");
        var localBoard = new ReportingBoard(local.Board, channel);
        var remoteBoard = new RemoteBoard(channel);

        bool localStarts = isHost == roll.FirstPlayerStarts;
        var game = localStarts
            ? new Game(local, localBoard, remote, remoteBoard)
            : new Game(remote, remoteBoard, local, localBoard);

        return (game, remote);
    }
}