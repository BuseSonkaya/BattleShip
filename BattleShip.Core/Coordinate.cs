namespace BattleShip.Core;

public readonly record struct Coordinate(int Row, int Col)
{
    public const int BoardSize = 10;

    public bool IsInside => Row >= 0 && Row < BoardSize && Col >= 0 && Col < BoardSize;

    public static Coordinate Parse(string text)
    {
        // 1. En az 2 karakter olmalı ("A1").
        if (string.IsNullOrEmpty(text) || text.Length < 2)
            throw new FormatException($"Geçersiz koordinat: '{text}'");

        // 2. İlk karakter A–J arasında olmalı.
        char letter = text[0];
        if (letter < 'A' || letter > 'J')
            throw new FormatException($"Geçersiz satır: '{text}'");
        int row = letter - 'A';

        // 3. Kalan kısım sadece rakamlardan oluşmalı. ("A 5" ve "A+5" burada yakalanır)
        string digits = text.Substring(1);
        foreach (char c in digits)
        {
            if (!char.IsDigit(c))
                throw new FormatException($"Geçersiz sütun: '{text}'");
        }

        // 4. Başında sıfır olmamalı. ("A05" burada yakalanır)
        if (digits[0] == '0')
            throw new FormatException($"Geçersiz sütun: '{text}'");

        // 4b. En fazla 2 hane ("A99999999999" burada yakalanır, int taşmasını önler)
        if (digits.Length>2)
            throw new FormatException($"Geçersiz sütun: '{text}'");

        // 5. Sayı 1 ile 10 arasında olmalı.
        int number = int.Parse(digits);
        if (number < 1 || number > 10)
            throw new FormatException($"Geçersiz sütun: '{text}'");

        return new Coordinate(row, number - 1);
    }

    public override string ToString() => $"{(char)('A' + Row)}{Col + 1}";
}