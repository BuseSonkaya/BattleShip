using BattleShip.Core;

namespace BattleShip.Core.Tests;

public class AreaRulesTests
{
    // R7: geçerli sol üst köşeler A–G satırları ve 1–7 sütunları.
    // Geçerli bölgenin dört köşesi test edilir.
    [Theory]
    [InlineData("A1")]   // sol üst köşe
    [InlineData("A7")]   // sağ üst köşe: son geçerli sütun
    [InlineData("G1")]   // sol alt köşe: son geçerli satır
    [InlineData("G7")]   // sağ alt köşe: son geçerli satır ve sütun
    public void RadarArea_GecerliKose_16HucreDoner(string topLeft)
    {
        Assert.Equal(16, AreaRules.RadarArea(Coordinate.Parse(topLeft))!.Count);
    }

    // R6: alanı taşıran köşeler geçersiz.
    // Geçerli bölgenin hemen dışındaki değerler test edilir.
    [Theory]
    [InlineData("A8")]   // sağdan taşar: ilk geçersiz sütun, satır en üstte
    [InlineData("G8")]   // sağdan taşar: ilk geçersiz sütun, satır son geçerli satırda
    [InlineData("H1")]   // alttan taşar: ilk geçersiz satır, sütun en solda
    [InlineData("H7")]   // alttan taşar: ilk geçersiz satır, sütun son geçerli sütunda
    [InlineData("H8")]   // iki yönden birden taşar
    public void RadarArea_TasanKose_NullDoner(string topLeft)
    {
        Assert.Null(AreaRules.RadarArea(Coordinate.Parse(topLeft)));
    }

    // P4: torpido merkezi tıklanan hücre, tahta dışına taşan hücreler kırpılır.
    [Theory]
    [InlineData("E5", 9)]    // iç bölge: tam alan
    [InlineData("B2", 9)]    // köşeye en yakın tam alan (sınırın hemen içi)
    [InlineData("A1", 4)]    // sol üst köşe
    [InlineData("J10", 4)]   // sağ alt köşe
    [InlineData("A5", 6)]    // üst kenar
    [InlineData("J5", 6)]    // alt kenar
    [InlineData("E1", 6)]    // sol kenar
    [InlineData("E10", 6)]   // sağ kenar
    public void TorpedoArea_KirpilmisHucreSayisi(string center, int expectedCount)
    {
        Assert.Equal(expectedCount, AreaRules.TorpedoArea(Coordinate.Parse(center)).Count);
    }
}