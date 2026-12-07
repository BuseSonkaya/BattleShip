using BattleShip.Core;

namespace BattleShip.Core.Tests;

// Önceden belirlenmiş değerleri sırayla döndüren sahte zar.
public class FakeDice : IDice
{
    private readonly Queue<int> _values;
    public FakeDice(params int[] values) { _values = new Queue<int>(values); }
    public int Roll() => _values.Dequeue();
}

public class DiceTests
{
    [Fact]
    public void Decide_FarkliZarlar_YuksekOlanBaslar()           // S1
    {
        var roll = StartRoll.Decide(new FakeDice(5, 2));
        Assert.True(roll.FirstPlayerStarts);
    }

    [Fact]
    public void Decide_IkinciOyuncuYuksek_IkinciBaslar()          // S1
    {
        var roll = StartRoll.Decide(new FakeDice(1, 6));
        Assert.False(roll.FirstPlayerStarts);
    }

    [Fact]
    public void Decide_Esitlik_TekrarAtilir()                     // S2
    {
        var roll = StartRoll.Decide(new FakeDice(4, 4, 3, 3, 2, 5));
        Assert.Equal(new StartRoll(2, 5), roll);
    }

    [Fact]
    public void RandomDice_HerZaman1ile6Arasinda_Ve6Gelebilir()
    {
        var dice = new RandomDice(new Random(42));
        var rolls = Enumerable.Range(0, 1000).Select(_ => dice.Roll()).ToList();

        Assert.All(rolls, r => Assert.InRange(r, 1, 6));
        Assert.Contains(6, rolls);
    }
}