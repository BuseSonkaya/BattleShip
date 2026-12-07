using System.Windows;
using System.Windows.Media;
using BattleShip.Core;

namespace BattleShip.Wpf;

public partial class MainWindow : Window
{
    private enum AttackMode { Fire, Radar, Torpedo }

    private static readonly Brush PreviewOk = new SolidColorBrush(Color.FromArgb(170, 0, 200, 0));
    private static readonly Brush PreviewBad = new SolidColorBrush(Color.FromArgb(170, 220, 0, 0));
    private static readonly Brush UnknownBrush = new SolidColorBrush(Color.FromRgb(30, 58, 95));

    private readonly Random _random = new();
    private Game _game = null!;
    private Player _me = null!, _ai = null!;
    private ComputerController _aiController = null!;
    private AttackMode _mode = AttackMode.Fire;
    private bool _aiThinking;
    private bool _gameOverShown;

    private bool MyTurn => !_game.IsOver && !_aiThinking && _game.Current == _me;

    public MainWindow()
    {
        InitializeComponent();
        EnemyGrid.CellClicked += EnemyCell_Clicked;
        EnemyGrid.CellHovered += EnemyCell_Hovered;
        StartNewGame();
    }

    // ---------- Oyun kurulumu ----------
    private async void StartNewGame()
    {
        _me = new Player("Sen");
        _ai = new Player("Bilgisayar");

        var placer = new AutoPlacer(_random);                   // T4
        placer.PlaceFleet(_me.Board);
        placer.PlaceFleet(_ai.Board);
        _aiController = new ComputerController(_random);

        var roll = StartRoll.Decide(new RandomDice(_random));   // S1
        _game = roll.FirstPlayerStarts
            ? new Game(_me, _me.Board, _ai, _ai.Board)
            : new Game(_ai, _ai.Board, _me, _me.Board);

        _mode = AttackMode.Fire;
        _gameOverShown = false;
        LogList.Items.Clear();
        Log($"Zar: sen {roll.FirstPlayerRoll}, bilgisayar {roll.SecondPlayerRoll}. {_game.Current.Name} başlıyor.");
        Redraw();
        await RunComputerTurnsAsync();
    }

    // ---------- Oyuncunun hamlesi ----------
    private async void EnemyCell_Clicked(Coordinate target)
    {
        if (!MyTurn) return;

        try
        {
            switch (_mode)
            {
                case AttackMode.Fire:
                    var result = _game.Fire(_me, target);
                    Log($"Sen: {target} → {Describe(result.Outcome)}");
                    break;
                case AttackMode.Radar:
                    var shipCells = _game.UseRadar(_me, target);
                    Log($"Sen: radar {target} → {shipCells.Count} gemi hücresi");
                    break;
                case AttackMode.Torpedo:
                    var results = _game.UseTorpedo(_me, target);
                    Log($"Sen: torpido {target} → {results.Count(r => r.Result.Outcome != ShotOutcome.Miss)} isabet");
                    break;
            }
            _mode = AttackMode.Fire;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            Log("Geçersiz hamle: " + ex.Message);   // geçersiz seçim hak tüketmez (R6)
        }

        Redraw();

        if (_game.IsOver)
        {
            ShowGameOverIfNeeded();   // oyun bittiyse bilgisayar döngüsünü başlatma
            return;
        }

        await RunComputerTurnsAsync();
    }

    // ---------- Bilgisayarın hamleleri ----------
    private async Task RunComputerTurnsAsync()
    {
        var game = _game;   // bu arada yeni oyun başlarsa eski oyunun döngüsü dursun
        _aiThinking = true;
        Redraw();

        while (game == _game && !game.IsOver && game.Current == _ai)
        {
            await Task.Delay(700);   // oyuncu bilgisayarın hamlesini görebilsin

            // Beklerken durum değiştiyse (yeni oyun, oyun bitti, sıra geçti) hamle yapma.
            if (game != _game || game.IsOver || game.Current != _ai) return;

            var move = _aiController.ChooseMove(game, _ai);
            game.Apply(_ai, move);
            Log($"Bilgisayar: {MoveName(move)}" +
                (move.Type == MoveType.Fire ? $" → {Describe(_ai.Target[move.Target])}" : ""));
            Redraw();
        }

        if (game == _game)
        {
            _aiThinking = false;
            Redraw();
            ShowGameOverIfNeeded();
        }
    }

    // E1–E2: oyun bitince kazananı ilan et ve tekrar oynamayı sor.
    // E4'e göre mod seçim ekranına dönülmeli; o ekran gelene kadar doğrudan yeni oyun başlar.
    private void ShowGameOverIfNeeded()
    {
        if (!_game.IsOver || _gameOverShown) return;
        _gameOverShown = true;

        string text = _game.Winner == _me ? "Kazandın!" : "Kaybettin.";
        Log(text);

        var answer = MessageBox.Show($"{text}\n\nTekrar oynamak ister misin?", "Oyun bitti",
                                     MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (answer == MessageBoxResult.Yes)
            StartNewGame();
    }

    // ---------- Radar / torpido modları ----------
    private void RadarButton_Click(object sender, RoutedEventArgs e)
    {
        _mode = _mode == AttackMode.Radar ? AttackMode.Fire : AttackMode.Radar;
        Redraw();
    }

    private void TorpedoButton_Click(object sender, RoutedEventArgs e)
    {
        _mode = _mode == AttackMode.Torpedo ? AttackMode.Fire : AttackMode.Torpedo;
        Redraw();
    }

    private void NewGame_Click(object sender, RoutedEventArgs e) => StartNewGame();

    // Fare rakip tahtasında gezerken radar/torpido alanını önizle (R6, P4).
    private void EnemyCell_Hovered(Coordinate? cell)
    {
        Redraw();
        if (cell is null || !MyTurn || _mode == AttackMode.Fire) return;
        var c = cell.Value;

        if (_mode == AttackMode.Radar)
        {
            var brush = AreaRules.RadarArea(c) != null ? PreviewOk : PreviewBad;
            foreach (var x in AreaRules.Square(c.Row, c.Col, AreaRules.RadarSize).Where(x => x.IsInside))
                EnemyGrid.SetCell(x, brush);
        }
        else
        {
            foreach (var x in AreaRules.Square(c.Row - 1, c.Col - 1, AreaRules.TorpedoSize))
                EnemyGrid.SetCell(x, x.IsInside ? PreviewOk : PreviewBad);
        }
    }

    // ---------- Çizim ----------
    private void Redraw()
    {
        var myShipCells = _me.Board.Ships.SelectMany(s => s.Cells).ToHashSet();
        for (int r = 0; r < Coordinate.BoardSize; r++)
        {
            for (int c = 0; c < Coordinate.BoardSize; c++)
            {
                var cell = new Coordinate(r, c);
                bool ship = myShipCells.Contains(cell);
                bool shot = _me.Board.ShotsReceived.Contains(cell);
                OwnGrid.SetCell(cell, ship ? (shot ? Brushes.Red : Brushes.Gray)
                                           : (shot ? Brushes.White : Brushes.LightSkyBlue));

                EnemyGrid.SetCell(cell, EnemyBrush(_me.Target[cell]));
            }
        }
        EnemyGrid.ClearMargin();

        RadarButton.Content = $"Radar ({_me.RadarsLeft})";
        TorpedoButton.Content = $"Torpido ({_me.TorpedoesLeft})";
        RadarButton.IsEnabled = MyTurn && _me.RadarsLeft > 0 && !_game.RadarUsedThisTurn;
        TorpedoButton.IsEnabled = MyTurn && _me.TorpedoesLeft > 0 && !_game.TorpedoUsedThisTurn;

        ModeText.Text = _mode switch
        {
            AttackMode.Radar => "Radar modu: 4×4 alanın sol üst köşesini seç.",
            AttackMode.Torpedo => "Torpido modu: 3×3 alanın merkezini seç.",
            _ => "Ateş etmek için rakip tahtasına tıkla."
        };

        StatusText.Text = _game.IsOver
            ? (_game.Winner == _me ? "Kazandın!" : "Kaybettin.")
            : _game.Current == _me ? "Sıra sende" : "Bilgisayar düşünüyor...";
    }

    private static Brush EnemyBrush(CellState state) => state switch
    {
        CellState.Water => Brushes.LightSkyBlue,
        CellState.ShipSpotted => Brushes.Gold,
        CellState.Hit => Brushes.OrangeRed,
        CellState.Miss => Brushes.White,
        CellState.Sunk => Brushes.DarkRed,
        _ => UnknownBrush
    };

    private static string Describe(ShotOutcome outcome) => outcome switch
    {
        ShotOutcome.Miss => "ıska",
        ShotOutcome.Hit => "isabet",
        _ => "battı!"
    };

    private static string Describe(CellState state) => state switch
    {
        CellState.Miss => "ıska",
        CellState.Hit => "isabet",
        CellState.Sunk => "battı!",
        _ => ""
    };

    private static string MoveName(Move move) => move.Type switch
    {
        MoveType.Radar => $"radar {move.Target}",
        MoveType.Torpedo => $"torpido {move.Target}",
        _ => $"{move.Target}"
    };

    private void Log(string text)
    {
        LogList.Items.Add($"{DateTime.Now:HH:mm:ss} - {text}");
        LogList.ScrollIntoView(LogList.Items[^1]);
    }
}