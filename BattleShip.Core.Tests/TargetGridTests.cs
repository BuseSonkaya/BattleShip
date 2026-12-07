using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class TargetGridTests
{
    private static Coordinate C(string s) => Coordinate.Parse(s);

    [Fact]
    public void YeniGrid_TumHucrelerBilinmiyor()
    {
        var grid = new TargetGrid();
        Assert.Equal(CellState.Unknown, grid[C("A1")]);
        Assert.Equal(CellState.Unknown, grid[C("J10")]);
    }

    [Fact]
    public void ApplyShot_Batti_GemininTumHucreleriBatmisOlur()      // R3
    {
        var grid = new TargetGrid();
        grid.ApplyShot(C("B5"), new ShotResult(ShotOutcome.Hit));
        grid.ApplyShot(C("B6"), new ShotResult(ShotOutcome.Sunk, new[] { C("B5"), C("B6") }));

        Assert.Equal(CellState.Sunk, grid[C("B5")]);
        Assert.Equal(CellState.Sunk, grid[C("B6")]);
    }

    [Fact]
    public void ApplyScan_GemiNoktasiVeSuIsaretlenir()               // R2
    {
        var grid = new TargetGrid();
        var area = AreaRules.RadarArea(C("A1"))!;
        grid.ApplyScan(area, new[] { C("B3") });

        Assert.Equal(CellState.ShipSpotted, grid[C("B3")]);
        Assert.Equal(CellState.Water, grid[C("A1")]);
    }

    [Fact]
    public void ApplyScan_AtisYapilmisHucreyiDegistirmez()           // R8 + R9
    {
        var grid = new TargetGrid();
        grid.ApplyShot(C("B3"), new ShotResult(ShotOutcome.Hit));
        grid.ApplyScan(AreaRules.RadarArea(C("A1"))!, new[] { C("B3") });

        Assert.Equal(CellState.Hit, grid[C("B3")]);
    }

    [Theory]
    [InlineData(CellState.Water)]          // S6: radarın su dediği hücreye ateş edilebilir
    [InlineData(CellState.ShipSpotted)]    // S6: radarın gemi dediği hücreye ateş edilebilir
    public void CanFireAt_RadarlaGorulmusHucre_True(CellState state)
    {
        var grid = new TargetGrid();
        grid.ApplyScan(AreaRules.RadarArea(C("A1"))!,
            state == CellState.ShipSpotted ? new[] { C("A1") } : Array.Empty<Coordinate>());

        Assert.True(grid.CanFireAt(C("A1")));
    }

    [Fact]
    public void CanFireAt_AtisYapilmisHucre_False()                  // S5
    {
        var grid = new TargetGrid();
        grid.ApplyShot(C("E5"), new ShotResult(ShotOutcome.Miss));
        Assert.False(grid.CanFireAt(C("E5")));
    }
}