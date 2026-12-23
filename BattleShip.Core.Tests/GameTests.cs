using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class GameTests
{
    private static Coordinate C(string s) => Coordinate.Parse(s);
    private static Ship H(int size, string origin) => new(size, C(origin), Orientation.Horizontal);

    // A başlar. B'nin tek gemisi B5-B6, A'nın tek gemisi H1-H2.
    private static (Game game, Player a, Player b) NewGame()
    {
        var a = new Player("A");
        var b = new Player("B");
        a.Board.TryPlace(H(2, "H1"));
        b.Board.TryPlace(H(2, "B5"));
        return (new Game(a, a.Board, b, b.Board), a, b);
    }

    [Fact]
    public void Fire_Iska_SiraGecer()                           // S4
    {
        var (game, a, b) = NewGame();
        game.Fire(a, C("E5"));
        Assert.Same(b, game.Current);
    }

    [Fact]
    public void Fire_Isabet_SiraKalir()                         // S4
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));
        Assert.Same(a, game.Current);
    }

    [Fact]
    public void Fire_SirasiOlmayanOyuncu_HataFirlatir()
    {
        var (game, _, b) = NewGame();
        Assert.Throws<InvalidOperationException>(() => game.Fire(b, C("H1")));
    }

    [Fact]
    public void Fire_AyniHucreIkinciKez_HataFirlatir()          // S5
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));
        Assert.Throws<InvalidOperationException>(() => game.Fire(a, C("B5")));
    }

    [Fact]
    public void Fire_SonGemiBatar_OyunBiterVeKazananBelli()     // E1
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));
        game.Fire(a, C("B6"));
        Assert.True(game.IsOver);
        Assert.Same(a, game.Winner);
    }

    [Fact]
    public void Fire_OyunBittiktenSonra_HataFirlatir()
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));
        game.Fire(a, C("B6"));
        Assert.Throws<InvalidOperationException>(() => game.Fire(a, C("E5")));
    }

    [Fact]
    public void UseRadar_SirayiBitirmezVeHakAzalir()            // R4, R1
    {
        var (game, a, _) = NewGame();
        game.UseRadar(a, C("A1"));
        Assert.Same(a, game.Current);
        Assert.Equal(2, a.RadarsLeft);
    }

    [Fact]
    public void UseRadar_TasanAlan_HakTuketmez()
    {
        var (game, a, _) = NewGame();

        Assert.Throws<ArgumentException>(
            () => game.UseRadar(a, C("H8"))
        );

        Assert.Equal(3, a.RadarsLeft);
    }

    [Fact]
    public void UseRadar_AyniTurdaIkinciKez_HataFirlatir()      // R5
    {
        var (game, a, _) = NewGame();
        game.UseRadar(a, C("A1"));
        Assert.Throws<InvalidOperationException>(() => game.UseRadar(a, C("E1")));
    }

    [Fact]
    public void UseRadar_YeniTurda_TekrarKullanilabilir()       // R5
    {
        var (game, a, b) = NewGame();
        game.UseRadar(a, C("A1"));
        game.Fire(a, C("E5"));   // ıska → sıra B'de
        game.Fire(b, C("E5"));   // ıska → sıra A'da
        game.UseRadar(a, C("E1"));
        Assert.Equal(1, a.RadarsLeft);
    }

    [Fact]
    public void UseTorpedo_YeniIsabetVarsa_SiraKalir()          // P5
    {
        var (game, a, _) = NewGame();
        game.UseTorpedo(a, C("A5"));   // A4-B6 arası, B5 ve B6'yı da vurur
        Assert.Same(a, game.Current);
    }

    [Fact]
    public void UseTorpedo_YeniIsabetYoksa_SiraGecer()          // P5
    {
        var (game, a, b) = NewGame();
        game.UseTorpedo(a, C("H8"));
        Assert.Same(b, game.Current);
    }

    [Fact]
    public void UseTorpedo_AtisYapilmisHucreleriAtlar()         // P3
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));                       // isabet, sıra A'da kalır
        var results = game.UseTorpedo(a, C("B6"));   // A5-C7: 9 hücre, B5 atlanır
        Assert.Equal(8, results.Count);
    }

    [Fact]
    public void UseTorpedo_MerkezAtisYapilmis_HataFirlatir()   // P2
    {
        var (game, a, _) = NewGame();
        game.Fire(a, C("B5"));
        Assert.Throws<InvalidOperationException>(() => game.UseTorpedo(a, C("B5")));
    }


    [Fact]
    public void CanApply_GecerliAtis_TrueDoner()
    {
        var (game, a, _) = NewGame();

        bool ok = game.CanApply(
            a,
            new Move(MoveType.Fire, C("E5")),
            out var error);

        Assert.True(ok);
        Assert.Equal("", error);
        Assert.Same(a, game.Current);                                    
        Assert.Equal(CellState.Unknown, a.Target[C("E5")]);              
    }

    [Fact]
    public void CanApply_SirasiOlmayanOyuncu_FalseDoner()
    {
        var (game, _, b) = NewGame();

        bool ok = game.CanApply(
            b,
            new Move(MoveType.Fire, C("E5")),
            out var error);

        Assert.False(ok);
        Assert.NotEqual("", error);
    }

    [Fact]
    public void CanApply_TasanRadarAlani_HakTuketmez()
    {
        var (game, a, _) = NewGame();

        bool ok = game.CanApply(
            a,
            new Move(MoveType.Radar, C("H8")),
            out var error);

        Assert.False(ok);
        Assert.NotEqual("", error);
        Assert.Equal(3, a.RadarsLeft);
    }

    // ---------- TC-10: Apply hamlenin sonucunu döndürür ----------

    [Fact]
    public void Apply_Radar_GemiHucreleriniDondurur()            // TC-10
    {
        var (game, a, _) = NewGame();                            // B'nin gemisi B5-B6
        var result = game.Apply(a, new Move(MoveType.Radar, C("A4")));   // A4-D7 alanı
        Assert.Equal(new[] { C("B5"), C("B6") }, result.ScannedShipCells);
        Assert.Equal("2 gemi hücresi", result.Describe());
    }

    [Fact]
    public void Apply_Torpido_VurulanHucreleriVeSonuclariDondurur()   // TC-10
    {
        var (game, a, _) = NewGame();
        var result = game.Apply(a, new Move(MoveType.Torpedo, C("A5")));  // A4-B6: 6 hücre, B5 ve B6 gemi
        Assert.Equal(6, result.TorpedoShots!.Count);
        Assert.Equal("B5 isabet, B6 battı!, 4 ıska", result.Describe());
    }

    [Fact]
    public void Apply_NormalAtis_SonucuDondurur()                // TC-10: eski davranış korunur
    {
        var (game, a, _) = NewGame();
        Assert.Equal("ıska", game.Apply(a, new Move(MoveType.Fire, C("E5"))).Describe());
    }
}
