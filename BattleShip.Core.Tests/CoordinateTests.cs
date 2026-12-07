using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class CoordinateTests
{
    [Theory]
    [InlineData("A1", 0, 0)]
    [InlineData("J10", 9, 9)]   // iki haneli sütun
    [InlineData("C5", 2, 4)]
    public void Parse_GecerliMetin_DogruKoordinat(string text, int row, int col)
    {
        Assert.Equal(new Coordinate(row, col), Coordinate.Parse(text));
    }

    [Theory]
    [InlineData("K1")]    // satır sınırın dışında
    [InlineData("A0")]    // sütun alt sınırın altında
    [InlineData("A11")]   // sütun üst sınırın üstünde
    [InlineData("5B")]    // sıra ters
    [InlineData("")]
    [InlineData("A 5")]
    [InlineData("A+5")]
    [InlineData("A05")]
    [InlineData("A99999999999")]
    //regresyon testi için
    [InlineData("b5")]
    public void Parse_GecersizMetin_HataFirlatir(string text)
    {
        Assert.Throws<FormatException>(() => Coordinate.Parse(text));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(9, 9, true)]
    [InlineData(-1, 0, false)]
    [InlineData(0, 10, false)]
    public void IsInside_SinirDegerleri(int row, int col, bool expected)
    {
        Assert.Equal(expected, new Coordinate(row, col).IsInside);
    }

    [Theory]
    [InlineData("A1")]
    [InlineData("J10")]
    public void ToString_ParseIleGidisDonus(string text)
    {
        Assert.Equal(text, Coordinate.Parse(text).ToString());
    }
}