using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class BoardTests
{
    //Yazım kolaylığı için yazdım. Çok uzundu
    private static Ship H(int size, string origin) => new(size, Coordinate.Parse(origin), Orientation.Horizontal);
    private static Ship V(int size, string origin) => new(size, Coordinate.Parse(origin), Orientation.Vertical);

    [Fact]
    public void TryPlace_GecerliKonum_GemiEklenir()
    {
        var board = new Board();
        Assert.True(board.TryPlace(H(3, "B5")));
        Assert.Single(board.Ships);
    }

    [Fact]
    public void TryPlace_TamSinira_Sigar()          // J7-J8-J9-J10
    {
        var board = new Board();
        Assert.True(board.TryPlace(H(4, "J7")));
    }

    [Fact]
    public void TryPlace_TahtadanTasar_Reddedilir()  // J8-J9-J10-J11
    {
        var board = new Board();
        Assert.False(board.TryPlace(H(4, "J8")));
        Assert.Empty(board.Ships);
    }

    [Fact]
    public void TryPlace_Cakisma_Reddedilir()        // B5-B6-B7 ile A6-B6-C6, B6'da çakışır
    {
        var board = new Board();
        board.TryPlace(H(3, "B5"));
        Assert.False(board.TryPlace(V(3, "A6")));
        Assert.Single(board.Ships);
    }

    [Fact]
    public void TryPlace_Bitisik_KabulEdilir()       // T3: B5-B7 ile C5-C7 yan yana
    {
        var board = new Board();
        board.TryPlace(H(3, "B5"));
        Assert.True(board.TryPlace(H(3, "C5")));
    }
    [Fact]
    public void TryMove_GecerliKonum_GemiTasinir()
    {
        var board = new Board();
        var ship = H(3, "B5");
        board.TryPlace(ship);

        Assert.True(board.TryMove(ship, Coordinate.Parse("E2")));
        Assert.Equal(Coordinate.Parse("E2"), board.Ships[0].Origin);
    }

    [Fact]
    public void TryMove_KendiEskiKonumuylaKesisir_KabulEdilir()   // B5-B7 → B6-B8
    {
        var board = new Board();
        var ship = H(3, "B5");
        board.TryPlace(ship);

        Assert.True(board.TryMove(ship, Coordinate.Parse("B6")));
    }

    [Fact]
    public void TryMove_BaskaGemiyleCakisir_ReddedilirVeYerindeKalir()
    {
        var board = new Board();
        var ship = H(3, "B5");
        board.TryPlace(ship);
        board.TryPlace(H(2, "E5"));

        Assert.False(board.TryMove(ship, Coordinate.Parse("E4")));   // E4-E6, E5'te çakışır
        Assert.Equal(Coordinate.Parse("B5"), board.Ships[0].Origin);
    }

    [Fact]
    public void TryMove_TahtadanTasar_Reddedilir()
    {
        var board = new Board();
        var ship = H(3, "B5");
        board.TryPlace(ship);

        Assert.False(board.TryMove(ship, Coordinate.Parse("B9")));   // B9-B11
    }

    [Fact]
    public void TryRotate_Gecerli_GemiDoner()
    {
        var board = new Board();
        var ship = H(3, "F3");
        board.TryPlace(ship);

        Assert.True(board.TryRotate(ship));
        Assert.Equal(new[] { Coordinate.Parse("D5"), Coordinate.Parse("E5"), Coordinate.Parse("F5") }, board.Ships[0].Cells);
    }

    [Fact]
    public void TryRotate_YukariTasarsa_AsagiKaydirilir()     // T9 örneği: B5-B9 → A9-E9
    {
        var board = new Board();
        var ship = H(5, "B5");
        board.TryPlace(ship);

        Assert.True(board.TryRotate(ship));
        Assert.Equal(Coordinate.Parse("A9"), board.Ships[0].Origin);
    }

    [Fact]
    public void TryRotate_SolaTasarsa_SagaKaydirilir()         // C2-D2-E2 → (E0-E2) → E1-E3
    {
        var board = new Board();
        var ship = V(3, "C2");
        board.TryPlace(ship);

        Assert.True(board.TryRotate(ship));
        Assert.Equal(Coordinate.Parse("E1"), board.Ships[0].Origin);
    }

    [Fact]
    public void TryRotate_KaydirmaSonrasiCakisma_ReddedilirVeYerindeKalir()   // T10
    {
        var board = new Board();
        var ship = H(5, "B5");
        board.TryPlace(ship);
        board.TryPlace(H(2, "D9"));    // A9-E9 olacak yerin D9'unda başka gemi var

        Assert.False(board.TryRotate(ship));
        Assert.Equal(Orientation.Horizontal, board.Ships[0].Orientation);
        Assert.Equal(Coordinate.Parse("B5"), board.Ships[0].Origin);
    }

    [Fact]
    public void TryMove_TahtadaOlmayanGemi_FalseDoner()
    {
        var board = new Board();
        var ship = H(3, "B5");          // tahtaya hiç yerleştirilmedi

        Assert.False(board.TryMove(ship, Coordinate.Parse("E2")));
    }


    [Fact]
    public void ReceiveShot_BosHucre_Iska()
    {
        var board = new Board();
        board.TryPlace(H(3, "B5"));

        Assert.Equal(ShotOutcome.Miss, board.ReceiveShot(Coordinate.Parse("E5")).Outcome);
    }

    [Fact]
    public void ReceiveShot_GemiHucresi_Isabet()
    {
        var board = new Board();
        board.TryPlace(H(3, "B5"));

        Assert.Equal(ShotOutcome.Hit, board.ReceiveShot(Coordinate.Parse("B6")).Outcome);
    }

    [Fact]
    public void ReceiveShot_SonHucre_BattiVeHucreleriVerir()
    {
        var board = new Board();
        board.TryPlace(H(2, "B5"));
        board.ReceiveShot(Coordinate.Parse("B5"));

        var result = board.ReceiveShot(Coordinate.Parse("B6"));

        Assert.Equal(ShotOutcome.Sunk, result.Outcome);
        Assert.Equal(new[] { Coordinate.Parse("B5"), Coordinate.Parse("B6") }, result.SunkShipCells);
    }

    [Fact]
    public void ReceiveShot_BitisikGemiler_SadeceBatanGemininHucreleriniVerir()   // T3
    {
        var board = new Board();
        board.TryPlace(H(2, "B5"));     // B5-B6
        board.TryPlace(H(2, "C5"));     // C5-C6, hemen altında
        board.ReceiveShot(Coordinate.Parse("B5"));
        board.ReceiveShot(Coordinate.Parse("C5"));

        var result = board.ReceiveShot(Coordinate.Parse("B6"));

        Assert.Equal(new[] { Coordinate.Parse("B5"), Coordinate.Parse("B6") }, result.SunkShipCells);
    }

    [Theory]
    [InlineData("B5")]   // önce isabet olan hücre
    [InlineData("E5")]   // önce ıska olan hücre
    public void ReceiveShot_AyniHucreIkinciKez_HataFirlatir(string cell)   // S5
    {
        var board = new Board();
        board.TryPlace(H(3, "B5"));
        board.ReceiveShot(Coordinate.Parse(cell));

        Assert.Throws<InvalidOperationException>(() => board.ReceiveShot(Coordinate.Parse(cell)));
    }

    [Fact]
    public void Scan_AlandakiGemiHucreleriniDoner()     // R2
    {
        var board = new Board();
        board.TryPlace(H(3, "B3"));     // B3-B4-B5: B3 ve B4 alanın içinde, B5 dışında
        board.TryPlace(H(2, "H8"));     // tamamen alanın dışında

        var area = AreaRules.RadarArea(Coordinate.Parse("A1"))!;   // A1-D4
        var shipCells = board.Scan(area);

        Assert.Equal(new[] { Coordinate.Parse("B3"), Coordinate.Parse("B4") }, shipCells);
    }

    //Taşıma döndürme testler
    [Fact]
    public void TahtaKilitliyken_TasimaDondurmeVeYerlesimYapilamaz()
    {
        var board = new Board();
        var ship = H(2, "B2");

        board.TryPlace(ship);
        board.Lock();

        Assert.False(board.TryMove(ship, Coordinate.Parse("D4")));
        Assert.False(board.TryRotate(ship));
        Assert.False(board.TryPlace(H(2, "F5")));

        Assert.Same(ship, board.Ships[0]);
        Assert.Single(board.Ships);
    }

    [Fact]
    public void TahtaKilitliyken_Clear_ExceptionFirlatir()
    {
        var board = new Board();
        board.TryPlace(H(2, "B2"));

        board.Lock();

        Assert.Throws<InvalidOperationException>(() => board.Clear());

        Assert.Single(board.Ships);
    }

    [Fact]
    public void ShipAt_GemiOlanHucredeGemiyi_BosHucredeNullDondurur()
    {
        var board = new Board();
        var ship = H(2, "B2");

        board.TryPlace(ship);

        Assert.Same(ship, board.ShipAt(Coordinate.Parse("B2")));
        Assert.Null(board.ShipAt(Coordinate.Parse("E5")));
    }

    [Fact]
    public void CanMove_GecerliKonumdaTrue_CakismadaFalseDoner_TahtayiDegistirmez()
    {
        var board = new Board();

        var ship1 = H(2, "B2");
        var ship2 = H(2, "D2");

        board.TryPlace(ship1);
        board.TryPlace(ship2);

        Assert.True(board.CanMove(ship1, Coordinate.Parse("A1")));
        Assert.False(board.CanMove(ship1, Coordinate.Parse("D2")));

        Assert.Same(ship1, board.ShipAt(Coordinate.Parse("B2")));
        Assert.Same(ship2, board.ShipAt(Coordinate.Parse("D2")));

        Assert.Equal(2, board.Ships.Count);
    }

}