namespace BattleShip.Core;

// Satır satır mesaj gönderip alan bağlantı. Gerçek uygulaması TCP soketi olacak.
public interface IMessageChannel
{
    void Send(string line);
    string Receive();   // mesaj gelene kadar bekler
}

// Hamleyi YAPAN tarafta rakibin tahtası. Sonuçları ağdan okur.
// Gemi konumlarını hiç bilmez (N1), sadece gelen sonuçları sayar.
public class RemoteBoard : IBoardTarget
{
    private readonly IMessageChannel _channel;
    private int _sunkShips;

    public RemoteBoard(IMessageChannel channel) { _channel = channel; }

    public ShotResult ReceiveShot(Coordinate target)
    {
        var result = Protocol.DecodeShotResult(_channel.Receive());
        if (result.Outcome == ShotOutcome.Sunk) _sunkShips++;
        return result;
    }

    public IReadOnlyList<Coordinate> Scan(IEnumerable<Coordinate> area) =>
        Protocol.DecodeScan(_channel.Receive());

    public bool AllShipsSunk => _sunkShips == Fleet.Sizes.Count;   // E1: 5 gemi battıysa
}

// Hamleyi ALAN tarafta kendi gerçek tahtası. Her sonucu hesaplar ve ağa yazar.
// Board'u değiştirmeden ona yeni bir davranış ekliyor: "decorator" kalıbı.
public class ReportingBoard : IBoardTarget
{
    private readonly IBoardTarget _inner;
    private readonly IMessageChannel _channel;

    public ReportingBoard(IBoardTarget inner, IMessageChannel channel)
    {
        _inner = inner; _channel = channel;
    }

    public ShotResult ReceiveShot(Coordinate target)
    {
        var result = _inner.ReceiveShot(target);
        _channel.Send(Protocol.Encode(result));
        return result;
    }

    public IReadOnlyList<Coordinate> Scan(IEnumerable<Coordinate> area)
    {
        var shipCells = _inner.Scan(area);
        _channel.Send(Protocol.EncodeScan(shipCells));
        return shipCells;
    }

    public bool AllShipsSunk => _inner.AllShipsSunk;
}

// Rakibin hamlesini ağdan okur.
public class RemoteController : IPlayerController
{
    private readonly IMessageChannel _channel;
    public RemoteController(IMessageChannel channel) { _channel = channel; }

    public Task<Move> GetNextMoveAsync(Game game, Player self) =>
        Task.Run(() => Protocol.DecodeMove(_channel.Receive()));
}

// Ağ oyununda bir tarafın tur döngüsü.
// Ağ oyununda bir tarafın tur döngüsü.
public static class NetworkTurnLoop
{
    public static async Task RunAsync(Game game, Player local, IPlayerController localController,
                                      Player remote, IPlayerController remoteController,
                                      IMessageChannel channel,
                                      Action<Player, Move, MoveResult>? onMoveApplied = null)
    {
        while (!game.IsOver)
        {
            if (game.Current == local)
            {
                var move = await localController.GetNextMoveAsync(game, local);
                if (!game.CanApply(local, move, out var error))
                    throw new InvalidOperationException(error);   // geçersiz hamle rakibe hiç gönderilmez
                channel.Send(Protocol.Encode(move));
                var result = game.Apply(local, move);
                onMoveApplied?.Invoke(local, move, result);
            }
            else
            {
                var move = await remoteController.GetNextMoveAsync(game, remote);
                var result = game.Apply(remote, move);            // rakibin hamlesini kendi Game'im doğrular
                onMoveApplied?.Invoke(remote, move, result);
            }
        }
    }
}