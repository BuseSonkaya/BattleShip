using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class HumanControllerTests
{
    [Fact]
    public async Task Submit_BekleyenHamleyiTamamlar()
    {
        var human = new HumanController();
        var task = human.GetNextMoveAsync(null!, null!);   // HumanController game ve player'ı kullanmıyor
        Assert.True(human.IsWaiting);

        var move = new Move(MoveType.Fire, Coordinate.Parse("B5"));
        human.Submit(move);

        Assert.Equal(move, await task);
        Assert.False(human.IsWaiting);
    }
}