using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Cash8Avalon
{
    /// <summary>
    /// Новогоднее украшение: ёлка в углу + падающий снег.
    ///
    /// Ёлка задана в XAML через Viewbox (размер меняется двумя числами
    /// там же), контрол сообщает наружу свой настоящий размер — шапка
    /// списка вырастает ровно до высоты ёлки.
    ///
    /// Снег: снежинки создаются в code-behind и падают по ВСЕМУ окну, а
    /// не только по шапке — высоту и ширину области падения берём у
    /// визуального корня (окна) и обновляем при изменении его размеров.
    /// Чтобы таблицу и нижнюю панель не закрашивало поверх снега (снег живёт
    /// в шапке, а TableBorder рисуется позже), сам Canvas со снегом при
    /// подключении переносится в OverlayLayer окна — верхний слой, где
    /// Avalonia рисует попапы и адорнеры. Там снег гарантированно выше
    /// ЛЮБОГО содержимого окна, и ни один ZIndex на это повлиять не может.
    /// При отключении контрола Canvas возвращается на место, при повторном
    /// подключении переносится снова.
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
    /// Сезон: с 1 декабря по 14 января включительно.
    /// Для проверки в любое другое время: NewYearDecor.ForceShow = true.
    /// Диагностика: в консоль пишутся строки с префиксом "[NewYearDecor]".
    /// </summary>
    public partial class NewYearDecor : UserControl
    {
        /// <summary>true — показывать украшение в любое время года (для теста).</summary>
        public static bool ForceShow = false;

        private const double TimerIntervalMs = 33; // ~30 кадров в секунду
        private const int MinFlakes = 10;
        private const int MaxFlakes = 26;

        private static readonly Random Rng = new Random();
        //private static readonly IBrush SnowBrush = new SolidColorBrush(Color.FromRgb(0xC9, 0xDC, 0xEE));
        private static readonly IBrush SnowBrush = new SolidColorBrush(Color.FromRgb(0x8F, 0xB8, 0xDE));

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
        private bool _startLogged;
        private int _tick;
        private double _elapsedSec;

        private Canvas _snow;
        private Panel _snowHost;       // где Canvas жил изначально (внутри контрола)
        private OverlayLayer _overlay; // верхний слой окна, куда переносится снег
        private Panel _treeHost;
        private string _treeCorner = "BottomRight";

        // ===== область падения снега по всему окну =====
        // Визуальный корень (окно): от него берём размеры области падения
        // и следим за изменением размеров окна
        private Visual _visualRoot;

        // Область падения снега в координатах SnowCanvas:
        // от левого края контрола до правого края окна (по X),
        // от верха шапки до низа окна (по Y)
        private double _fallW;
        private double _fallH;

        public NewYearDecor()
        {
            InitializeComponent();

            _snow = this.FindControl<Canvas>("SnowCanvas");
            _treeHost = this.FindControl<Panel>("TreeHost");

            AttachedToVisualTree += (s, e) => OnAttached();
            DetachedFromVisualTree += (s, e) => OnDetached();

            if (!IsSeasonNow())
            {
                // Вне сезона не рисуем ничего и не тратим ни такта процессора
                IsVisible = false;
                Console.WriteLine("[NewYearDecor] вне сезона (сейчас " +
                    DateTime.Now.ToString("dd.MM.yyyy") + ") — украшение скрыто. " +
                    "Для теста: NewYearDecor.ForceShow = true");
            }
        }

        /// <summary>Сезон украшений: с 1 декабря по 14 января включительно.</summary>
        public static bool IsSeasonNow()
        {
            if (ForceShow) return true;
            var now = DateTime.Now;
            return (now.Month == 12) || (now.Month == 1 && now.Day <= 14);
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
            Console.WriteLine("[NewYearDecor] пауза (открыт чек)");
        }

        /// <summary>Возобновить снег после Pause().</summary>
        public void Resume()
        {
            _paused = false;
            StartTimerIfAllowed();
            Console.WriteLine("[NewYearDecor] продолжаем (чек закрыт)");
        }

        // ================= внутренняя кухня =================

        private void OnAttached()
        {
            if (!IsSeasonNow()) return;

            // Поднимаем себя поверх соседей на случай, если контрол добавили
            // не последним элементом корневого Grid
            this.SetValue(Panel.ZIndexProperty, 100);

            // Визуальный корень (обычно окно): от него зависит область
            // падения снега. Следим за его размерами (первая раскладка,
            // изменение размера окна).
            _visualRoot = FindVisualRoot();
            if (_visualRoot != null)
            {
                // Отписка перед подпиской: OnAttached может сработать не один раз
                _visualRoot.PropertyChanged -= OnRootBoundsChanged;
                _visualRoot.PropertyChanged += OnRootBoundsChanged;
            }
            MoveSnowToOverlay();
            ComputeFallArea();

            Console.WriteLine("[NewYearDecor] прикреплён к дереву: размер " +
                Bounds.Width.ToString("F0") + "x" + Bounds.Height.ToString("F0") +
                ", окно " + (_visualRoot == null ? "?" :
                    _visualRoot.Bounds.Width.ToString("F0") + "x" +
                    _visualRoot.Bounds.Height.ToString("F0")) +
                ", область снега " + _fallW.ToString("F0") + "x" + _fallH.ToString("F0") +
                ", видимый=" + IsVisible);

            if (!_snowBuilt && _snow != null)
            {
                // ждём первой раскладки, чтобы знать реальные размеры
                // (подписка идемпотентна: OnAttached может сработать дважды)
                _snow.LayoutUpdated -= OnSnowLayout;
                _snow.LayoutUpdated += OnSnowLayout;
            }
            StartTimerIfAllowed();
        }

        private void OnDetached()
        {
            RestoreSnowFromOverlay();
            if (_visualRoot != null)
            {
                _visualRoot.PropertyChanged -= OnRootBoundsChanged;
            }
            if (_timer != null) _timer.Stop();
        }

        /// <summary>Визуальный корень (обычно окно) — подъёмом по родителям.</summary>
        private Visual FindVisualRoot()
        {
            var v = (Visual)this;
            while (true)
            {
                var p = v.GetVisualParent();
                if (p == null) break;
                v = p;
            }
            return v;
        }

        /// <summary>
        /// Область падения снега в координатах SnowCanvas: путь от снега до
        /// корня по Bounds.Position даёт смещение контрола внутри окна, поэтому
        /// снегу доступно всё, что ниже и правее: (размер окна − смещение).
        /// </summary>
        private void ComputeFallArea()
        {
            if (_visualRoot == null || _snow == null)
            {
                return;
            }
            double dx = 0, dy = 0;
            var v = (Visual)_snow;
            while (v != null && !ReferenceEquals(v, _visualRoot))
            {
                dx += v.Bounds.Position.X;
                dy += v.Bounds.Position.Y;
                v = v.GetVisualParent();
            }
            if (v == null || !ReferenceEquals(v, _visualRoot))
            {
                return; // снег ещё не в одном дереве с корнем
            }
            var rootSize = _visualRoot.Bounds.Size;
            _fallW = Math.Max(0, rootSize.Width - dx);
            _fallH = Math.Max(0, rootSize.Height - dy);
        }

        /// <summary>Окно изменило размер — пересчитать область падения снега.</summary>
        private void OnRootBoundsChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.BoundsProperty)
            {
                ComputeFallArea();
            }
        }

        /// <summary>
        /// Переносит Canvas со снегом в OverlayLayer окна — верхний слой, где
        /// Avalonia рисует всплывающие элементы (попапы, адорнеры). Дети этого
        /// слоя рисуются ПОВЕРХ всего содержимого окна по построению, поэтому
        /// никакая таблица, чей белый фон красится позже шапки, снег не закроет.
        /// Если верхний слой недоступен, снег остаётся внутри контрола
        /// (прежнее поведение).
        /// </summary>
        private void MoveSnowToOverlay()
        {
            if (_snow == null) return;
            if (_snow.Parent is OverlayLayer)
            {
                return; // уже перенесён (OnAttached может сработать не один раз)
            }

            var overlay = OverlayLayer.GetOverlayLayer(this);
            if (overlay == null)
            {
                Console.WriteLine("[NewYearDecor] OverlayLayer не найден — " +
                    "снег остаётся в шапке (может перекрываться таблицей)");
                return;
            }

            _snowHost = _snow.Parent as Panel;
            if (_snowHost == null) return;

            // Отписка перед подпиской: OnAttached может сработать не один раз
            overlay.PropertyChanged -= OnOverlayBoundsChanged;
            overlay.PropertyChanged += OnOverlayBoundsChanged;

            _snowHost.Children.Remove(_snow);
            _snow.IsHitTestVisible = false; // в слое свойство контрола не наследуется!
            _snow.ClipToBounds = false;
            // Canvas внутри OverlayLayer сам не растягивается — задаём размер явно
            _snow.Width = overlay.Bounds.Width;
            _snow.Height = overlay.Bounds.Height;
            overlay.Children.Add(_snow);
            _overlay = overlay;

            Console.WriteLine("[NewYearDecor] снег перенесён в OverlayLayer: " +
                overlay.Bounds.Width.ToString("F0") + "x" + overlay.Bounds.Height.ToString("F0"));
        }

        /// <summary>Верхний слой изменил размер (ресайз окна) — подогнать Canvas.</summary>
        private void OnOverlayBoundsChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Visual.BoundsProperty && _snow != null && _overlay != null)
            {
                _snow.Width = _overlay.Bounds.Width;
                _snow.Height = _overlay.Bounds.Height;
            }
        }

        /// <summary>Возвращает Canvas со снегом внутрь контрола (при откреплении).</summary>
        private void RestoreSnowFromOverlay()
        {
            if (_snow == null || _snowHost == null || _overlay == null) return;
            if (!ReferenceEquals(_snow.Parent, _overlay)) return;

            _overlay.PropertyChanged -= OnOverlayBoundsChanged;
            _overlay.Children.Remove(_snow);
            _snowHost.Children.Add(_snow);
            _snow.Width = double.NaN; // вернуть авторазмер
            _snow.Height = double.NaN;
            _overlay = null;

            Console.WriteLine("[NewYearDecor] снег возвращён из OverlayLayer в контрол");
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
            // Контрол лежит в шапке: ширина — почти вся шапка, высота —
            // высота ёлки. Ждём, пока хотя бы это разложится.
            if (b.Width < 60 || b.Height < 20) return;

            _snow.LayoutUpdated -= OnSnowLayout;
            // Снежинки живут по всей высоте окна, а не только в шапке
            double w = _fallW > 0 ? _fallW : b.Width;
            double h = _fallH > 40 ? _fallH : b.Height;
            BuildSnow(w, h);
        }

        private void StartTimerIfAllowed()
        {
            if (_paused || !IsSeasonNow()) return;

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
            Console.WriteLine("[NewYearDecor] снег создан: " + count +
                " снежинок на области " + w.ToString("F0") + "x" + h.ToString("F0"));
        }

        private Flake CreateFlake(double w, double h)
        {
            //double size = 3.0 + Rng.NextDouble() * 5.0; // 3..8 px
            double size = 5.0 + Rng.NextDouble() * 7.0; // 5..12 px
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

            // Размеры области падения: окно может изменить размер в любой
            // момент, значения в _fallW/_fallH обновляются по Bounds корня
            double w = _fallW > 0 ? _fallW : _snow.Bounds.Width;
            double h = _fallH > 0 ? _fallH : _snow.Bounds.Height;
            if (w < 60 || h < 60) return;

            double dt = TimerIntervalMs / 1000.0;
            _elapsedSec += dt;
            _tick++;

            if (!_startLogged)
            {
                _startLogged = true;
                Console.WriteLine("[NewYearDecor] снег запущен (тик " +
                    TimerIntervalMs.ToString("F0") + " мс, Background priority)");
            }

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
