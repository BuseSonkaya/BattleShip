using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class AutoPlacerTests
{
    [Fact]
    public void PlaceFleet_1000FarkliSeed_HerZamanGecerliFilo()       // T2, T11
    {
        for (int seed = 0; seed < 1000; seed++)
        {
            var board = new Board();
            new AutoPlacer(new Random(seed)).PlaceFleet(board);

            Assert.Equal(new[] { 5, 4, 3, 3, 2 }, board.Ships.Select(s => s.Size));
            var allCells = board.Ships.SelectMany(s => s.Cells).ToList();
            Assert.Equal(17, allCells.Count);
            Assert.Equal(17, allCells.Distinct().Count());   // çakışma yok
            Assert.All(allCells, c => Assert.True(c.IsInside));
        }
    }

    [Fact]
    public void PlaceFleet_EskiGemileriTemizler()                    // T5
    {
        var board = new Board();
        var placer = new AutoPlacer(new Random(1));
        placer.PlaceFleet(board);
        placer.PlaceFleet(board);

        Assert.Equal(5, board.Ships.Count);
    }

    [Fact]
    public void PlaceFleet_AyniSeed_AyniYerlesim()
    {
        var board1 = new Board();
        var board2 = new Board();

        new AutoPlacer(new Random(7)).PlaceFleet(board1);
        new AutoPlacer(new Random(7)).PlaceFleet(board2);

        var cells1 = board1.Ships
            .SelectMany(s => s.Cells)
            .ToList();

        var cells2 = board2.Ships
            .SelectMany(s => s.Cells)
            .ToList();

        Assert.Equal(cells1, cells2);
    }

}