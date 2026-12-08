using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using BattleCity.Models;
using BattleCity;

namespace BattleCityGraphics;

// Главное окно приложения: отрисовка поля, обработка ввода, связь с игровой логикой
public partial class MainWindow : Window
{
    private const double BoardCellFontSize = 18; // Размер шрифта символа клетки поля

    private readonly DispatcherTimer _timer;     // Таймер игрового цикла (100 мс)
    private readonly TextBlock[,] _cells;        // Двумерный массив клеток поля для отрисовки
    private Game _game;                          // Ссылка на экземпляр игровой логики

    public MainWindow()
    {
        InitializeComponent();

        _game = new Game();
        _cells = new TextBlock[_game.Field.Height, _game.Field.Width];
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(100) // Обновление 10 раз в секунду
        };
        _timer.Tick += GameTimer_Tick;

        BuildBoard();     // Создание сетки клеток
        RenderBoard();    // Первичная отрисовка объектов
        UpdateHud();      // Обновление панели состояния
        _timer.Start();

        Loaded += (_, _) => Keyboard.Focus(this); // Возврат фокуса на окно после загрузки
    }

    // Создание сетки TextBlock-клеток по размерам игрового поля
    private void BuildBoard()
    {
        BoardGrid.Rows = _game.Field.Height;
        BoardGrid.Columns = _game.Field.Width;

        for (int y = 0; y < _game.Field.Height; y++)
        {
            for (int x = 0; x < _game.Field.Width; x++)
            {
                var cell = new TextBlock
                {
                    Text = " ",
                    FontFamily = new FontFamily("Consolas"), // Моноширинный шрифт для ровной сетки
                    FontSize = BoardCellFontSize,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Foreground = Brushes.LightGray,
                    Background = Brushes.Transparent
                };

                _cells[y, x] = cell;
                BoardGrid.Children.Add(cell);
            }
        }
    }

    // Обработчик тика таймера: обновление игры и перерисовка
    private void GameTimer_Tick(object? sender, EventArgs e)
    {
        if (_game.Status == GameStatus.Playing)
            _game.Update();

        RenderBoard();
        UpdateHud();

        // Остановка таймера при завершении игры
        if (_game.Status is GameStatus.Won or GameStatus.Lost)
            _timer.Stop();
    }

    // Полная перерисовка игрового поля: препятствия, база, танки, снаряды
    private void RenderBoard()
    {
        // Очистка всех клеток
        for (int y = 0; y < _game.Field.Height; y++)
        {
            for (int x = 0; x < _game.Field.Width; x++)
            {
                _cells[y, x].Text = " ";
                _cells[y, x].Foreground = Brushes.LightGray;
            }
        }

        // Отрисовка препятствий
        foreach (Obstacle obstacle in _game.Field.Obstacles)
        {
            if (obstacle.IsDestroyed || !_game.Field.IsInside(obstacle.X, obstacle.Y))
                continue;

            switch (obstacle.Type)
            {
                case "Brick":
                    DrawCell(obstacle.X, obstacle.Y, '#', Brushes.DarkOrange);
                    break;
                case "Steel":
                    DrawCell(obstacle.X, obstacle.Y, 'H', Brushes.LightSteelBlue);
                    break;
                case "Water":
                    DrawCell(obstacle.X, obstacle.Y, '~', Brushes.DeepSkyBlue);
                    break;
            }
        }

        // Отрисовка базы
        DrawCell(
            _game.Field.BaseX,
            _game.Field.BaseY,
            _game.BaseAlive ? 'B' : 'X',
            _game.BaseAlive ? Brushes.LimeGreen : Brushes.IndianRed);

        // Отрисовка танка игрока
        if (_game.Player.IsAlive)
        {
            DrawCell(
                _game.Player.X,
                _game.Player.Y,
                GetTankSymbol(_game.Player.Direction),
                Brushes.LawnGreen);
        }

        // Отрисовка танков противников
        foreach (Tank enemy in _game.Enemies)
        {
            if (enemy.IsAlive)
                DrawCell(enemy.X, enemy.Y, GetTankSymbol(enemy.Direction), Brushes.Tomato);
        }

        // Отрисовка снарядов
        foreach (Bullet bullet in _game.Bullets)
        {
            if (bullet.IsActive)
                DrawCell(bullet.X, bullet.Y, '*', Brushes.Gold);
        }
    }

    // Отрисовка символа в конкретной клетке поля
    private void DrawCell(int x, int y, char symbol, Brush color)
    {
        if (y < 0 || y >= _cells.GetLength(0) || x < 0 || x >= _cells.GetLength(1))
            return;

        _cells[y, x].Text = symbol.ToString();
        _cells[y, x].Foreground = color;
    }

    // Возврат символа танка в зависимости от направления
    private static char GetTankSymbol(Direction direction) => direction switch
    {
        Direction.Up => '^',
        Direction.Down => 'v',
        Direction.Left => '<',
        Direction.Right => '>',
        _ => '^'
    };

    // Обновление текстовых элементов HUD (счёт, жизни, здоровье, статус)
    private void UpdateHud()
    {
        ScoreText.Text = $"Счёт: {_game.Score}";
        LivesText.Text = $"Жизни: {_game.Lives}";
        HealthText.Text = $"Здоровье: {_game.Player.Health}/{_game.Player.MaxHealth}";
        EnemiesText.Text = $"Противники: {_game.EnemiesDestroyed}/{_game.TotalEnemies}";
        BaseText.Text = $"База: {(_game.BaseAlive ? "целая" : "уничтожена")}";
        GameStateText.Text = _game.Status switch
        {
            GameStatus.Playing => "Игра идёт",
            GameStatus.Paused => "Пауза",
            GameStatus.Won => "Победа!",
            GameStatus.Lost => "Поражение",
            _ => string.Empty
        };
    }

    // Обработчик кнопки «Новая игра»
    private void NewGame_Click(object sender, RoutedEventArgs e)
    {
        _game = new Game();
        MessageText.Text = "Новая игра";
        _timer.Start();
        RenderBoard();
        UpdateHud();
        FocusWindow();
    }

    // Обработчик кнопки «Пауза»
    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        TogglePause();
        FocusWindow();
    }

    // Обработчик кнопки «Сохранить»
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        SaveGame();
        FocusWindow();
    }

    // Обработчик кнопки «Загрузить»
    private void Load_Click(object sender, RoutedEventArgs e)
    {
        LoadGame();
        FocusWindow();
    }

    // Обработчик нажатий клавиш: движение, стрельба, пауза, сохранение/загрузка
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.W:
            case Key.Up:
                _game.MovePlayer(Direction.Up);
                break;
            case Key.S:
            case Key.Down:
                _game.MovePlayer(Direction.Down);
                break;
            case Key.A:
            case Key.Left:
                _game.MovePlayer(Direction.Left);
                break;
            case Key.D:
            case Key.Right:
                _game.MovePlayer(Direction.Right);
                break;
            case Key.Space:
                _game.Shoot(_game.Player);
                break;
            case Key.P:
            case Key.Escape:
                TogglePause();
                break;
            case Key.F5:
                SaveGame();
                break;
            case Key.F9:
                LoadGame();
                break;
            default:
                return;
        }

        e.Handled = true; // Предотвращение дальнейшей обработки клавиши
        RenderBoard();
        UpdateHud();
    }

    // Переключение статуса игры между Playing и Paused
    private void TogglePause()
    {
        if (_game.Status == GameStatus.Playing)
            _game.Status = GameStatus.Paused;
        else if (_game.Status == GameStatus.Paused)
            _game.Status = GameStatus.Playing;

        UpdateHud();
    }

    // Сохранение состояния игры в JSON-файл
    private void SaveGame()
    {
        MessageText.Text = GameSerializer.Save(_game)
            ? "Игра сохранена"
            : "Не удалось сохранить игру";
    }

    // Загрузка состояния игры из JSON-файла
    private void LoadGame()
    {
        Game? loadedGame = GameSerializer.Load();
        if (loadedGame == null)
        {
            MessageText.Text = "Сохранение не найдено или повреждено";
            return;
        }

        _game = loadedGame;
        _timer.Start();
        MessageText.Text = "Игра загружена";
        RenderBoard();
        UpdateHud();
    }

    // Возврат фокуса на окно для корректного захвата клавиатуры
    private void FocusWindow()
    {
        Focus();
        Keyboard.Focus(this);
    }
}