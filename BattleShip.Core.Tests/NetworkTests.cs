using System.Collections.Concurrent;
using BattleShip.Core;

namespace BattleShip.Core.Tests;

// Fake: bellekte çalışan iki uçlu kanal. Birinin gönderdiğini diğeri alır.
public class InMemoryChannel : IMessageChannel
{
    private readonly BlockingCollection<string> _inbox;
    private readonly BlockingCollection<string> _outbox;

    private InMemoryChannel(BlockingCollection<string> inbox, BlockingCollection<string> outbox)
    {
        _inbox = inbox; _outbox = outbox;
    }

    public static (InMemoryChannel A, InMemoryChannel B) CreatePair()
    {
        var aToB = new BlockingCollection<string>();
        var bToA = new BlockingCollection<string>();
        return (new InMemoryChannel(bToA, aToB), new InMemoryChannel(aToB, bToA));
    }

    public void Send(string line) => _outbox.Add(line);
    public string Receive() => _inbox.Take(TimeSpan.FromSeconds(5));
}

file static class BlockingCollectionExtensions
{
    public static string Take(this BlockingCollection<string> c, TimeSpan timeout) =>
        c.TryTake(out var item, timeout) ? item : throw new TimeoutException("Kanalda mesaj gelmedi.");
}

public class NetworkTests
{
    private static Coordinate C(string s) => Coordinate.Parse(s);

    [Fact]
    public void RemoteBoard_SonucuKanaldanOkur()
    {
        var (a, b) = InMemoryChannel.CreatePair();
        b.Send("RESULT HIT");

        var result = new RemoteBoard(a).ReceiveShot(C("B5"));

        Assert.Equal(ShotOutcome.Hit, result.Outcome);
    }

    [Fact]
    public void ReportingBoard_GercekSonucuKanalaYazar()
    {
        var (a, b) = InMemoryChannel.CreatePair();
        var board = new Board();
        board.TryPlace(new Ship(2, C("B5"), Orientation.Horizontal));

        new ReportingBoard(board, b).ReceiveShot(C("B5"));

        Assert.Equal("RESULT HIT", a.Receive());
    }

    // İki taraf, bellekteki kanal üzerinden bilgisayar bilgisayara karşı 20 tam oyun oynar.
    [Fact]
    public async Task AgOyunu_IkiTarafAyniKazananiGorur()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var (chA, chB) = InMemoryChannel.CreatePair();

            // A tarafının bilgisayarı: A yerel, B uzak.
            var aLocal = new Player("A"); var bMirror = new Player("B");
            new AutoPlacer(new Random(seed)).PlaceFleet(aLocal.Board);
            var gameA = new Game(aLocal, new ReportingBoard(aLocal.Board, chA), bMirror, new RemoteBoard(chA));

            // B tarafının bilgisayarı: B yerel, A uzak. A başlıyor, oyuncu sırası iki tarafta da aynı.
            var aMirror = new Player("A"); var bLocal = new Player("B");
            new AutoPlacer(new Random(seed + 1000)).PlaceFleet(bLocal.Board);
            var gameB = new Game(aMirror, new RemoteBoard(chB), bLocal, new ReportingBoard(bLocal.Board, chB));

            var sideA = Task.Run(() => NetworkTurnLoop.RunAsync(
                gameA, aLocal, new ComputerController(new Random(seed)), bMirror, new RemoteController(chA), chA));
            var sideB = Task.Run(() => NetworkTurnLoop.RunAsync(
                gameB, bLocal, new ComputerController(new Random(seed + 1)), aMirror, new RemoteController(chB), chB));

            await Task.WhenAll(sideA, sideB);

            Assert.True(gameA.IsOver && gameB.IsOver);
            Assert.Equal(gameA.Winner!.Name, gameB.Winner!.Name);
        }
    }

    [Fact]
    public void RemoteBoard_BesGemiBatinca_HepsiBattiOlur()
    {
        var (a, b) = InMemoryChannel.CreatePair();
        var remoteBoard = new RemoteBoard(a);

        b.Send("RESULT SUNK A1 A2");
        b.Send("RESULT SUNK B1 B2");
        b.Send("RESULT SUNK C1 C2");
        b.Send("RESULT SUNK D1 D2");

        for (int i = 0; i < 4; i++)
        {
            remoteBoard.ReceiveShot(C("A1"));
        }

        Assert.False(remoteBoard.AllShipsSunk);

        b.Send("RESULT SUNK E1 E2");

        remoteBoard.ReceiveShot(C("A1"));

        Assert.True(remoteBoard.AllShipsSunk);
    }

}