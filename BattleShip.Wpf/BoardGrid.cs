using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BattleShip.Core;

namespace BattleShip.Wpf;

// 10×10 tahta + çevresinde 1 hücrelik kenar (harf/rakam etiketleri ve önizlemede taşan kısım için).
public class BoardGrid : UserControl
{
    private const int CellSize = 30;
    private const int N = Coordinate.BoardSize;
    private readonly Border[,] _cells = new Border[N + 2, N + 2];   // satır/sütun -1..10

    public event Action<Coordinate>? CellClicked;         // fare tuşuna basıldı
    public event Action<Coordinate>? CellReleased;        // fare tuşu bırakıldı
    public event Action<Coordinate>? CellDoubleClicked;   // çift tıklama
    public event Action<Coordinate?>? CellHovered;        // null = fare tahtadan çıktı

    public BoardGrid()
    {
        var grid = new Grid();
        for (int i = 0; i < N + 2; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(CellSize) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(CellSize) });
        }

        for (int r = -1; r <= N; r++)
        {
            for (int c = -1; c <= N; c++)
            {
                var coord = new Coordinate(r, c);
                var border = new Border
                {
                    Background = Brushes.Transparent,
                    BorderBrush = Brushes.SteelBlue,
                    BorderThickness = new Thickness(coord.IsInside ? 0.5 : 0)
                };

                if (r == -1 && c >= 0 && c < N) border.Child = Label((c + 1).ToString());
                if (c == -1 && r >= 0 && r < N) border.Child = Label(((char)('A' + r)).ToString());

                if (coord.IsInside)
                {
                    border.MouseLeftButtonDown += (_, e) =>
                    {
                        if (e.ClickCount == 2) CellDoubleClicked?.Invoke(coord);
                        else CellClicked?.Invoke(coord);
                    };
                    border.MouseLeftButtonUp += (_, _) => CellReleased?.Invoke(coord);
                    border.MouseEnter += (_, _) => CellHovered?.Invoke(coord);
                }

                Grid.SetRow(border, r + 1);
                Grid.SetColumn(border, c + 1);
                grid.Children.Add(border);
                _cells[r + 1, c + 1] = border;
            }
        }

        grid.MouseLeave += (_, _) => CellHovered?.Invoke(null);
        Content = grid;
    }

    // Tahta dışındaki (-1 ve 10) koordinatlar da boyanabilir: önizlemede taşan kısım için.
    public void SetCell(Coordinate c, Brush brush)
    {
        if (c.Row < -1 || c.Row > N || c.Col < -1 || c.Col > N) return;
        _cells[c.Row + 1, c.Col + 1].Background = brush;
    }

    public void ClearMargin()
    {
        for (int r = -1; r <= N; r++)
            for (int c = -1; c <= N; c++)
                if (!new Coordinate(r, c).IsInside)
                    _cells[r + 1, c + 1].Background = Brushes.Transparent;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text,
        FontWeight = FontWeights.Bold,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center
    };
}