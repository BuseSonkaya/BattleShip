namespace BattleShip.Core;

public interface IDice
{
    int Roll();   // 1–6
}

public class RandomDice : IDice
{
    private readonly Random _random;
    public RandomDice(Random random) { _random = random; }
    public int Roll() => _random.Next(1, 7);   // üst sınır dahil değil: 1..6
}

// S1–S2: iki zar atılır, eşitse farklı gelene kadar tekrar atılır.
public record StartRoll(int FirstPlayerRoll, int SecondPlayerRoll)
{
    public bool FirstPlayerStarts => FirstPlayerRoll > SecondPlayerRoll;

    public static StartRoll Decide(IDice dice)
    {
        while (true)
        {
            int a = dice.Roll();
            int b = dice.Roll();
            if (a != b)
                return new StartRoll(a, b);
        }
    }
}