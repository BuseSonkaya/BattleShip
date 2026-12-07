using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class ProtocolTests
{
    private static Coordinate C(string s) => Coordinate.Parse(s);

    [Theory]
    [InlineData(MoveType.Fire, "B5", "MOVE FIRE B5")]
    [InlineData(MoveType.Radar, "A1", "MOVE RADAR A1")]
    [InlineData(MoveType.Torpedo, "J10", "MOVE TORPEDO J10")]
    public void Move_GidisDonus(MoveType type, string cell, string expectedLine)
    {
        var move = new Move(type, C(cell));
        Assert.Equal(expectedLine, Protocol.Encode(move));
        Assert.Equal(move, Protocol.DecodeMove(expectedLine));
    }

    [Fact]
    public void ShotResult_Batti_HucrelerleGidisDonus()
    {
        var result = new ShotResult(ShotOutcome.Sunk, new[] { C("B5"), C("B6") });
        var line = Protocol.Encode(result);

        Assert.Equal("RESULT SUNK B5 B6", line);
        var decoded = Protocol.DecodeShotResult(line);
        Assert.Equal(ShotOutcome.Sunk, decoded.Outcome);
        Assert.Equal(result.SunkShipCells, decoded.SunkShipCells);
    }

    [Fact]
    public void Scan_BosListe_GidisDonus()
    {
        Assert.Equal("SCAN", Protocol.EncodeScan(Array.Empty<Coordinate>()));
        Assert.Empty(Protocol.DecodeScan("SCAN"));
    }

    [Fact]
    public void Dice_GidisDonus()
    {
        Assert.Equal(new StartRoll(5, 2), Protocol.DecodeDice(Protocol.Encode(new StartRoll(5, 2))));
    }

    [Theory]
    [InlineData("MOVE FIRE b5")]       // 1. Küçük harfli koordinat
    [InlineData("WRONG FIRE B5")]      // 2. Yanlış anahtar kelime
    [InlineData("MOVE B5")]            // 3. Eksik parça (hamle türü yok)
    [InlineData("MOVE LASER B5")]      // 4. Bilinmeyen hamle türü
    [InlineData("MOVE FIRE B5 EXTRA")] // 5. Fazla parça
    [InlineData("MOVE FIRE Z15")]      // 6. Geçersiz koordinat
    [InlineData("")]                  // 7. Boş mesaj
    public void DecodeMove_GecersizMesaj_HataFirlatir(string line)
    {
        Assert.Throws<FormatException>(() => Protocol.DecodeMove(line));
    }
}