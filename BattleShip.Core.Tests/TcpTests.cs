using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class TcpTests
{
    private const int Timeout = 5000;   // testte sonsuza kadar beklemesin

    private static async Task<(TcpChannel Server, TcpChannel Client)> ConnectPair()
    {
        using var host = TcpHost.Start(0);
        var acceptTask = host.AcceptAsync(Timeout);
        var client = await TcpChannel.ConnectAsync("127.0.0.1", host.Port, Timeout);
        return (await acceptTask, client);
    }

    [Fact]
    public async Task Tcp_MesajKarsiTarafaUlasir()
    {
        var (server, client) = await ConnectPair();
        using (server) using (client)
        {
            server.Send("MOVE FIRE B5");
            Assert.Equal("MOVE FIRE B5", client.Receive());
        }
    }

    [Theory]
    [InlineData(2, 5, "Rakip", "İstemci")]
    [InlineData(5, 2, "Sunucu", "Rakip")]
    public async Task ElSikisma_TamOlarakBirTarafBaslar(
    int hostDice,
    int clientDice,
    string expectedHostStarter,
    string expectedClientStarter)
    {
        var (server, client) = await ConnectPair();

        using (server)
        using (client)
        {
            var hostRoll = NetworkSetup.HostRollDice(
                server, new FakeDice(hostDice, clientDice));

            var clientRoll = NetworkSetup.ClientReceiveDice(client);

            Assert.Equal(hostRoll, clientRoll);

            var (hostGame, _) = NetworkSetup.CreateGame(
                new Player("Sunucu"), true, hostRoll, server);

            var (clientGame, _) = NetworkSetup.CreateGame(
                new Player("İstemci"), false, clientRoll, client);

            Assert.Equal(expectedHostStarter, hostGame.Current.Name);
            Assert.Equal(expectedClientStarter, clientGame.Current.Name);
        }
    }

    [Fact]
    public async Task Tcp_TamOyun_IkiTarafAyniKazananiGorur()
    {
        var (server, client) = await ConnectPair();
        using (server) using (client)
        {
            var hostPlayer = new Player("Sunucu");
            var clientPlayer = new Player("İstemci");
            new AutoPlacer(new Random(1)).PlaceFleet(hostPlayer.Board);
            new AutoPlacer(new Random(2)).PlaceFleet(clientPlayer.Board);

            var hostReady = Task.Run(() => NetworkSetup.ExchangeReady(server));
            NetworkSetup.ExchangeReady(client);
            await hostReady;

            var roll = NetworkSetup.HostRollDice(server, new RandomDice(new Random(3)));
            NetworkSetup.ClientReceiveDice(client);

            var (hostGame, hostRemote) = NetworkSetup.CreateGame(hostPlayer, true, roll, server);
            var (clientGame, clientRemote) = NetworkSetup.CreateGame(clientPlayer, false, roll, client);

            await Task.WhenAll(
                Task.Run(() => NetworkTurnLoop.RunAsync(hostGame, hostPlayer, new ComputerController(new Random(4)),
                                                        hostRemote, new RemoteController(server), server)),
                Task.Run(() => NetworkTurnLoop.RunAsync(clientGame, clientPlayer, new ComputerController(new Random(5)),
                                                        clientRemote, new RemoteController(client), client)));

            // Sunucu kazandıysa: sunucu kendini kazanan, istemci "Rakip"i kazanan görür. Tersi de geçerli.
            bool hostWon = hostGame.Winner == hostPlayer;
            bool clientSawHostWin = clientGame.Winner == clientRemote;
            Assert.Equal(hostWon, clientSawHostWin);
        }
    }
}