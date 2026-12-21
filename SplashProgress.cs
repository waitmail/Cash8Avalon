using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Cash8Avalon
{
    /// <summary>
    /// Настройки окна-заставки SplashProgress.
    /// </summary>
    public sealed class SplashProgressOptions
    {
        /// <summary>Заголовок окна (виден в панели задач). Также используется как крупный текст внутри окна, если не задан HeaderText.</summary>
        public string Title { get; set; } = "";

        /// <summary>Отдельный крупный текст внутри окна (если отличается от Title, как у окна "Завершение работы...").</summary>
        public string? HeaderText { get; set; }

        /// <summary>Первое сообщение о том, что происходит.</summary>
        public string InitialMessage { get; set; } = "";

        /// <summary>Акцентный цвет таймера, прогресс-бара и точек ("#RRGGBB").</summary>
        public string AccentHex { get; set; } = "#2196F3";

        /// <summary>Фоновый цвет дорожки прогресс-бара ("#RRGGBB").</summary>
        public string AccentBackgroundHex { get; set; } = "#E3F2FD";

        /// <summary>Рамки окна. None — стартовые заставки с тенью, BorderOnly — как у окна завершения работы.</summary>
        //public SystemDecorations Decorations { get; set; } = SystemDecorations.None;
        public WindowDecorations Decorations { get; set; } = WindowDecorations.None;

        /// <summary>Рисовать белую подложку с синей рамкой и тенью (стиль стартовых заставок).</summary>
        public bool ShowShadow { get; set; } = true;

        /// <summary>После завершения работы писать "Готово" в строку таймера и останавливать анимацию.</summary>
        public bool ShowDoneState { get; set; } = true;

        /// <summary>Сколько миллисекунд держать окно после завершения работы, чтобы прочитать результат (0 — не держать).</summary>
        public int ResultHoldMs { get; set; } = 2000;
    }

    /// <summary>
    /// Переиспользуемое окно-заставка: заголовок, сообщение, таймер, индикатор и анимация точек.
    /// Раньше этот UI был скопирован три раза в MainWindow (проверка обновлений,
    /// синхронизация пользователей, окно завершения работы) — теперь он описан здесь один раз.
    /// </summary>
    public sealed class SplashProgress : IDisposable
    {
        /// <summary>
        /// Векторная геометрия иконки-секундомера (Material Icons "timer", viewBox 24x24).
        /// Рисуется через Path и не зависит от установленных шрифтов:
        /// эмодзи U+23F1 отсутствует в DejaVu/Noto на Linux и отображалось квадратиком.
        /// </summary>
        private const string TimerIconGeometry =
            "M15 1H9v2h6V1zm-2 13h-2V8h2v6zm6.03-6.61l1.42-1.42c-.43-.51-.9-.99-1.41-1.41l-1.42 1.42C16.07 4.74 14.12 4 12 4c-4.97 0-9 4.03-9 9s4.02 9 9 9 9-4.03 9-9c0-2.12-.74-4.07-1.97-5.61zM12 20c-3.87 0-7-3.13-7-7s3.13-7 7-7 7 3.13 7 7-3.13 7-7 7z";

        private readonly SplashProgressOptions _options;
        private readonly Window _window;
        private readonly TextBlock _messageText;
        private readonly Path _timerIcon;
        private readonly TextBlock _timerText;
        private readonly ProgressBar _progressBar;
        private readonly StackPanel _dotsPanel;
        private readonly Stopwatch _stopwatch;
        private readonly DispatcherTimer _uiTimer;
        private int _dotAnimationStep;

        /// <summary>Внутреннее окно — нужно, например, чтобы исключить заставку из перечисления окон при закрытии приложения.</summary>
        public Window Window => _window;

        public SplashProgress(SplashProgressOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));

            _window = new Window
            {
                Title = _options.Title,
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                CanResize = false,
                SystemDecorations = _options.Decorations,
                Topmost = true
            };
            if (_options.ShowShadow)
            {
                _window.Background = null; // фон дает белая подложка с тенью
            }

            var accentBrush = new SolidColorBrush(Color.Parse(_options.AccentHex));

            _messageText = new TextBlock
            {
                Text = _options.InitialMessage,
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 400
            };

            // Иконка-секундомер: векторный Path вместо эмодзи U+23F1,
            // которого нет в шрифтах Linux (там он отображался квадратиком)
            _timerIcon = new Path
            {
                Data = Geometry.Parse(TimerIconGeometry),
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform,
                Fill = accentBrush,
                VerticalAlignment = VerticalAlignment.Center
            };

            _timerText = new TextBlock
            {
                Text = "0 сек",
                FontSize = 16,
                FontWeight = FontWeight.Bold,
                Foreground = accentBrush,
                VerticalAlignment = VerticalAlignment.Center
            };

            // Строка таймера: иконка + текст в одной горизонтальной панели
            var timerPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 6,
                Margin = new Thickness(0, 5, 0, 5)
            };
            timerPanel.Children.Add(_timerIcon);
            timerPanel.Children.Add(_timerText);

            _progressBar = new ProgressBar
            {
                Width = 300,
                Height = 8,
                IsIndeterminate = true,
                Foreground = accentBrush,
                Background = new SolidColorBrush(Color.Parse(_options.AccentBackgroundHex)),
                Margin = new Thickness(0, 5, 0, 5),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            _dotsPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 5 };
            for (int i = 0; i < 3; i++)
            {
                _dotsPanel.Children.Add(new Border
                {
                    Width = 8,
                    Height = 8,
                    CornerRadius = new CornerRadius(4),
                    Background = accentBrush,
                    Opacity = 0.3
                });
            }

            var contentPanel = new StackPanel { Margin = new Thickness(30), Spacing = 15, HorizontalAlignment = HorizontalAlignment.Center };
            contentPanel.Children.Add(new TextBlock { Text = _options.HeaderText ?? _options.Title, FontSize = 18, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center });
            contentPanel.Children.Add(_messageText);
            contentPanel.Children.Add(timerPanel);
            contentPanel.Children.Add(_progressBar);
            contentPanel.Children.Add(_dotsPanel);

            if (_options.ShowShadow)
            {
                // СВЯЗЫВАЕМ ВСЁ ВМЕСТЕ: панель → рамка с тенью → окно
                var shadowWrapper = new Border
                {
                    Background = Brushes.White,
                    Margin = new Thickness(8),
                    CornerRadius = new CornerRadius(4),
                    BoxShadow = new BoxShadows(new BoxShadow { Blur = 25.0, OffsetY = 5.0, Spread = 0, Color = Color.FromArgb(150, 33, 150, 243) }),
                    BorderBrush = new SolidColorBrush(Color.Parse("#2196F3")),
                    BorderThickness = new Thickness(1)
                };
                shadowWrapper.Child = contentPanel;
                _window.Content = shadowWrapper;
            }
            else
            {
                _window.Content = contentPanel;
            }

            _stopwatch = Stopwatch.StartNew();
            _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _uiTimer.Tick += UiTimer_Tick;
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            if (_stopwatch.IsRunning)
            {
                var elapsed = _stopwatch.Elapsed;
                _timerText.Text = $"{elapsed.Seconds}.{elapsed.Milliseconds / 100} сек";
                _dotAnimationStep++;
                for (int i = 0; i < _dotsPanel.Children.Count; i++)
                {
                    if (_dotsPanel.Children[i] is Border dot)
                    {
                        double opacity = 0.3 + 0.7 * Math.Sin(_dotAnimationStep * 0.1 + i * 2);
                        dot.Opacity = Math.Max(0.2, Math.Min(1.0, opacity));
                    }
                }
            }
        }

        // Хелпер для привязки жизненного цикла (чтобы фантомы не висели в панели задач)
        private static void SetWindowOwner(Window target, Window owner)
        {
            typeof(WindowBase).GetProperty(nameof(WindowBase.Owner))?.SetValue(target, owner);
        }

        /// <summary>Показывает заставку и запускает анимацию. owner — окно-владелец (можно null).</summary>
        public void Show(Window? owner)
        {
            if (owner != null) SetWindowOwner(_window, owner);
            _window.Show();
            _uiTimer.Start();
        }

        /// <summary>IProgress для обновления текста сообщения (например, из PerformUnloadAsync).</summary>
        public IProgress<string> CreateProgress()
        {
            return new Progress<string>(message => _messageText.Text = message);
        }

        /// <summary>Обновляет текст сообщения. colorHex — необязательный цвет текста (например, "#D32F2F").</summary>
        public void SetMessage(string message, string? colorHex = null)
        {
            _messageText.Text = message;
            if (colorHex != null)
            {
                _messageText.Foreground = new SolidColorBrush(Color.Parse(colorHex));
            }
        }

        /// <summary>Переводит заставку в состояние "Готово": останавливает индикатор, таймер и анимацию.</summary>
        public void ShowDone()
        {
            _progressBar.IsIndeterminate = false;
            _timerText.Text = "Готово";
            // _timerIcon.IsVisible = false; // раскомментируйте, если иконка рядом с "Готово" не нужна
            _uiTimer.Stop();
            _stopwatch.Stop();
        }

        /// <summary>Закрывает заставку (если она ещё видна), останавливая её таймер и анимацию.</summary>
        public void CloseSplash()
        {
            _uiTimer.Stop();
            _stopwatch.Stop();
            if (_window.IsVisible) _window.Close();
        }

        public void Dispose()
        {
            _uiTimer.Stop();
        }

        /// <summary>
        /// Показывает заставку, выполняет work (получая управление заставкой) и закрывает её.
        /// После завершения work показывает "Готово" (если включено) и держит окно ResultHoldMs миллисекунд,
        /// затем пауза 150 мс на обновление панели задач — как в исходных блоках MainWindow.
        /// </summary>
        public static async Task<T> RunAsync<T>(Window? owner, SplashProgressOptions options, Func<SplashProgress, Task<T>> work)
        {
            var splash = new SplashProgress(options);
            splash.Show(owner);
            try
            {
                T result = await work(splash);
                if (options.ShowDoneState) splash.ShowDone();
                if (options.ResultHoldMs > 0) await Task.Delay(options.ResultHoldMs); // Даем прочитать результат
                return result;
            }
            finally
            {
                splash.CloseSplash();
                if (options.ResultHoldMs > 0) await Task.Delay(150); // Даем панели задач Windows обновиться
            }
        }
    }
}