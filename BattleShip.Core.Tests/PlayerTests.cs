
using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class PlayerTests
{
    //AAA (Arrange-Act-Assert) kullandım.
    [Fact]
    public void YeniOyuncu_BaslangicHaklariDogru()
    {
        var player = new Player("Buse");

        Assert.Equal(3, player.RadarsLeft);
        Assert.Equal(2, player.TorpedoesLeft);
    }

    [Fact]
    public void ConsumeRadar_RadarHakkiniBirAzaltir()
    {
        var player = new Player("Buse");

        player.ConsumeRadar();

        Assert.Equal(2, player.RadarsLeft);
    }

    [Fact]
    public void ConsumeRadar_HakBittiginde_ExceptionFirlatir()
    {
        var player = new Player("Buse");

        player.ConsumeRadar();
        player.ConsumeRadar();
        player.ConsumeRadar();

        Assert.Throws<InvalidOperationException>(
            () => player.ConsumeRadar()
        );

        Assert.Equal(0, player.RadarsLeft);
    }

    [Fact]
    public void ConsumeTorpedo_HakBittiginde_ExceptionFirlatir()
    {
        var player = new Player("Buse");

        player.ConsumeTorpedo();
        player.ConsumeTorpedo();

        Assert.Throws<InvalidOperationException>(
            () => player.ConsumeTorpedo()
        );

        Assert.Equal(0, player.TorpedoesLeft);
    }
}
