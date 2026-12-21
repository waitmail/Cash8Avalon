using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Cash8Avalon
{
    /// <summary>
    /// Новогоднее украшение: ёлка в углу + падающий снег.
    ///
    /// Нагрузка минимальна:
    ///  - 10..26 маленьких Ellipse (снежинки), один DispatcherTimer ~30 кадров/с
    ///    с приоритетом Background (уступает вводу и основной логике окна);
    ///  - один тик — несколько десятков арифметических операций и присвоений
    ///    координат, это на порядки меньше любой перерисовки списка;
    ///  - таймер останавливается: пока открыт чек (Pause/Resume из Cash_checks),
    ///    когда контрол откреплён от дерева или окно закрыто; вне сезона
    ///    анимация вообще не запускается.
    ///
    /// Сезон по умолчанию: с 15 декабря по 14 января включительно.
    /// Для проверки вне сезона: NewYearDecor.ForceShow = true.
    /// </summary>
    public partial class NewYearDecor : UserControl
    {
        /// <summary>true — показывать украшение в любое время года (для теста).</summary>
        public static bool ForceShow = false;

        private const double TimerIntervalMs = 33; // ~30 кадров в секунду
        private const int MinFlakes = 10;
        private const int MaxFlakes = 26;

        private static readonly Random Rng = new Random();
        private static readonly IBrush SnowBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xDC, 0xEE));

        private sealed class Flake
        {
            public Ellipse El;
            public double BaseX;
            public double Y;
            public double Speed;     // пикселей в секунду
            public double Size;
            public double SwayAmp;   // размах покачивания по X
            public double SwayPhase;
            public double SwaySpeed; // радиан в секунду
        }

        private sealed class Bulb
        {
            public Ellipse El;
            public double Phase;
            public double Speed;
        }

        private readonly List<Flake> _flakes = new List<Flake>();
        private readonly List<Bulb> _bulbs = new List<Bulb>();
        private DispatcherTimer _timer;
        private bool _snowBuilt;
        private bool _paused;
        private int _tick;
        private double _elapsedSec;

        private Canvas _snow;
        private Panel _treeHost;
        private string _treeCorner = "BottomRight";

        public NewYearDecor()
        {
            InitializeComponent();

            _snow = this.FindControl<Canvas>("SnowCanvas");
            _treeHost = this.FindControl<Panel>("TreeHost");

            AttachedToVisualTree += (s, e) => OnAttached();
            DetachedFromVisualTree += (s, e) => OnDetached();

            if (!IsSeason())
            {
                // Вне сезона не рисуем ничего и не тратим ни такта процессора
                IsVisible = false;
            }
        }

        /// <summary>Угол для ёлки: BottomRight | BottomLeft | TopRight | TopLeft.</summary>
        public string TreeCorner
        {
            get { return _treeCorner; }
            set
            {
                _treeCorner = string.IsNullOrEmpty(value) ? "BottomRight" : value;
                ApplyTreeCorner();
            }
        }

        /// <summary>Остановить снег (например, пока открыт чек). Контрол остаётся видимым.</summary>
        public void Pause()
        {
            _paused = true;
            if (_timer != null) _timer.Stop();
        }

        /// <summary>Возобновить снег после Pause().</summary>
        public void Resume()
        {
            _paused = false;
            StartTimerIfAllowed();
        }

        // ================= внутренняя кухня =================

        private void OnAttached()
        {
            if (!IsSeason()) return;

            if (!_snowBuilt && _snow != null)
            {
                // ждём первой раскладки, чтобы знать реальные размеры окна
                _snow.LayoutUpdated += OnSnowLayout;
            }
            StartTimerIfAllowed();
        }

        private void OnDetached()
        {
            if (_timer != null) _timer.Stop();
        }

        private void OnSnowLayout(object sender, EventArgs e)
        {
            if (_snow == null)
            {
                return;
            }
            if (_snowBuilt)
            {
                _snow.LayoutUpdated -= OnSnowLayout;
                return;
            }
            var b = _snow.Bounds;
            if (b.Width < 60 || b.Height < 60) return; // ещё не разложено

            _snow.LayoutUpdated -= OnSnowLayout;
            BuildSnow(b.Width, b.Height);
        }

        private void StartTimerIfAllowed()
        {
            if (_paused || !IsSeason()) return;

            if (_timer == null)
            {
                _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TimerIntervalMs) };
                _timer.Tick += OnTick;
            }
            _timer.Start();
        }

        private void BuildSnow(double w, double h)
        {
            if (_snowBuilt || _snow == null) return;
            _snowBuilt = true;

            // Количество снежинок зависит от площади окна: маленькому окну хватает 10
            int count = ClampInt((int)(w * h / 45000.0) + 6, MinFlakes, MaxFlakes);
            for (int i = 0; i < count; i++)
            {
                _flakes.Add(CreateFlake(w, h));
            }
        }

        private Flake CreateFlake(double w, double h)
        {
            double size = 3.0 + Rng.NextDouble() * 5.0; // 3..8 px
            var el = new Ellipse
            {
                Width = size,
                Height = size,
                // Голубоватые и белые снежинки — видно и на белом фоне, и на тёмном
                Fill = Rng.NextDouble() < 0.6 ? SnowBrush : Brushes.White,
                Opacity = 0.55 + Rng.NextDouble() * 0.30
            };
            var tr = new TranslateTransform();
            el.RenderTransform = tr;
            _snow.Children.Add(el);

            return new Flake
            {
                El = el,
                BaseX = 4 + Rng.NextDouble() * Math.Max(8, w - 8),
                Y = Rng.NextDouble() * h,            // стартуем вразброс, без "хорового" старта
                Speed = 22 + Rng.NextDouble() * 55,  // 22..77 px/с — медленное спокойное падение
                Size = size,
                SwayAmp = 6 + Rng.NextDouble() * 14,
                SwayPhase = Rng.NextDouble() * Math.PI * 2,
                SwaySpeed = 0.4 + Rng.NextDouble() * 1.0
            };
        }

        private void CollectBulbs()
        {
            _bulbs.Clear();
            foreach (var el in this.GetVisualDescendants().OfType<Ellipse>().Where(x => x.Classes.Contains("bulb")))
            {
                _bulbs.Add(new Bulb
                {
                    El = el,
                    Phase = Rng.NextDouble() * Math.PI * 2,
                    Speed = 1.4 + Rng.NextDouble() * 1.6
                });
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_paused || _snow == null || _flakes.Count == 0 || !IsVisible) return;

            var b = _snow.Bounds;
            double w = b.Width;
            double h = b.Height;
            if (w < 60 || h < 60) return;

            double dt = TimerIntervalMs / 1000.0;
            _elapsedSec += dt;
            _tick++;

            double hLimit = h + 10;
            for (int i = 0; i < _flakes.Count; i++)
            {
                var f = _flakes[i];
                f.Y += f.Speed * dt;
                if (f.Y > hLimit)
                {
                    f.Y = -f.Size - 2;
                    f.BaseX = 4 + Rng.NextDouble() * Math.Max(8, w - 8);
                }
                f.SwayPhase += f.SwaySpeed * dt;
                double x = f.BaseX + Math.Sin(f.SwayPhase) * f.SwayAmp;
                if (x < 0) x = 0;
                else if (x > w - f.Size) x = w - f.Size;

                var tr = f.El.RenderTransform as TranslateTransform;
                if (tr != null)
                {
                    tr.X = x;
                    tr.Y = f.Y;
                }
            }

            // Мерцание гирлянды — через один тик, чтобы лишний раз не трогать
            if ((_tick & 1) == 0)
            {
                if (_bulbs.Count == 0) CollectBulbs();
                double t = _elapsedSec;
                for (int i = 0; i < _bulbs.Count; i++)
                {
                    var bl = _bulbs[i];
                    bl.El.Opacity = Clamp(0.78 + 0.22 * Math.Sin(t * bl.Speed + bl.Phase), 0.35, 1.0);
                }
            }
        }

        private void ApplyTreeCorner()
        {
            if (_treeHost == null) return;

            switch (_treeCorner)
            {
                case "TopLeft":
                    _treeHost.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
                    _treeHost.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
                    _treeHost.Margin = new Thickness(12, 8, 0, 0);
                    break;
                case "TopRight":
                    _treeHost.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
                    _treeHost.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
                    _treeHost.Margin = new Thickness(0, 8, 12, 0);
                    break;
                case "BottomLeft":
                    _treeHost.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
                    _treeHost.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom;
                    _treeHost.Margin = new Thickness(12, 0, 0, 8);
                    break;
                default: // BottomRight
                    _treeHost.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
                    _treeHost.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom;
                    _treeHost.Margin = new Thickness(0, 0, 12, 8);
                    break;
            }
        }

        private static bool IsSeason()
        {
            if (ForceShow) return true;
            var now = DateTime.Now;
            return (now.Month == 12 && now.Day >= 15) || (now.Month == 1 && now.Day <= 14);
        }

        private static double Clamp(double v, double lo, double hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
