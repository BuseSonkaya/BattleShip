using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class ComputerControllerTests
{
    private static Coordinate C(string s) => Coordinate.Parse(s);

    private static (Game game, Player ai) NewGame()
    {
        var ai = new Player("AI");
        var other = new Player("Other");
        return (new Game(ai, ai.Board, other, other.Board), ai);
    }

    [Fact]
    public void Isabetvarsa_KomsuyaAtesEder()
    {
        var (game, ai) = NewGame();
        ai.Target.ApplyShot(C("E5"), new ShotResult(ShotOutcome.Hit));

        var move = new ComputerController(new Random(1)).ChooseMove(game, ai);

        Assert.Equal(MoveType.Fire, move.Type);
        Assert.Contains(move.Target, new[] { C("D5"), C("F5"), C("E4"), C("E6") });
    }

    [Fact]
    public void GemiNoktasiVarsa_OraAtesEder()
    {
        var (game, ai) = NewGame();
        ai.Target.ApplyScan(AreaRules.RadarArea(C("A1"))!, new[] { C("C3") });

        var move = new ComputerController(new Random(1)).ChooseMove(game, ai);

        Assert.Equal(new Move(MoveType.Fire, C("C3")), move);
    }

    [Fact]
    public void BosTahtada_RadarHakkiVarsa_RadarKullanir()
    {
        var (game, ai) = NewGame();
        var move = new ComputerController(new Random(1)).ChooseMove(game, ai);
        Assert.Equal(MoveType.Radar, move.Type);
    }

    // Bilgisayar bilgisayara karşı 50 tam oyun: hiç geçersiz hamle yapmamalı ve oyun bitmeli.
    [Fact]
    public void BilgisayarBilgisayaraKarsi_50Oyun_HepsiGecerliHamleylebiter()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            var a = new Player("A");
            var b = new Player("B");
            new AutoPlacer(new Random(seed)).PlaceFleet(a.Board);
            new AutoPlacer(new Random(seed + 1000)).PlaceFleet(b.Board);

            var game = new Game(a, a.Board, b, b.Board);
            var ai = new ComputerController(new Random(seed));

            int moves = 0;
            while (!game.IsOver && moves < 500)
            {
                var current = game.Current;
                game.Apply(current, ai.ChooseMove(game, current));   // geçersiz hamle exception fırlatır
                moves++;
            }

            Assert.True(game.IsOver, $"seed {seed}: oyun {moves} hamlede bitmedi");
        }
    }

    [Fact]
    public void IsabetKosedeyse_SadeceTahtaIcindekiKomsulara()
    {
        var (game, ai) = NewGame();

        ai.Target.ApplyShot(C("A1"), new ShotResult(ShotOutcome.Hit));

        var move = new ComputerController(new Random(1)).ChooseMove(game, ai);

        Assert.Equal(MoveType.Fire, move.Type);
        Assert.Contains(move.Target, new[] { C("A2"), C("B1") });
    }

}