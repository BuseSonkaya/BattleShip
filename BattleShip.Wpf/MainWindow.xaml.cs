using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Media;
using BattleShip.Core;

namespace BattleShip.Wpf;

public partial class MainWindow : Window
{
    private enum Phase { Placement, Connecting, Playing }
    private enum AttackMode { Fire, Radar, Torpedo }

    private static readonly Brush PreviewOk = new SolidColorBrush(Color.FromArgb(170, 0, 200, 0));
    private static readonly Brush PreviewBad = new SolidColorBrush(Color.FromArgb(170, 220, 0, 0));
    private static readonly Brush UnknownBrush = new SolidColorBrush(Color.FromRgb(30, 58, 95));

    private readonly Random _random = new();
    private Phase _phase;
    private Game? _game;                           // yerleştirme aşamasında henüz oyun yok
    private Player _me = null!;
    private Player _opponent = null!;              // bilgisayar ya da ağdaki rakibin yerel kopyası
    private ComputerController? _aiController;     // sadece bilgisayara karşı
    private HumanController? _human;               // sadece ağ oyununda
    private TcpHost? _host;
    private TcpChannel? _channel;
    private int _session;                          // yeni oyun başlayınca eski bağlantının hataları yok sayılır
    private AttackMode _mode = AttackMode.Fire;
    private bool _aiThinking;
    private bool _gameOverShown;

    // Sürükleme durumu (T6)
    private Ship? _dragShip;
    private int _dragRowOffset, _dragColOffset;

    private bool IsNetworkGame => _human != null;

    private bool MyTurn =>
        _phase == Phase.Playing && _game != null && !_game.IsOver && !_aiThinking && _game.Current == _me;

    public MainWindow()
    {
        InitializeComponent();

        OwnGrid.CellClicked += OwnCell_Pressed;
        OwnGrid.CellHovered += OwnCell_Hovered;
        OwnGrid.CellReleased += OwnCell_Released;
        OwnGrid.CellDoubleClicked += OwnCell_DoubleClicked;

        EnemyGrid.CellClicked += EnemyCell_Clicked;
        EnemyGrid.CellHovered += EnemyCell_Hovered;

        MyIpText.Text = $"Senin IP adresin: {LocalIp()}";
        StartPlacement();
    }

    protected override void OnClosed(EventArgs e)
    {
        _session++;          // kapanırken oluşan bağlantı hataları yok sayılsın
        CloseConnection();
        base.OnClosed(e);
    }

    // =====================================================================
    // Yerleştirme aşaması (T4–T12)
    // =====================================================================

    private void StartPlacement()
    {
        CloseConnection();
        _session++;

        _phase = Phase.Placement;
        _game = null;
        _human = null;
        _aiController = null;
        _me = new Player("Sen");
        _opponent = new Player("Bilgisayar");   // ağ oyununda NetworkSetup "Rakip" adında bir kopya oluşturur

        new AutoPlacer(_random).PlaceFleet(_me.Board);   // T4

        _mode = AttackMode.Fire;
        _aiThinking = false;
        _gameOverShown = false;
        _dragShip = null;

        LogList.Items.Clear();
        Log("Gemilerini yerleştir: sürükleyerek taşı, çift tıklayarak döndür. Oyun modunu seç ve Başla'ya bas.");
        Redraw();
    }

    private void ModeRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) Redraw();   // pencere yüklenirken çağrılırsa diğer kontroller henüz hazır değil
    }

    private void AutoPlace_Click(object sender, RoutedEventArgs e)   // T5
    {
        if (_phase != Phase.Placement) return;
        new AutoPlacer(_random).PlaceFleet(_me.Board);
        Redraw();
    }

    private async void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_phase != Phase.Placement) return;

        if (ComputerRadio.IsChecked == true)
        {
            await StartComputerGameAsync();
            return;
        }

        bool isHost = HostRadio.IsChecked == true;
        if (!int.TryParse(PortBox.Text, out int port) || port is < 1 or > 65535)
        {
            Log("Geçersiz port: 1 ile 65535 arasında bir sayı gir.");
            return;
        }
        string ip = IpBox.Text.Trim();
        if (!isHost && ip.Length == 0)
        {
            Log("Sunucunun IP adresini gir.");
            return;
        }

        await StartNetworkGameAsync(isHost, ip, port);
    }

    // Sürüklemeyi başlat: tıklanan hücrede gemi varsa onu tut.
    private void OwnCell_Pressed(Coordinate cell)
    {
        if (_phase != Phase.Placement) return;
        var ship = _me.Board.ShipAt(cell);
        if (ship == null) return;

        _dragShip = ship;
        _dragRowOffset = cell.Row - ship.Origin.Row;
        _dragColOffset = cell.Col - ship.Origin.Col;
    }

    // Sürüklerken geminin gideceği yeri önizle: yeşil = bırakılabilir, kırmızı = bırakılamaz.
    private void OwnCell_Hovered(Coordinate? cell)
    {
        if (_dragShip == null) return;
        Redraw();

        if (cell is null)            // fare tahtadan çıktı: sürüklemeyi iptal et
        {
            _dragShip = null;
            return;
        }

        var origin = DragOrigin(cell.Value);
        var candidate = new Ship(_dragShip.Size, origin, _dragShip.Orientation);
        var brush = _me.Board.CanMove(_dragShip, origin) ? PreviewOk : PreviewBad;
        foreach (var c in candidate.Cells)
            OwnGrid.SetCell(c, brush);
    }

    // Bırak: geçerliyse gemiyi taşı, değilse yerinde kalsın (T6).
    private void OwnCell_Released(Coordinate cell)
    {
        if (_dragShip == null) return;
        var ship = _dragShip;
        _dragShip = null;

        var origin = DragOrigin(cell);
        if (origin != ship.Origin && !_me.Board.TryMove(ship, origin))
            Log("Gemi oraya bırakılamaz: tahtadan taşıyor ya da başka bir gemiyle çakışıyor.");
        Redraw();
    }

    // Çift tıklama: döndür. Dönemiyorsa gideceği yeri kısa süre kırmızı göster (T7–T10).
    private async void OwnCell_DoubleClicked(Coordinate cell)
    {
        if (_phase != Phase.Placement) return;
        _dragShip = null;

        var ship = _me.Board.ShipAt(cell);
        if (ship == null) return;

        if (_me.Board.TryRotate(ship))
        {
            Redraw();
            return;
        }

        Log("Gemi döndürülemiyor: başka bir gemiyle çakışıyor.");
        Redraw();
        foreach (var c in Board.RotatedInside(ship).Cells)
            OwnGrid.SetCell(c, PreviewBad);
        await Task.Delay(600);
        Redraw();
    }

    private Coordinate DragOrigin(Coordinate hovered) =>
        new(hovered.Row - _dragRowOffset, hovered.Col - _dragColOffset);

    // =====================================================================
    // Bilgisayara karşı oyun (M1)
    // =====================================================================

    private async Task StartComputerGameAsync()
    {
        _me.Board.Lock();                                       // T12
        new AutoPlacer(_random).PlaceFleet(_opponent.Board);
        _opponent.Board.Lock();
        _aiController = new ComputerController(_random);

        var roll = StartRoll.Decide(new RandomDice(_random));   // S1
        _game = roll.FirstPlayerStarts
            ? new Game(_me, _me.Board, _opponent, _opponent.Board)
            : new Game(_opponent, _opponent.Board, _me, _me.Board);
        _phase = Phase.Playing;

        Log($"Zar: sen {roll.FirstPlayerRoll}, bilgisayar {roll.SecondPlayerRoll}. {StartText()}");
        Redraw();
        await RunComputerTurnsAsync();
    }

    private async Task RunComputerTurnsAsync()
    {
        var game = _game;   // bu arada yeni oyun başlarsa eski oyunun döngüsü dursun
        if (game == null || _aiController == null) return;

        _aiThinking = true;
        Redraw();

        while (game == _game && !game.IsOver && game.Current == _opponent)
        {
            await Task.Delay(700);   // oyuncu bilgisayarın hamlesini görebilsin

            // Beklerken durum değiştiyse (yeni oyun, oyun bitti, sıra geçti) hamle yapma.
            if (game != _game || game.IsOver || game.Current != _opponent) return;

            var move = _aiController.ChooseMove(game, _opponent);
            game.Apply(_opponent, move);
            Log(MoveLog(_opponent, move));
            Redraw();
        }

        if (game == _game)
        {
            _aiThinking = false;
            Redraw();
            ShowGameOverIfNeeded();
        }
    }

    // =====================================================================
    // Ağ üzerinden oyun (M2)
    // =====================================================================

    private async Task StartNetworkGameAsync(bool isHost, string ip, int port)
    {
        int session = _session;
        _me.Board.Lock();                                       // T12
        _phase = Phase.Connecting;
        Redraw();

        try
        {
            TcpChannel channel;
            if (isHost)
            {
                _host = TcpHost.Start(port);
                Log($"Sunucu açıldı ({LocalIp()}:{port}). Rakip bekleniyor...");
                channel = await _host.AcceptAsync();
            }
            else
            {
                Log($"{ip}:{port} adresine bağlanılıyor...");
                channel = await TcpChannel.ConnectAsync(ip, port);
            }

            if (session != _session)        // beklerken "Yeni oyun"a basıldı
            {
                channel.Dispose();
                return;
            }
            _channel = channel;

            Log("Rakip bağlandı. Rakibin hazır olması bekleniyor...");
            await Task.Run(() => NetworkSetup.ExchangeReady(channel));

            var roll = isHost
                ? NetworkSetup.HostRollDice(channel, new RandomDice(_random))   // S1: zarı sunucu atar
                : await Task.Run(() => NetworkSetup.ClientReceiveDice(channel));

            var (game, remote) = NetworkSetup.CreateGame(_me, isHost, roll, channel);
            _game = game;
            _opponent = remote;
            _human = new HumanController();
            _phase = Phase.Playing;

            int mine = isHost ? roll.FirstPlayerRoll : roll.SecondPlayerRoll;
            int theirs = isHost ? roll.SecondPlayerRoll : roll.FirstPlayerRoll;
            Log($"Zar: sen {mine}, rakip {theirs}. {StartText()}");
            Redraw();

            await NetworkTurnLoop.RunAsync(game, _me, _human, remote, new RemoteController(channel), channel,
                (who, move) => { Log(MoveLog(who, move)); Redraw(); });

            CloseConnection();
            Redraw();
            ShowGameOverIfNeeded();
        }
        catch (Exception ex) when (ex is IOException or SocketException or FormatException
                                      or InvalidOperationException or OperationCanceledException)
        {
            if (session != _session) return;   // oyuncu yeni oyun başlattı ya da pencere kapanıyor

            string reason = ex switch
            {
                SocketException => "Sunucuya bağlanılamadı. IP adresini ve portu kontrol et, sunucunun açık olduğundan emin ol.",
                IOException => "Rakip bağlantıyı kapattı.",
                FormatException => "Rakipten geçersiz bir mesaj geldi.",
                _ => ex.Message
            };

            Log("Bağlantı hatası: " + reason);
            MessageBox.Show(reason, "Bağlantı hatası", MessageBoxButton.OK, MessageBoxImage.Warning);
            StartPlacement();
        }
    }

    private void CloseConnection()
    {
        _human?.Cancel();
        _host?.Dispose();
        _host = null;
        _channel?.Dispose();
        _channel = null;
    }

    // =====================================================================
    // Oyuncunun hamlesi (iki modda ortak)
    // =====================================================================

    private async void EnemyCell_Clicked(Coordinate target)
    {
        if (!MyTurn) return;
        var game = _game!;

        var type = _mode switch
        {
            AttackMode.Radar => MoveType.Radar,
            AttackMode.Torpedo => MoveType.Torpedo,
            _ => MoveType.Fire
        };
        var move = new Move(type, target);

        // Kurallar Game'de: geçersiz hamle hiç uygulanmaz ve hak tüketmez (R6).
        if (!game.CanApply(_me, move, out var error))
        {
            Log("Geçersiz hamle: " + error);
            return;
        }
        _mode = AttackMode.Fire;

        if (IsNetworkGame)
        {
            _human!.Submit(move);   // ağ döngüsü hamleyi rakibe gönderir ve uygular
            return;
        }

        game.Apply(_me, move);
        Log(MoveLog(_me, move));
        Redraw();

        if (game.IsOver)
        {
            ShowGameOverIfNeeded();   // oyun bittiyse bilgisayar döngüsünü başlatma
            return;
        }

        await RunComputerTurnsAsync();
    }

    // E1–E2: oyun bitince kazananı ilan et ve tekrar oynamayı sor.
    private void ShowGameOverIfNeeded()
    {
        if (_game == null || !_game.IsOver || _gameOverShown) return;
        _gameOverShown = true;

        string text = _game.Winner == _me ? "Kazandın!" : "Kaybettin.";
        Log(text);

        var answer = MessageBox.Show($"{text}\n\nTekrar oynamak ister misin?", "Oyun bitti",
                                     MessageBoxButton.YesNo, MessageBoxImage.Information);
        if (answer == MessageBoxResult.Yes)
            StartPlacement();   // E4: yerleştirme ve mod seçimi ekranına dönülür
    }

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

    private void NewGame_Click(object sender, RoutedEventArgs e) => StartPlacement();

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

    // =====================================================================
    // Çizim ve metinler
    // =====================================================================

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
        OwnGrid.ClearMargin();
        EnemyGrid.ClearMargin();

        bool placing = _phase == Phase.Placement;
        AutoPlaceButton.IsEnabled = placing;
        StartButton.IsEnabled = placing;
        ComputerRadio.IsEnabled = HostRadio.IsEnabled = ClientRadio.IsEnabled = placing;
        IpBox.IsEnabled = placing && ClientRadio.IsChecked == true;
        PortBox.IsEnabled = placing && ComputerRadio.IsChecked != true;

        RadarButton.Content = $"Radar ({_me.RadarsLeft})";
        TorpedoButton.Content = $"Torpido ({_me.TorpedoesLeft})";
        RadarButton.IsEnabled = MyTurn && _me.RadarsLeft > 0 && !_game!.RadarUsedThisTurn;
        TorpedoButton.IsEnabled = MyTurn && _me.TorpedoesLeft > 0 && !_game!.TorpedoUsedThisTurn;

        ModeText.Text = placing
            ? "Gemiyi sürükleyerek taşı, çift tıklayarak döndür."
            : _mode switch
            {
                AttackMode.Radar => "Radar modu: 4×4 alanın sol üst köşesini seç.",
                AttackMode.Torpedo => "Torpido modu: 3×3 alanın merkezini seç.",
                _ => "Ateş etmek için rakip tahtasına tıkla."
            };

        StatusText.Text = _phase switch
        {
            Phase.Placement => "Gemilerini yerleştir",
            Phase.Connecting => "Bağlantı bekleniyor...",
            _ when _game!.IsOver => _game.Winner == _me ? "Kazandın!" : "Kaybettin.",
            _ when _game!.Current == _me => "Sıra sende",
            _ => IsNetworkGame ? "Rakibin hamlesi bekleniyor..." : "Bilgisayar düşünüyor..."
        };
    }

    private string StartText() =>
        _game!.Current == _me ? "Sen başlıyorsun." : $"{_opponent.Name} başlıyor.";

    // Kayıt satırı: atışlarda sonucu da yazar.
    private string MoveLog(Player who, Move move)
    {
        string name = who == _me ? "Sen" : _opponent.Name;
        string what = move.Type switch
        {
            MoveType.Radar => $"radar {move.Target}",
            MoveType.Torpedo => $"torpido {move.Target}",
            _ => $"{move.Target}"
        };
        if (move.Type != MoveType.Fire)
            return $"{name}: {what}";

        string result = who == _me ? Describe(_me.Target[move.Target]) : DescribeOwnCell(move.Target);
        return $"{name}: {what} → {result}";
    }

    // Rakibin benim tahtama yaptığı atışın sonucu.
    private string DescribeOwnCell(Coordinate cell)
    {
        var ship = _me.Board.ShipAt(cell);
        return ship == null ? "ıska" : ship.IsSunk ? "battı!" : "isabet";
    }

    private static string Describe(CellState state) => state switch
    {
        CellState.Miss => "ıska",
        CellState.Hit => "isabet",
        CellState.Sunk => "battı!",
        _ => ""
    };

    private static Brush EnemyBrush(CellState state) => state switch
    {
        CellState.Water => Brushes.LightSkyBlue,
        CellState.ShipSpotted => Brushes.Gold,
        CellState.Hit => Brushes.OrangeRed,
        CellState.Miss => Brushes.White,
        CellState.Sunk => Brushes.DarkRed,
        _ => UnknownBrush
    };

    private static string LocalIp()
    {
        try
        {
            return Dns.GetHostEntry(Dns.GetHostName()).AddressList
                       .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))
                       ?.ToString() ?? "127.0.0.1";
        }
        catch (SocketException)
        {
            return "127.0.0.1";
        }
    }

    private void Log(string text)
    {
        LogList.Items.Add($"{DateTime.Now:HH:mm:ss} - {text}");
        LogList.ScrollIntoView(LogList.Items[^1]);
    }
}