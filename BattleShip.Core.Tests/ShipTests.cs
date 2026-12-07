using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class ShipTests
{
    [Fact]
    public void Cells_Yatay_SagaDogruUzanir()
    {
        var ship = new Ship(3, Coordinate.Parse("B5"), Orientation.Horizontal);

        var expected = new[] { Coordinate.Parse("B5"), Coordinate.Parse("B6"), Coordinate.Parse("B7") };
        Assert.Equal(expected, ship.Cells);
    }

    [Fact]
    public void Cells_Dikey_AsagiDogruUzanir()
    {
        var ship = new Ship(3, Coordinate.Parse("B5"), Orientation.Vertical);

        var expected = new[] { Coordinate.Parse("B5"), Coordinate.Parse("C5"), Coordinate.Parse("D5") };
        Assert.Equal(expected, ship.Cells);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    public void Cells_HucreSayisiBoyutaEsittir(int size)
    {
        var ship = new Ship(size, Coordinate.Parse("A1"), Orientation.Horizontal);

        Assert.Equal(size, ship.Cells.Count);
    }

    [Fact]
    public void RegisterHit_GemininHucresi_TrueDoner()
    {
        var ship = new Ship(3, Coordinate.Parse("B5"), Orientation.Horizontal);
        Assert.True(ship.RegisterHit(Coordinate.Parse("B6")));
    }

    [Fact]
    public void RegisterHit_GemininDisinda_FalseDoner()
    {
        var ship = new Ship(3, Coordinate.Parse("B5"), Orientation.Horizontal);
        Assert.False(ship.RegisterHit(Coordinate.Parse("C5")));
    }

    [Fact]
    public void IsSunk_TumHucrelerVurulunca_True()
    {
        var ship = new Ship(2, Coordinate.Parse("B5"), Orientation.Horizontal);
        ship.RegisterHit(Coordinate.Parse("B5"));
        ship.RegisterHit(Coordinate.Parse("B6"));
        Assert.True(ship.IsSunk);
    }

    [Fact]
    public void IsSunk_AyniHucreIkiKezVurulunca_BatmamisKalir()
    {
        var ship = new Ship(2, Coordinate.Parse("B5"), Orientation.Horizontal);
        ship.RegisterHit(Coordinate.Parse("B5"));
        ship.RegisterHit(Coordinate.Parse("B5"));
        Assert.False(ship.IsSunk);
    }

    [Fact]
    public void Rotated_Yatay_PivotEtrafindaYukariDoner()
    {
        // F3-F4-F5, pivot F5 → D5-E5-F5
        var ship = new Ship(3, Coordinate.Parse("F3"), Orientation.Horizontal);
        var rotated = ship.Rotated();

        var expected = new[] { Coordinate.Parse("D5"), Coordinate.Parse("E5"), Coordinate.Parse("F5") };
        Assert.Equal(expected, rotated.Cells);
    }

    [Fact]
    public void Rotated_Dikey_PivotEtrafindaSolaDoner()
    {
        // C5-D5-E5, pivot E5 → E3-E4-E5
        var ship = new Ship(3, Coordinate.Parse("C5"), Orientation.Vertical);
        var rotated = ship.Rotated();

        var expected = new[] { Coordinate.Parse("E3"), Coordinate.Parse("E4"), Coordinate.Parse("E5") };
        Assert.Equal(expected, rotated.Cells);
    }

    [Fact]
    public void Rotated_IkiKez_IlkKonumaDoner()
    {
        var ship = new Ship(3, Coordinate.Parse("F3"), Orientation.Horizontal);
        Assert.Equal(ship.Cells, ship.Rotated().Rotated().Cells);
    }

    [Fact]
    public void Rotated_TahtadanTasarsa_KaydirmaYapmaz()
    {
        // B5-B9, pivot B9 → yukarı 3 hücre taşar. Kaydırma Board'un işi.
        var ship = new Ship(5, Coordinate.Parse("B5"), Orientation.Horizontal);
        var rotated = ship.Rotated();

        Assert.Equal(new Coordinate(-3, 8), rotated.Origin);
    }

}