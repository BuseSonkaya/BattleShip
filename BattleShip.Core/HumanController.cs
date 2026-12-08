namespace BattleShip.Core;

// İnsan oyuncu: hamle arayüzden (tıklama) gelene kadar bekler.
public class HumanController : IPlayerController
{
    private TaskCompletionSource<Move>? _pending;

    public Task<Move> GetNextMoveAsync(Game game, Player self)
    {
        _pending = new TaskCompletionSource<Move>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _pending.Task;
    }

    public bool IsWaiting => _pending != null && !_pending.Task.IsCompleted;

    // Arayüz, oyuncu bir hücreye tıklayınca hamleyi buradan verir.
    public void Submit(Move move) => _pending?.TrySetResult(move);

    // Oyun iptal edilirse (yeni oyun, pencere kapandı) bekleyen hamleyi iptal eder.
    public void Cancel() => _pending?.TrySetCanceled();
}