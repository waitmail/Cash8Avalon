using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.OpenGL;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Cash8Avalon
{
    public class CheckItem
    {
        public decimal ItsDeleted { get; set; }
        public DateTime DateTimeWrite { get; set; }
        public string ClientName { get; set; } = string.Empty;
        public decimal Cash { get; set; }
        public decimal Remainder { get; set; }
        public string Comment { get; set; } = string.Empty;
        public string CheckType { get; set; } = string.Empty;
        public string DocumentNumber { get; set; } = string.Empty;
        public bool ItsPrint { get; set; }
        public bool ItsPrintP { get; set; }
        public bool Extra { get; set; }

        // ==== Интернет-заказ ====
        public OrderState OrderState { get; set; } = OrderState.NotOrder;
        public long OrderId { get; set; } = 0;
    }

    public partial class Cash_checks : UserControl
    {

        // ✅ Защита от повторного Insert (кулдаун от МОМЕНТА НАЖАТИЯ)
        private bool _isProcessingInsert = false;
        private DateTime _insertBlockedUntil = DateTime.MinValue;
        private const int InsertCooldownSeconds = 2; // окно защиты от двойного нажатия, сек

        // СОБЫТИЕ ДЛЯ ЗАКРЫТИЯ
        public event EventHandler RequestClose;

        // Элементы управления таблицей
        private ScrollViewer _scrollViewer;
        private Grid _tableGrid;
        private List<CheckItem> _checkItems = new List<CheckItem>();
        private int _currentRow = 0;
        private int _selectedRowIndex = -1;
        private Border _selectedRowBorder;
        private TextBox _txtBSelectedComment;

        // ДЛЯ ТАЙМЕРА И СТАТУСА
        private System.Timers.Timer _statusTimer;
        private DateTime _timerExecute = DateTime.Now;
        private TextBox _txtStatusBox; // Ссылка на TextBox со статусом

        private NewYearDecor _nyDecor; // Новогоднее украшение (ёлка + снег) в списке чеков

        /// <summary>
        /// Новогоднее украшение списка (ёлка + снег). Работает, только если в
        /// Cash_checks.axaml добавлен контрол NewYearDecor с x:Name="NyDecor";
        /// если контрола нет, вернёт null и все вызовы ниже безопасно ничего не сделают.
        /// </summary>
        private NewYearDecor NyDecor
        {
            get
            {
                if (_nyDecor == null)
                {
                    _nyDecor = this.FindControl<NewYearDecor>("NyDecor");
                }
                return _nyDecor;
            }
        }

        /// <summary>
        /// Автоматическое добавление новогоднего украшения (ёлка + снег),
        /// если оно не добавлено в разметку Cash_checks.axaml.
        /// Добавляется в корневую панель поверх всего содержимого (ZIndex=100).
        /// </summary>
        private void TryAttachNewYearDecor()
        {
            try
            {
                var existing = this.FindControl<NewYearDecor>("NyDecor");
                if (existing != null)
                {
                    _nyDecor = existing;
                    Console.WriteLine("[NewYearDecor] украшение уже есть в разметке (x:Name=NyDecor)");
                    return;
                }

                Panel rootPanel = Content as Panel;
                if (rootPanel == null && Content is Border borderRoot)
                {
                    rootPanel = borderRoot.Child as Panel;
                }
                if (rootPanel == null && Content is ScrollViewer scrollRoot)
                {
                    rootPanel = scrollRoot.Content as Panel;
                }

                if (rootPanel == null)
                {
                    Console.WriteLine("[NewYearDecor] корневая панель не найдена (Content=" +
                        (Content == null ? "null" : Content.GetType().Name) +
                        "). Добавьте в разметку: <decor:NewYearDecor x:Name=\"NyDecor\"/>");
                    return;
                }

                // Защита от двойного добавления (тег без x:Name или с другим именем)
                foreach (var child in rootPanel.Children)
                {
                    if (child is NewYearDecor already)
                    {
                        _nyDecor = already;
                        already.SetValue(Panel.ZIndexProperty, 100);
                        Console.WriteLine("[NewYearDecor] найден среди детей " + rootPanel.GetType().Name);
                        return;
                    }
                }

                var decor = new NewYearDecor();
                rootPanel.Children.Add(decor);
                decor.SetValue(Panel.ZIndexProperty, 100);
                _nyDecor = decor;
                Console.WriteLine("[NewYearDecor] добавлен кодом в " + rootPanel.GetType().Name +
                    "; сезон=" + NewYearDecor.IsSeasonNow());
            }
            catch (Exception ex)
            {
                Console.WriteLine("[NewYearDecor] ошибка автоматического добавления: " + ex.Message);
            }
        }


        // Константы для цветов
        private static readonly IBrush SELECTED_ROW_BACKGROUND = Brushes.LightSkyBlue;
        private static readonly IBrush SELECTED_ROW_BORDER = Brushes.DodgerBlue;
        private static readonly IBrush EVEN_ROW_BACKGROUND = Brushes.White;
        private static readonly IBrush ODD_ROW_BACKGROUND = Brushes.AliceBlue;

        private bool newDocument = false;

        private DateTime _currentDate = DateTime.Today;
        private TextBox _txtSelectedDate = null;
        private Grid _headerGrid; // <-- ДОБАВИТЬ ЭТО

        private bool _isDisposed = false;

        // Добавить в поля класса:
        private TranslateTransform _headerScrollTransform;
        private bool _isUpdatingHeader = false; // для дополнительной защиты

        // ✅ Ссылка на таймер фокуса, чтобы его можно было остановить
        private DispatcherTimer _focusTimer;

        // Поля для хранения обработчиков (чтобы отписаться)
        private EventHandler<SizeChangedEventArgs> _scrollSizeChangedHandler;
        private EventHandler<ScrollChangedEventArgs> _scrollChangedHandler;

        // === КОНСТАНТЫ МАСШТАБИРОВАНИЯ ===
        private const double BaseFontSize = 18.0;      // <-- БАЗОВЫЙ РАЗМЕР ШРИФТА. Меняйте здесь!
        private const double BaseDesignWidth = 1920.0; // Эталонная ширина окна
        private const double MaxFontSize = 50.0;       // Максимальный размер (было 24, увеличил)
        private const double MinFontSize = 14.0;       // Минимальный размер

        // ✅ Ссылка на таймер фокуса, чтобы его можно было остановить
        //private DispatcherTimer _focusTimer;

        // ✅ ДОБАВЛЕНО: Таймер для отложенного фонового обновления
        //private DispatcherTimer _autoUpdateTimer;
        //private bool _isUpdateScheduled = false; // Флаг, чтобы запустить таймер только 1 раз

        private DateTime _updateAvailableSince = DateTime.MinValue; // Когда обнаружили обновление
        private DateTime _lastUpdateAttempt = DateTime.MinValue;    // Когда была последняя попытка скачать
        private bool _isDownloadingUpdate = false;                  // Защита от параллельных скачиваний
        private readonly object _updateLock = new object();


        public Cash_checks()
        {
            var swCtor = System.Diagnostics.Stopwatch.StartNew(); // ⚡ замер времени открытия окна списка
            Console.WriteLine("=== Конструктор Cash_checks начат ===");

            try
            {
                // 1. Загружаем XAML
                InitializeComponent();
                Console.WriteLine("✓ XAML загружен");

                // 2. Создаем таблицу из кода
                CreateTableFromCode();

                // 3. Подписываемся на события
                InitializeEvents();
                //InitializeCloseButton();

                // 4. Подписываемся на глобальные события клавиатуры
                this.AddHandler(KeyDownEvent, OnGlobalKeyDown, RoutingStrategies.Tunnel);

                // 5. ИНИЦИАЛИЗИРУЕМ ТАЙМЕР ДЛЯ СТАТУСА
                InitializeStatusTimer();

                // 6. ✅ ИНИЦИАЛИЗАЦИЯ ЗНАЧЕНИЙ И ЗАГРУЗКА ДАННЫХ СРАЗУ
                InitializeAndLoadAsync();

                UpdateDateDisplay();

                // 7. Новогоднее украшение (ёлка + снег): добавляем кодом, если его нет в разметке
                TryAttachNewYearDecor();

                this.Unloaded += OnUnloaded;

                Console.WriteLine("✓ Конструктор завершен успешно");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ ОШИБКА в конструкторе: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }

            swCtor.Stop();
            Console.WriteLine($"=== Конструктор Cash_checks завершен за {swCtor.ElapsedMilliseconds} мс ===");
        }

        private void OnUnloaded(object? sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("=== Начало очистки ресурсов Cash_checks ===");

                // 1. СРАЗУ устанавливаем флаг остановки
                _isDisposed = true;

                // 2. Останавливаем и уничтожаем таймеры
                if (_statusTimer != null)
                {
                    _statusTimer.Stop();
                    _statusTimer.Elapsed -= StatusTimer_Elapsed;
                    _statusTimer.Dispose();
                    _statusTimer = null;
                }

                if (_focusTimer != null)
                {
                    _focusTimer.Stop();
                    _focusTimer = null;
                }

                // 3. Удаляем глобальный обработчик клавиатуры
                this.RemoveHandler(KeyDownEvent, OnGlobalKeyDown);

                // 4. Отписываемся от всех событий (кнопки, таблица, синхронизация)
                UnsubscribeControlEvents();

                // 5. Очистка коллекций и обнуление ссылок
                _checkItems?.Clear();
                _selectedRowBorder = null;
                _scrollViewer = null;
                _tableGrid = null;
                _txtStatusBox = null;
                _headerGrid = null;
                _headerScrollTransform = null;
                _txtBSelectedComment = null;

                // Обнуляем ссылки на делегаты
                _scrollSizeChangedHandler = null;
                _scrollChangedHandler = null;

                Console.WriteLine("✓ Ресурсы успешно очищены");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при очистке ресурсов: {ex.Message}");
            }
        }

        /// <summary>
        /// Отписка от событий элементов управления
        /// </summary>
        private void UnsubscribeControlEvents()
        {
            try
            {
                // ✅ 1. Отписываемся от событий таблицы и скролла (включая синхронизацию)
                if (_tableGrid != null)
                {
                    _tableGrid.PointerPressed -= OnTableGridPointerPressed;
                }

                if (_scrollViewer != null)
                {
                    _scrollViewer.PointerPressed -= OnScrollViewerPointerPressed;

                    // ✅ ВАЖНО: Отписываемся от обработчиков синхронизации
                    if (_scrollSizeChangedHandler != null)
                        _scrollViewer.SizeChanged -= _scrollSizeChangedHandler;

                    if (_scrollChangedHandler != null)
                        _scrollViewer.ScrollChanged -= _scrollChangedHandler;
                }

                var button1 = this.FindControl<Button>("button1");
                if (button1 != null) button1.Click -= Button1_Click;

                var fillButton = this.FindControl<Button>("fill");
                if (fillButton != null) fillButton.Click -= Fill_Click;

                var checkBox = this.FindControl<CheckBox>("checkBox_show_3_last_checks");
                if (checkBox != null) checkBox.Click -= CheckBox_show_3_last_checks_Click;

                var ordersCheckBox = this.FindControl<CheckBox>("checkBox_show_orders");
                if (ordersCheckBox != null) ordersCheckBox.Click -= CheckBox_show_orders_Click;

                var updateButton = this.FindControl<Button>("btn_update_status_send");
                if (updateButton != null) updateButton.Click -= Btn_update_status_send_Click;

                var checkActionsButton = this.FindControl<Button>("btn_check_actions");
                if (checkActionsButton != null) checkActionsButton.Click -= Btn_check_actions_Click;

                var image = this.FindControl<Image>("pictureBox_get_update_program");
                if (image != null) image.DoubleTapped -= PictureBox_get_update_program_DoubleTapped;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при отписке от событий: {ex.Message}");
            }
        }

        private void UpdateDateDisplay()
        {
            _txtSelectedDate = this.FindControl<TextBox>("txtSelectedDate");
            _txtSelectedDate.Text = _currentDate.ToString("dd.MM.yyyy");
        }

        private async void BtnSelectDate_Click(object sender, RoutedEventArgs e)
        {
            // Создаем простой DatePicker для выбора даты
            var datePicker = new DatePicker();
            datePicker.SelectedDate = new DateTimeOffset(_currentDate);

            // Кнопка OK
            var okButton = new Button
            {
                Content = "OK",
                Width = 80
            };

            // Кнопка Отмена
            var cancelButton = new Button
            {
                Content = "Отмена",
                Width = 80
            };

            // Панель для кнопок
            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 10
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);

            // Основная панель
            var mainPanel = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 20,
                Children =
                {
                    datePicker,
                    buttonPanel
                }
            };

            // Окно диалога
            var dialog = new Window
            {
                Title = "Выберите дату",
                Width = 300,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Content = mainPanel,
                CanResize = false
            };

            // Подписываемся на события кнопок
            okButton.Click += (s, args) =>
            {
                if (datePicker.SelectedDate.HasValue)
                {
                    // Конвертируем DateTimeOffset в DateTime
                    _currentDate = datePicker.SelectedDate.Value.DateTime;
                    UpdateDateDisplay();
                }
                dialog.Close();
            };

            cancelButton.Click += (s, args) =>
            {
                dialog.Close();
            };

            await dialog.ShowDialog(MainStaticClass.MainWindow);

            //// Показываем диалог
            //var parentWindow = this.VisualRoot as Window;
            //if (parentWindow != null)
            //{
            //    await dialog.ShowDialog(parentWindow);
            //}
        }


        // Получить выбранную дату
        public DateTime GetSelectedDate()
        {
            return _currentDate;
        }

        // Получить дату в строковом формате
        public string GetFormattedDate()
        {
            return _currentDate.ToString("dd.MM.yyyy");
        }

        // Установить дату
        public void SetDate(DateTime date)
        {
            _currentDate = date;
            UpdateDateDisplay();
        }


        /// <summary>
        /// ✅ Асинхронная инициализация и загрузка данных
        /// </summary>
        private async void InitializeAndLoadAsync()
        {
            try
            {
                InitializeControls();
                Console.WriteLine("✓ Контролы инициализированы");

                // ✅ ДОБАВЛЕНО: Небольшая задержка для отрисовки макета перед загрузкой
                await Task.Delay(50);

                // 1. СНАЧАЛА загружаем таблицу
                var swLoad = System.Diagnostics.Stopwatch.StartNew(); // ⚡ замер загрузки списка
                await LoadDocumentsAsync();
                swLoad.Stop();
                Console.WriteLine($"✓ Данные загружены асинхронно за {swLoad.ElapsedMilliseconds} мс");

                // 2. ПОТОМ запускаем обновление статуса в фоне
                // Это гарантирует, что таблица уже нарисована и ресурсы свободны
                _ = Task.Run(() => GetStatusSendDocument());
                Console.WriteLine("✓ Запущено обновление статуса");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в InitializeAndLoadAsync: {ex.Message}");
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }


        /// <summary>
        /// Инициализация значений контролов
        /// </summary>
        private void InitializeControls()
        {
            try
            {
                var numCash = this.FindControl<TextBlock>("num_cash");
                if (numCash != null)
                {
                    numCash.Text = "КАССА № " + MainStaticClass.CashDeskNumber.ToString();
                    Console.WriteLine($"Номер кассы установлен: {numCash.Text}");
                }

                var txtCashier = this.FindControl<TextBox>("txtB_cashier");
                if (txtCashier != null)
                {
                    txtCashier.Text = MainStaticClass.Cash_Operator;
                    Console.WriteLine($"Кассир установлен: {txtCashier.Text}");
                }

                var datePicker = this.FindControl<DatePicker>("dateTimePicker1");
                if (datePicker != null)
                {
                    datePicker.SelectedDate = DateTime.Today;
                    Console.WriteLine($"Дата установлена: {DateTime.Today:dd.MM.yyyy}");
                }

                // ИНИЦИАЛИЗАЦИЯ TextBox СО СТАТУСОМ
                _txtStatusBox = this.FindControl<TextBox>("txtB_not_unloaded_docs");
                if (_txtStatusBox != null)
                {
                    _txtStatusBox.Text = "Загрузка...";
                    Console.WriteLine("✓ TextBox со статусом найден");
                }
                else
                {
                    Console.WriteLine("⚠ TextBox 'txtB_not_unloaded_docs' не найден!");
                }

                _txtBSelectedComment = this.FindControl<TextBox>("txtB_selected_comment");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при инициализации контролов: {ex.Message}");
            }
        }

        private void CreateTableFromCode()
        {
            try
            {
                Console.WriteLine("Создание таблицы из кода...");
                var tableBorder = this.FindControl<Border>("TableBorder");
                if (tableBorder == null)
                {
                    Console.WriteLine("✗ TableBorder не найден!");
                    return;
                }

                // 1. Главный контейнер
                var mainContainer = new Grid();
                mainContainer.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                mainContainer.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));

                // 2. Сетка шапки
                _headerGrid = new Grid
                {
                    Background = Brushes.LightBlue,
                    // ✅ ИЗМЕНЕНО: Stretch вместо Left, чтобы занимать всю доступную ширину сразу
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Top,
                    ClipToBounds = true
                };

                // 3. Сетка данных
                _tableGrid = new Grid
                {
                    Background = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                _tableGrid.PointerPressed += OnTableGridPointerPressed;

                // 4. Настройка колонок (одинаковая для обеих сеток)
                var columnWidths = new[]
                {
            new GridLength(0.5, GridUnitType.Star), // 0: Статус
            new GridLength(1.5, GridUnitType.Star), // 1: Дата
            new GridLength(1.3, GridUnitType.Star), // 2: Клиент
            new GridLength(1.2, GridUnitType.Star), // 3: Сумма
            new GridLength(1.2, GridUnitType.Star), // 4: Сдача
            new GridLength(0.5, GridUnitType.Star), // 5: Комментарий
            new GridLength(0.7, GridUnitType.Star), // 6: Тип
            new GridLength(0.8, GridUnitType.Star), // 7: Номер
            new GridLength(0.4, GridUnitType.Star), // 8: Напечатан
            new GridLength(0.4, GridUnitType.Star), // 9: ПечатьП
            new GridLength(0.4, GridUnitType.Star)  // 10: ЧС
        };
                foreach (var width in columnWidths)
                {
                    _headerGrid.ColumnDefinitions.Add(new ColumnDefinition(width));
                    _tableGrid.ColumnDefinitions.Add(new ColumnDefinition(width));
                }

                CreateHeaderRow();
                _currentRow = 0;
                AddLoadingRow();

                // Инициализация трансформации
                _headerScrollTransform = new TranslateTransform();
                _headerGrid.RenderTransform = _headerScrollTransform;

                // 7. ScrollViewer
                _scrollViewer = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Background = Brushes.White,
                    Focusable = true,
                    Content = _tableGrid
                };
                _scrollViewer.PointerPressed += OnScrollViewerPointerPressed;

                // ✅✅✅ СИНХРОНИЗАЦИЯ ✅✅✅
                _scrollSizeChangedHandler = (s, e) =>
                {
                    if (_isDisposed || _headerGrid == null || _scrollViewer == null || _isUpdatingHeader) return;
                    var viewportWidth = _scrollViewer.Viewport.Width;
                    // ✅ Увеличил допуск до 1.0 для стабильности
                    if (viewportWidth > 0 && !double.IsNaN(viewportWidth) &&
                        Math.Abs(_headerGrid.Width - viewportWidth) > 1.0)
                    {
                        _isUpdatingHeader = true;
                        _headerGrid.Width = viewportWidth;
                        _tableGrid.Width = viewportWidth;
                        _isUpdatingHeader = false;
                    }
                };

                _scrollChangedHandler = (s, e) =>
                {
                    if (_isDisposed || _headerScrollTransform == null) return;
                    _headerScrollTransform.X = -_scrollViewer.Offset.X;
                };

                _scrollViewer.SizeChanged += _scrollSizeChangedHandler;
                _scrollViewer.ScrollChanged += _scrollChangedHandler;

                // 3. ✅ НАЧАЛЬНАЯ СИНХРОНИЗАЦИЯ (ИСПРАВЛЕННАЯ)
                // Используем DispatcherPriority.Loaded, чтобы выполнить после измерения, но до рендера
                Dispatcher.UIThread.Post(() =>
                {
                    if (_isDisposed || _headerGrid == null || _scrollViewer == null) return;

                    var viewportWidth = _scrollViewer.Viewport.Width;
                    // ✅ Если Viewport еще 0, берем ширину самого контрола
                    if (viewportWidth <= 0 || double.IsNaN(viewportWidth))
                    {
                        viewportWidth = this.Bounds.Width > 0 ? this.Bounds.Width : 800;
                    }

                    _headerGrid.Width = viewportWidth;
                    _tableGrid.Width = viewportWidth;

                    // ✅ ВАЖНО: Принудительно обновляем макет, чтобы Grid пересчитал Star-колонки
                    _headerGrid.Measure(new Size(viewportWidth, double.PositiveInfinity));
                    _headerGrid.Arrange(new Rect(0, 0, viewportWidth, _headerGrid.DesiredSize.Height));

                    _tableGrid.Measure(new Size(viewportWidth, double.PositiveInfinity));
                    _tableGrid.Arrange(new Rect(0, 0, viewportWidth, _tableGrid.DesiredSize.Height));

                    Console.WriteLine($"✓ Начальная ширина шапки установлена: {_headerGrid.Width:F1}");
                }, DispatcherPriority.Loaded); // ✅ Изменено с Render на Loaded

                // 4. Компоновка
                Grid.SetRow(_headerGrid, 0);
                mainContainer.Children.Add(_headerGrid);
                Grid.SetRow(_scrollViewer, 1);
                mainContainer.Children.Add(_scrollViewer);
                tableBorder.Child = mainContainer;

                Console.WriteLine("✓ Таблица создана с надежной синхронизацией");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании таблицы: {ex.Message}");
            }
        }


        /// <summary>
        /// ✅ Добавление строки "Загрузка..." с безопасной анимацией
        /// </summary>
        private void AddLoadingRow()
        {
            try
            {
                _tableGrid.RowDefinitions.Add(new RowDefinition(90, GridUnitType.Pixel));

                var mainContainer = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Orientation = Orientation.Vertical,
                    Spacing = 8
                };

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = "ЗАГРУЗКА ИЗ БАЗЫ ДАННЫХ",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    FontSize = 20,
                    FontWeight = FontWeight.Bold,
                    Foreground = new SolidColorBrush(Color.Parse("#0D47A1")),
                    TextAlignment = TextAlignment.Center
                };

                // ProgressBar с настройками
                var progressBar = new ProgressBar
                {
                    Width = 400,
                    Height = 8,
                    IsIndeterminate = true,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#2196F3")),
                    Background = new SolidColorBrush(Color.Parse("#E3F2FD")),
                    BorderBrush = new SolidColorBrush(Color.Parse("#90CAF9")),
                    BorderThickness = new Thickness(1)
                };

                // Анимированные точки
                var dotsContainer = new StackPanel
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Orientation = Orientation.Horizontal,
                    Spacing = 4,
                    Margin = new Thickness(0, 5, 0, 0)
                };

                // Создаем 3 анимированные точки
                for (int i = 0; i < 3; i++)
                {
                    var dot = new Border
                    {
                        Width = 12,
                        Height = 12,
                        Background = new SolidColorBrush(Color.Parse("#42A5F5")),
                        CornerRadius = new CornerRadius(6),
                        Opacity = 0.4,
                        Margin = new Thickness(2)
                    };

                    // Создаем таймер
                    var timer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(300 + (i * 200))
                    };

                    // Логика анимации
                    timer.Tick += (s, e) =>
                    {
                        dot.Opacity = dot.Opacity == 0.4 ? 1.0 : 0.4;
                    };

                    // ✅ ВАЖНОЕ ДОБАВЛЕНИЕ: Останавливаем таймер, когда точка удаляется из таблицы
                    // Это предотвращает утечки памяти и ошибки после очистки таблицы
                    dot.DetachedFromVisualTree += (s, e) =>
                    {
                        timer.Stop();
                    };

                    timer.Start();

                    dotsContainer.Children.Add(dot);
                }

                // Информационный текст
                var infoText = new TextBlock
                {
                    Text = "Получение данных из PostgreSQL...",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.Parse("#757575")),
                    FontStyle = FontStyle.Italic
                };

                mainContainer.Children.Add(titleText);
                mainContainer.Children.Add(progressBar);
                mainContainer.Children.Add(dotsContainer);
                mainContainer.Children.Add(infoText);

                Grid.SetColumnSpan(mainContainer, 11);
                Grid.SetRow(mainContainer, _currentRow);
                _tableGrid.Children.Add(mainContainer);

                _currentRow++;
                Console.WriteLine("✓ Добавлена строка загрузки с анимированными точками");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении строки загрузки: {ex.Message}");
            }
        }


        /// <summary>
        /// Создание строки заголовков (теперь в отдельном Grid)
        /// </summary>
        private void CreateHeaderRow()
        {
            try
            {
                var headers = new[] { "Статус", "Дата", "Клиент", "Сумма", "Сдача", "Комментарий", "Тип", "Номер", "П", "ПМ", "ЧС" };

                // Добавляем строку в шапку (она там всего одна)
                _headerGrid.RowDefinitions.Add(new RowDefinition(35, GridUnitType.Pixel));

                for (int i = 0; i < headers.Length; i++)
                {
                    var headerBorder = new Border
                    {
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(0, 0, 1, 2),
                        Background = Brushes.LightBlue,
                        Child = new TextBlock
                        {
                            Text = headers[i],
                            FontWeight = FontWeight.Bold,
                            FontSize = 12,
                            Margin = new Thickness(5, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Foreground = Brushes.DarkBlue,

                            // ✅ Добавляем обрезание для заголовков
                            TextWrapping = TextWrapping.NoWrap,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        }
                    };

                    Grid.SetColumn(headerBorder, i);
                    Grid.SetRow(headerBorder, 0); // Всегда 0-я строка в шапке
                    _headerGrid.Children.Add(headerBorder);
                }

                Console.WriteLine("✓ Заголовки созданы");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании заголовков: {ex.Message}");
            }
        }

        // /// <summary>
        // /// Добавление строки данных в таблицу (с учетом спец-стилей и масштабирования)
        // /// </summary>
        // private void AddRowToTable(CheckItem item, int dataRowIndex)
        // {
        //     try
        //     {
        //         int gridRowIndex = _currentRow;
        //
        //         // === МАСШТАБИРОВАНИЕ ===
        //         // Используем поля класса (см. ниже после метода), чтобы менять в одном месте
        //         double currentWidth = this.Bounds.Width;
        //         if (currentWidth <= 0) currentWidth = BaseDesignWidth;
        //
        //         double scale = currentWidth / BaseDesignWidth;
        //
        //         // Рассчитываем размер шрифта
        //         double baseScaledFontSize = BaseFontSize * scale;
        //
        //         // Ограничиваем размер (Min 10, Max 50 - можно менять MaxFontSize)
        //         baseScaledFontSize = Math.Max(MinFontSize, Math.Min(baseScaledFontSize, MaxFontSize));
        //
        //         // Рассчитываем высоту строки
        //         double rowHeight = 30 * scale;
        //         rowHeight = Math.Max(25, Math.Min(rowHeight, 45));
        //
        //         // Автовысота с минимальной высотой
        //         _tableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = rowHeight });
        //
        //         // Базовые стили
        //         IBrush rowBackground = (dataRowIndex % 2 == 0) ? EVEN_ROW_BACKGROUND : ODD_ROW_BACKGROUND;
        //         FontWeight fontWeight = FontWeight.Normal;
        //         FontStyle fontStyle = FontStyle.Normal;
        //         double fontSize = baseScaledFontSize;
        //         IBrush foreground = Brushes.Black;
        //         TextDecorationCollection textDecorations = null;
        //
        //         // === СПЕЦИАЛЬНЫЕ СЛУЧАИ (Удален / Не напечатан) ===
        //         if (item.ItsDeleted == 1)
        //         {
        //             rowBackground = Brushes.Transparent;
        //             fontSize = baseScaledFontSize * 0.9;
        //             fontStyle = FontStyle.Italic;
        //             foreground = Brushes.Gray;
        //             textDecorations = TextDecorations.Strikethrough;
        //         }
        //         else if (item.ItsDeleted == 0 && MainStaticClass.Use_Fiscall_Print)
        //         {
        //             bool needHighlight = !(item.ItsPrint && item.ItsPrintP);
        //
        //             if (needHighlight && !item.Extra)
        //             {
        //                 rowBackground = new SolidColorBrush(Color.Parse("#FFFFC0CB")); // Розовый
        //                 fontSize = baseScaledFontSize * 1.1;
        //                 fontWeight = FontWeight.Bold;
        //                 textDecorations = TextDecorations.Underline;
        //             }
        //         }
        //
        //         // Border для строки
        //         var rowBorder = new Border
        //         {
        //             BorderBrush = Brushes.LightGray,
        //             BorderThickness = new Thickness(0, 0, 0, 1),
        //             Background = rowBackground,
        //             Tag = dataRowIndex
        //         };
        //         rowBorder.PointerPressed += OnRowPointerPressed;
        //
        //         Grid.SetColumnSpan(rowBorder, 11);
        //         Grid.SetRow(rowBorder, gridRowIndex);
        //         _tableGrid.Children.Add(rowBorder);
        //
        //         // === ЯЧЕЙКИ ===
        //
        //         // 0: Статус (Без переноса)
        //         AddStyledCell(0, gridRowIndex, item.ItsDeleted == 1 ? "Удален" : "Активен",
        //             HorizontalAlignment.Center, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // 1: Дата (Без переноса)
        //         AddStyledCell(1, gridRowIndex, item.DateTimeWrite.ToString("dd.MM.yyyy HH:mm:ss"),
        //             HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // 2: Клиент (С ПЕРЕНОСОМ true - будет по центру по вертикали)
        //         AddStyledCell(2, gridRowIndex, item.ClientName,
        //             HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations, true);
        //
        //         // 3: Сумма (Без переноса)
        //         AddStyledCell(3, gridRowIndex, item.Cash.ToString("N2"),
        //             HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // 4: Сдача (Без переноса)
        //         AddStyledCell(4, gridRowIndex, item.Remainder.ToString("N2"),
        //             HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // // 5: Комментарий (С ПЕРЕНОСОМ true - будет по центру по вертикали)
        //         // AddStyledCell(5, gridRowIndex, item.Comment,
        //         //     HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations, true);
        //         
        //         // 5: Комментарий (Без переноса - текст обрежется троеточием)
        //         AddStyledCell(5, gridRowIndex, item.Comment,
        //             HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations, false);
        //
        //         // 6: Тип (Без переноса)
        //         AddStyledCell(6, gridRowIndex, item.CheckType,
        //             HorizontalAlignment.Center, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // 7: Номер (Без переноса)
        //         AddStyledCell(7, gridRowIndex, item.DocumentNumber,
        //             HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);
        //
        //         // CheckBox с масштабированием
        //         AddCheckBoxCell(8, gridRowIndex, item.ItsPrint, fontSize);
        //         AddCheckBoxCell(9, gridRowIndex, item.ItsPrintP, fontSize);
        //         AddCheckBoxCell(10, gridRowIndex, item.Extra, fontSize);
        //
        //         _currentRow++;
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"✗ Ошибка при добавлении строки: {ex.Message}");
        //     }
        // }


        /// <summary>
        /// Добавление строки данных в таблицу (с учетом спец-стилей и масштабирования)
        /// </summary>
        private void AddRowToTable(CheckItem item, int dataRowIndex)
        {
            try
            {
                int gridRowIndex = _currentRow;

                // === МАСШТАБИРОВАНИЕ ===
                double currentWidth = this.Bounds.Width;
                if (currentWidth <= 0) currentWidth = BaseDesignWidth;

                double scale = currentWidth / BaseDesignWidth;

                double baseScaledFontSize = BaseFontSize * scale;
                baseScaledFontSize = Math.Max(MinFontSize, Math.Min(baseScaledFontSize, MaxFontSize));

                double rowHeight = 30 * scale;
                rowHeight = Math.Max(25, Math.Min(rowHeight, 45));

                _tableGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = rowHeight });

                // Базовые стили
                IBrush rowBackground = (dataRowIndex % 2 == 0) ? EVEN_ROW_BACKGROUND : ODD_ROW_BACKGROUND;
                FontWeight fontWeight = FontWeight.Normal;
                FontStyle fontStyle = FontStyle.Normal;
                double fontSize = baseScaledFontSize;
                IBrush foreground = Brushes.Black;
                TextDecorationCollection textDecorations = null;

                // === СПЕЦИАЛЬНЫЕ СЛУЧАИ (Удален / Не напечатан) ===
                if (item.ItsDeleted == 1)
                {
                    rowBackground = Brushes.Transparent;
                    fontSize = baseScaledFontSize * 0.9;
                    fontStyle = FontStyle.Italic;
                    foreground = Brushes.Gray;
                    textDecorations = TextDecorations.Strikethrough;
                }
                else if (item.ItsDeleted == 0 && MainStaticClass.Use_Fiscall_Print)
                {
                    bool needHighlight = !(item.ItsPrint && item.ItsPrintP);

                    if (needHighlight && !item.Extra)
                    {
                        rowBackground = new SolidColorBrush(Color.Parse("#FFFFC0CB")); // Розовый
                        fontSize = baseScaledFontSize * 1.1;
                        fontWeight = FontWeight.Bold;
                        textDecorations = TextDecorations.Underline;
                    }
                }

                // Border для строки
                var rowBorder = new Border
                {
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Background = rowBackground,
                    Tag = dataRowIndex
                };
                rowBorder.PointerPressed += OnRowPointerPressed;

                Grid.SetColumnSpan(rowBorder, 11);
                Grid.SetRow(rowBorder, gridRowIndex);
                _tableGrid.Children.Add(rowBorder);

                // ==== Интернет-заказ: текст колонки "Тип" ====
                string typeText = item.CheckType;
                if (item.OrderState == OrderState.Waiting) typeText = "ЗАКАЗ";
                else if (item.OrderState == OrderState.Done) typeText += " (заказ)";

                // === ЯЧЕЙКИ ===

                // 0: Статус (Без переноса)
                AddStyledCell(0, gridRowIndex, item.ItsDeleted == 1 ? "Удален" : "Активен",
                    HorizontalAlignment.Center, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // 1: Дата (Без переноса)
                AddStyledCell(1, gridRowIndex, item.DateTimeWrite.ToString("dd.MM.yyyy HH:mm:ss"),
                    HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // 2: Клиент (С переносом)
                AddStyledCell(2, gridRowIndex, item.ClientName,
                    HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations, true);

                // 3: Сумма (Без переноса)
                AddStyledCell(3, gridRowIndex, item.Cash.ToString("N2"),
                    HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // 4: Сдача (Без переноса)
                AddStyledCell(4, gridRowIndex, item.Remainder.ToString("N2"),
                    HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // 5: Комментарий (Без переноса)
                AddStyledCell(5, gridRowIndex, item.Comment,
                    HorizontalAlignment.Left, fontSize, fontWeight, fontStyle, foreground, textDecorations, false);

                // 6: Тип — с пометкой заказа ★★★ изменено
                AddStyledCell(6, gridRowIndex, typeText,
                    HorizontalAlignment.Center, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // 7: Номер (Без переноса)
                AddStyledCell(7, gridRowIndex, item.DocumentNumber,
                    HorizontalAlignment.Right, fontSize, fontWeight, fontStyle, foreground, textDecorations);

                // CheckBox с масштабированием
                AddCheckBoxCell(8, gridRowIndex, item.ItsPrint, fontSize);
                AddCheckBoxCell(9, gridRowIndex, item.ItsPrintP, fontSize);
                AddCheckBoxCell(10, gridRowIndex, item.Extra, fontSize);

                _currentRow++;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении строки: {ex.Message}");
            }
        }

        // Обновленный метод для CheckBox
        private void AddCheckBoxCell(int column, int row, bool isChecked, double fontSize)
        {
            // Масштаб относительно базового шрифта 14
            double scale = fontSize / 14.0;

            var checkBox = new CheckBox
            {
                IsEnabled = false,
                IsChecked = isChecked,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,

                // ✅ ВАЖНО: Масштабируем от центра, чтобы галочка не смещалась
                RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                RenderTransform = new ScaleTransform(scale, scale),

                Margin = new Thickness(2 * scale) // Масштабируем отступы
            };

            Grid.SetColumn(checkBox, column);
            Grid.SetRow(checkBox, row);
            _tableGrid.Children.Add(checkBox);
        }

        /// <summary>
        /// Обновление масштаба таблицы при изменении размера окна
        /// </summary>
        private void UpdateTableScaling()
        {
            try
            {
                if (_tableGrid == null || _checkItems == null || _headerGrid == null) return;

                // ✅ ЗАЩИТА: Не обновляем масштаб, если ширина еще не установлена
                if (_headerGrid.Width <= 0) return;

                const double referenceWidth = 1920.0;
                const double baseFontSize = 26.0;

                double currentWidth = this.Bounds.Width;
                if (currentWidth <= 0) currentWidth = referenceWidth;

                double scale = currentWidth / referenceWidth;
                double fontSize = baseFontSize * scale;
                fontSize = Math.Max(10, Math.Min(fontSize, 42));

                double rowHeight = 35 * scale;
                rowHeight = Math.Max(25, Math.Min(rowHeight, 50));

                for (int i = 0; i < _tableGrid.RowDefinitions.Count; i++)
                {
                    _tableGrid.RowDefinitions[i].MinHeight = rowHeight;
                }

                foreach (var child in _tableGrid.Children)
                {
                    if (child is TextBlock textBlock)
                    {
                        textBlock.FontSize = fontSize;
                    }
                    else if (child is CheckBox checkBox)
                    {
                        double scaleTransform = fontSize / 14.0;
                        checkBox.RenderTransform = new ScaleTransform(scaleTransform, scaleTransform);
                        checkBox.Margin = new Thickness(2 * scaleTransform);
                    }
                }

                // ✅ Синхронизируем ширину шапки после масштабирования
                if (_scrollViewer != null && _scrollViewer.Viewport.Width > 0)
                {
                    _headerGrid.Width = _scrollViewer.Viewport.Width;
                    _tableGrid.Width = _scrollViewer.Viewport.Width;
                }

                Console.WriteLine($"✓ Масштаб обновлен: Width={currentWidth:F0}, Font={fontSize:F1}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении масштаба: {ex.Message}");
            }
        }

        /// <summary>
        /// Добавление ячейки со стилями
        /// </summary>
        private void AddStyledCell(int column, int row, string text,
            HorizontalAlignment textAlignment,
            double fontSize, FontWeight fontWeight, FontStyle fontStyle,
            IBrush foreground, TextDecorationCollection textDecorations, bool wrap = false)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                Margin = new Thickness(5, 0),

                // По умолчанию берем переданное выравнивание
                HorizontalAlignment = textAlignment,

                TextAlignment = textAlignment == HorizontalAlignment.Left ? TextAlignment.Left :
                               textAlignment == HorizontalAlignment.Right ? TextAlignment.Right :
                               TextAlignment.Center,

                FontSize = fontSize,
                FontWeight = fontWeight,
                FontStyle = fontStyle,
                Foreground = foreground
            };

            if (textDecorations != null)
            {
                textBlock.TextDecorations = textDecorations;
            }

            if (wrap)
            {
                // ✅ РЕЖИМ ПЕРЕНОСА
                textBlock.TextWrapping = TextWrapping.Wrap;
                textBlock.TextTrimming = TextTrimming.None;

                // ВАЖНО: Для переноса TextBlock должен растягиваться на всю ширину (Stretch)
                textBlock.HorizontalAlignment = HorizontalAlignment.Stretch;

                // ✅ ИСПРАВЛЕНО: Center вместо Top
                // Текст будет по центру ячейки, если ячейка выше одной строки.
                // Перенос строк (Wrap) при этом продолжает работать корректно.
                textBlock.VerticalAlignment = VerticalAlignment.Center;
            }
            else
            {
                // ✅ РЕЖИМ ОБРЕЗКИ
                textBlock.TextWrapping = TextWrapping.NoWrap;
                textBlock.TextTrimming = TextTrimming.CharacterEllipsis;
                textBlock.VerticalAlignment = VerticalAlignment.Center;
            }

            Grid.SetColumn(textBlock, column);
            Grid.SetRow(textBlock, row);
            _tableGrid.Children.Add(textBlock);
        }


        /// <summary>
        /// Очистка таблицы данных
        /// </summary>
        private void ClearTable()
        {
            try
            {
                // Удаляем выделение
                ClearSelection();

                // Полностью очищаем сетку данных
                _tableGrid.Children.Clear();
                _tableGrid.RowDefinitions.Clear();

                // Сбрасываем счетчик строк (теперь 0, так как нет строки заголовка)
                _currentRow = 0;

                _checkItems.Clear();
                _selectedRowIndex = -1;

                Console.WriteLine("✓ Таблица очищена");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при очистке таблицы: {ex.Message}");
            }
        }

        /// <summary>
        /// Выделение строки по индексу
        /// </summary>
        private void SelectRow(int rowIndex, bool scrollToRow = true)
        {
            try
            {
                if (rowIndex < 0 || rowIndex >= _checkItems.Count)
                {
                    ClearSelection();
                    return;
                }

                // Снимаем предыдущее выделение
                ClearSelection();

                // Устанавливаем новое выделение
                _selectedRowIndex = rowIndex;

                // ✅ ИСПРАВЛЕНО: Теперь индексы совпадают (rowIndex = gridRowIndex)
                int gridRowIndex = rowIndex;

                if (_txtBSelectedComment != null)
                {
                    _txtBSelectedComment.Text = _checkItems[rowIndex].Comment;
                }

                foreach (Control child in _tableGrid.Children)
                {
                    if (child is Border border && Grid.GetRow(border) == gridRowIndex)
                    {
                        // Меняем стиль выделенной строки
                        border.Background = SELECTED_ROW_BACKGROUND;
                        border.BorderBrush = SELECTED_ROW_BORDER;
                        border.BorderThickness = new Thickness(2);

                        _selectedRowBorder = border;
                        break;
                    }
                }

                // Прокручиваем к выделенной строке ТОЛЬКО если нужно
                if (scrollToRow)
                {
                    ScrollToRow(gridRowIndex);
                }

                Console.WriteLine($"✓ Выделена строка {rowIndex}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при выделении строки: {ex.Message}");
            }
        }


        /// <summary>
        /// Снятие выделения
        /// </summary>
        private void ClearSelection()
        {
            try
            {
                if (_selectedRowBorder != null)
                {
                    // Восстанавливаем оригинальный фон строки
                    // Получаем индекс данных
                    int dataRowIndex = (int)_selectedRowBorder.Tag;

                    // Находим CheckItem для этой строки
                    if (dataRowIndex >= 0 && dataRowIndex < _checkItems.Count)
                    {
                        var checkItem = _checkItems[dataRowIndex];

                        // Проверяем, каким был оригинальный стиль
                        IBrush originalBackground = (dataRowIndex % 2 == 0) ? EVEN_ROW_BACKGROUND : ODD_ROW_BACKGROUND;

                        // Если это удаленный чек
                        if (checkItem.ItsDeleted == 1)
                        {
                            originalBackground = Brushes.Transparent;
                        }
                        // Если это нераспечатанный чек
                        else if (checkItem.ItsDeleted == 0 && MainStaticClass.Use_Fiscall_Print)
                        {
                            bool needHighlight = false;
                            if (!checkItem.ItsPrint || !checkItem.ItsPrintP)
                            {
                                needHighlight = true;
                            }

                            if (needHighlight && !checkItem.Extra)
                            {
                                originalBackground = new SolidColorBrush(Color.Parse("#FFFFC0CB")); // Розовый
                            }
                        }

                        _selectedRowBorder.Background = originalBackground;
                    }
                    else
                    {
                        // Если не нашли, используем стандартную логику
                        var originalBackground = (dataRowIndex % 2 == 0) ? EVEN_ROW_BACKGROUND : ODD_ROW_BACKGROUND;
                        _selectedRowBorder.Background = originalBackground;
                    }

                    _selectedRowBorder.BorderBrush = Brushes.LightGray;
                    _selectedRowBorder.BorderThickness = new Thickness(0, 0, 0, 1);

                    _selectedRowBorder = null;
                }

                _selectedRowIndex = -1;
                if (_txtBSelectedComment != null)
                {
                    _txtBSelectedComment.Text = string.Empty;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при снятии выделения: {ex.Message}");
            }
        }

        ///// <summary>
        ///// Прокрутка к указанной строке с проверкой видимости
        ///// </summary>
        //private void ScrollToRow(int gridRowIndex)
        //{
        //    try
        //    {
        //        if (_scrollViewer == null || _tableGrid == null) return;

        //        // ПРОВЕРЯЕМ, ВИДИМА ЛИ УЖЕ СТРОКА В ОКНЕ ПРОСМОТРА
        //        // Вычисляем позицию строки
        //        double rowPosition = 0;
        //        for (int i = 0; i < gridRowIndex; i++)
        //        {
        //            if (i < _tableGrid.RowDefinitions.Count)
        //            {
        //                rowPosition += _tableGrid.RowDefinitions[i].Height.Value;
        //            }
        //        }

        //        double rowBottom = rowPosition + _tableGrid.RowDefinitions[gridRowIndex].Height.Value;

        //        // Проверяем, полностью ли видна строка в текущей области просмотра
        //        bool isFullyVisible = rowPosition >= _scrollViewer.Offset.Y &&
        //                               rowBottom <= _scrollViewer.Offset.Y + _scrollViewer.Viewport.Height;

        //        // Проверяем, частично видна ли строка сверху или снизу
        //        bool isPartiallyVisibleTop = rowPosition >= _scrollViewer.Offset.Y &&
        //                                     rowPosition <= _scrollViewer.Offset.Y + _scrollViewer.Viewport.Height;

        //        bool isPartiallyVisibleBottom = rowBottom >= _scrollViewer.Offset.Y &&
        //                                        rowBottom <= _scrollViewer.Offset.Y + _scrollViewer.Viewport.Height;

        //        // Если строка уже полностью видна, НЕ прокручиваем
        //        if (isFullyVisible)
        //        {
        //            Console.WriteLine($"✓ Строка {gridRowIndex} уже видна, прокрутка не требуется");
        //            return;
        //        }

        //        // Если строка частично видна, можно немного подкорректировать позицию
        //        // но не прыгать резко. Давайте сделаем так:

        //        if (isPartiallyVisibleTop)
        //        {
        //            // Строка видна сверху, но не полностью
        //            // Прокручиваем так, чтобы она была сверху видимой области
        //            _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, rowPosition - 20); // Небольшой отступ сверху
        //            Console.WriteLine($"✓ Строка {gridRowIndex} частично видна сверху, корректируем позицию");
        //        }
        //        else if (isPartiallyVisibleBottom)
        //        {
        //            // Строка видна снизу, но не полностью
        //            // Прокручиваем так, чтобы она была снизу видимой области
        //            double targetPosition = rowBottom - _scrollViewer.Viewport.Height + 20;
        //            _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, targetPosition);
        //            Console.WriteLine($"✓ Строка {gridRowIndex} частично видна снизу, корректируем позицию");
        //        }
        //        else
        //        {
        //            // Строка не видна совсем - центрируем ее
        //            double centerPosition = rowPosition - (_scrollViewer.Viewport.Height / 2) +
        //                                   (_tableGrid.RowDefinitions[gridRowIndex].Height.Value / 2);
        //            _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, centerPosition);
        //            Console.WriteLine($"✓ Строка {gridRowIndex} не видна, центрируем");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"✗ Ошибка при прокрутке: {ex.Message}");
        //    }
        //}

        /// <summary>
        /// Прокрутка к указанной строке с проверкой видимости
        /// </summary>
        private void ScrollToRow(int gridRowIndex)
        {
            try
            {
                if (_scrollViewer == null || _selectedRowBorder == null) return;

                // ✅ ИСПОЛЬЗУЕМ ВСТРОЕННЫЙ МЕТОД AVALONIA
                // Он автоматически вычисляет реальную позицию элемента (даже если высота Auto)
                // и прокручивает ScrollViewer ровно настолько, чтобы элемент стал виден.
                _selectedRowBorder.BringIntoView();

                Console.WriteLine($"✓ Прокрутка к строке {gridRowIndex} выполнена через BringIntoView");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при прокрутке: {ex.Message}");
            }
        }

        /// <summary>
        /// Перемещение выделения вверх (без циклического перехода)
        /// </summary>
        private void MoveSelectionUp()
        {
            if (_checkItems.Count == 0) return;

            int newIndex = _selectedRowIndex - 1;

            // Если достигли начала списка - останавливаемся на первой строке
            if (newIndex < 0)
            {
                // Можно остаться на первой строке или снять выделение
                // В данном случае оставляем на первой строке
                if (_selectedRowIndex != 0)
                {
                    SelectRow(0);
                }
                return;
            }

            SelectRow(newIndex);
        }

        /// <summary>
        /// Перемещение выделения вниз (без циклического перехода)
        /// </summary>
        private void MoveSelectionDown()
        {
            if (_checkItems.Count == 0) return;

            int newIndex = _selectedRowIndex + 1;

            // Если достигли конца списка - останавливаемся на последней строке
            if (newIndex >= _checkItems.Count)
            {
                // Можно остаться на последней строке или снять выделение
                // В данном случае оставляем на последней строке
                if (_selectedRowIndex != _checkItems.Count - 1)
                {
                    SelectRow(_checkItems.Count - 1);
                }
                return;
            }

            SelectRow(newIndex);
        }

        /// <summary>
        /// Перемещение на страницу вверх
        /// </summary>
        private void MovePageUp()
        {
            if (_checkItems.Count == 0 || _selectedRowIndex <= 0) return;

            // Количество видимых строк
            int visibleRows = GetVisibleRowCount();
            int newIndex = Math.Max(0, _selectedRowIndex - visibleRows);
            SelectRow(newIndex);
        }

        /// <summary>
        /// Перемещение на страницу вниз
        /// </summary>
        private void MovePageDown()
        {
            if (_checkItems.Count == 0) return;

            // Количество видимых строк
            int visibleRows = GetVisibleRowCount();
            int newIndex = Math.Min(_checkItems.Count - 1, _selectedRowIndex + visibleRows);
            SelectRow(newIndex);
        }

        /// <summary>
        /// Получение количества видимых строк
        /// </summary>
        private int GetVisibleRowCount()
        {
            if (_scrollViewer == null || _scrollViewer.Viewport.Height <= 0)
                return 10; // значение по умолчанию

            // Высота строки (30 пикселей)
            double rowHeight = 30;

            // Количество строк, помещающихся в видимой области
            int visibleRows = (int)(_scrollViewer.Viewport.Height / rowHeight);

            // Минимум 1 строка, минус 1 чтобы оставить часть строки для контекста
            return Math.Max(1, visibleRows - 1);
        }

        /// <summary>
        /// Обработка выбранного элемента
        /// </summary>
        private async void ProcessSelectedItem()
        {
            if (_selectedRowIndex >= 0 && _selectedRowIndex < _checkItems.Count)
            {
                var selectedItem = _checkItems[_selectedRowIndex];
                Console.WriteLine($"Выбран чек: {selectedItem.DocumentNumber}, Клиент: {selectedItem.ClientName}, Сумма: {selectedItem.Cash}");

                // Открываем форму с деталями чека
                await OpenCheckDetails(selectedItem.DateTimeWrite.ToString("dd-MM-yyyy HH:mm:ss"));
            }
        }

        /// <summary>
        /// Открытие деталей чека
        /// </summary>
        private async Task OpenCheckDetails(string dateTimeWrite)
        {
            try
            {
                Console.WriteLine($"Открытие чека от {dateTimeWrite}");

                // Создаем окно чека
                var checkWindow = new Cash_check();

                // Передаем параметры
                checkWindow.date_time_write = dateTimeWrite;
                checkWindow.IsNewCheck = false;
                checkWindow.numdoc = Convert.ToInt64(_checkItems[_selectedRowIndex].DocumentNumber);

                checkWindow.OnFormLoaded();

                // Находим активное окно
                Window parentWindow = null;

                // Вариант 1: Через TopLevel
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel is Window currentWindow)
                {
                    parentWindow = currentWindow;
                }

                // Вариант 2: Через Application
                if (parentWindow == null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    parentWindow = desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
                }

                // Настройка размеров окна чека
                if (parentWindow != null)
                {
                    // Получаем размеры главного окна
                    double mainWidth = parentWindow.Bounds.Width;
                    double mainHeight = parentWindow.Bounds.Height;

                    // Проверяем, есть ли у родительского окна системные декорации
                    bool parentHasDecorations = parentWindow.SystemDecorations != WindowDecorations.None;
                    bool checkHasDecorations = checkWindow.SystemDecorations != WindowDecorations.None;

                    // Примерная высота заголовка Windows
                    const double titleBarHeight = 35;

                    if (parentHasDecorations && !checkHasDecorations)
                    {
                        // Компенсируем разницу в высоте
                        checkWindow.Width = mainWidth;
                        checkWindow.Height = mainHeight + titleBarHeight;

                        Console.WriteLine($"Компенсируем разницу в высоте: +{titleBarHeight}px");
                    }
                    else
                    {
                        // Окна имеют одинаковый тип декораций
                        checkWindow.Width = mainWidth;
                        checkWindow.Height = mainHeight;
                    }

                    // Позиционируем по центру главного окна
                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                else
                {
                    // Стандартные размеры если нет родительского окна
                    checkWindow.Width = 1200;
                    checkWindow.Height = 800;
                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }

                // Настройка свойств окна
                checkWindow.Title = $"Чек № {_checkItems[_selectedRowIndex].DocumentNumber} от {_checkItems[_selectedRowIndex].DateTimeWrite:dd.MM.yyyy HH:mm:ss}";
                checkWindow.CanResize = false;
                checkWindow.CanMaximize = false;
                checkWindow.CanMinimize = false;

                // Устанавливаем позиционирование и показываем
                // Пока открыт чек — новогодний снег останавливается; после закрытия чека — продолжается
                NyDecor?.Pause();
                try
                {
                    if (parentWindow != null)
                    {
                        checkWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                        await checkWindow.ShowDialog(parentWindow);
                    }
                    else
                    {
                        checkWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                        checkWindow.Show();
                        checkWindow.Closed += (s, e) => NyDecor?.Resume();
                    }
                    NyDecor?.Resume();
                }
                catch
                {
                    NyDecor?.Resume();
                    throw;
                }

                // Дополнительно: можно проверить результат после закрытия
                bool? dialogResult = checkWindow.Tag as bool?;
                if (dialogResult == true)
                {
                    Console.WriteLine("Чек успешно обработан");
                }
                LoadDocuments(); // Обновляем список после создания чека
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при открытии чека: {ex.Message}");
                await MessageBox.Show($"Ошибка при открытии чека: {ex.Message}");
            }
        }

        #region Обработчики событий мыши и клавиатуры

        /// <summary>
        /// Получение статуса отправки документов
        /// </summary>
        private async void GetStatusSendDocument()
        {
            try
            {
                // ✅ ПРОВЕРКА в самом начале
                if (_isDisposed) return;

                // Тяжелые операции — в фоне
                int documentsNotOut = await MainStaticClass.get_documents_not_out_async();
                string documents_not_out = documentsNotOut.ToString();
                int documents_out_of_the_range_of_dates = await MainStaticClass.get_documents_out_of_the_range_of_dates_async();

                string result = "";
                if (documents_not_out == "-1")
                {
                    result = " Произошли ошибки при получении кол-ва неотправленных документов, ";
                }
                else
                {
                    result = " Не отправлено документов " + documents_not_out + ",";
                }

                if (documents_out_of_the_range_of_dates == -1)
                {
                    result += " Не удалось получить дату с сервера ";
                }
                else if (documents_out_of_the_range_of_dates == -2)
                {
                    result += " Не удалось получить количество документов вне диапазона ";
                }
                else if (documents_out_of_the_range_of_dates > 0)
                {
                    result += " За диапазоном находится " + documents_out_of_the_range_of_dates.ToString();
                }

                result += "  " + DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");

                // ✅ Обновление UI — только через Dispatcher и с проверкой
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    try
                    {
                        // ✅ Двойная проверка внутри Dispatcher
                        if (_isDisposed) return;
                        if (_txtStatusBox != null)
                        {
                            _txtStatusBox.Text = result;
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!_isDisposed)
                        {
                            Console.WriteLine($"✗ Ошибка обновления UI: {ex.Message}");
                        }
                    }
                });

                // ✅ Проверка версии — тоже с защитой
                bool hasNewVersion = await MainStaticClass.CheckNewVersionProgrammAsync();
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    try
                    {
                        if (_isDisposed) return;

                        lock (_updateLock)
                        {
                            if (hasNewVersion && _updateAvailableSince == DateTime.MinValue)
                            {
                                _updateAvailableSince = DateTime.Now;
                                Console.WriteLine("✓ Обнаружено обновление. Отложенное скачивание начнется через 15 минут.");
                            }
                            else if (!hasNewVersion)
                            {
                                _updateAvailableSince = DateTime.MinValue;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (!_isDisposed)
                        {
                            Console.WriteLine($"✗ Ошибка при проверке версии: {ex.Message}");
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в GetStatusSendDocument: {ex.Message}");

                // ✅ Безопасное обновление ошибки
                if (!_isDisposed)
                {
                    Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        if (!_isDisposed && _txtStatusBox != null)
                        {
                            _txtStatusBox.Text = $"⚠ Ошибка связи с БД {DateTime.Now:dd-MM-yyyy HH:mm:ss}";
                        }
                    });
                }
            }
        }

        /// <summary>
        /// Инициализация таймера для обновления статуса
        /// </summary>
        private async Task InitializeStatusTimer()
        {
            try
            {
                // ✅ Проверка перед началом
                if (_isDisposed) return;

                int unloadInterval = await MainStaticClass.GetUnloadingInterval();

                if (unloadInterval > 0 && !_isDisposed)
                {
                    _statusTimer = new System.Timers.Timer(unloadInterval * 60 * 1000);
                    _statusTimer.Elapsed += StatusTimer_Elapsed;
                    _statusTimer.AutoReset = true;
                    _statusTimer.Enabled = true;

                    Console.WriteLine($"✓ Таймер статуса инициализирован с интервалом {unloadInterval} мин.");

                    // ⚡ Первичное обновление статуса здесь НЕ дублируем:
                    // InitializeAndLoadAsync уже запускает GetStatusSendDocument()
                    // сразу после загрузки списка (раньше при каждом старте уходили
                    // два параллельных запроса к БД + две проверки версии программы).
                }
                else
                {
                    Console.WriteLine("⚠ Интервал выгрузки не настроен, таймер не запущен");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при инициализации таймера: {ex.Message}");
            }
        }

        ///// <summary>
        ///// Обработчик события таймера
        ///// </summary>
        //private async void StatusTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        //{
        //    try
        //    {
        //        if (_isDisposed) return;

        //        if (DateTime.Now > _timerExecute.AddSeconds(59))
        //        {
        //            if (_isDisposed) return;

        //            GetStatusSendDocument();

        //            if (!_isDisposed)
        //            {
        //                _timerExecute = DateTime.Now;
        //                Console.WriteLine($"✓ Статус отправки обновлен в {DateTime.Now:HH:mm:ss}");
        //            }
        //        }

        //        // ═══════════════════════════════════════════════════════════════
        //        // ✅ НОВОЕ: Блок отложенного обновления (вместо отдельного таймера)
        //        // ═══════════════════════════════════════════════════════════════
        //        bool shouldDownload = false;
        //        // ✅ ВАЖНО: Блокируем потоки, чтобы избежать параллельного скачивания
        //        lock (_updateLock)
        //        {
        //            if (_updateAvailableSince != DateTime.MinValue && !_isDownloadingUpdate)
        //            {
        //                // Проверяем, прошло ли 30 минут с момента обнаружения
        //                bool isTimeToUpdate = DateTime.Now >= _updateAvailableSince.AddMinutes(30);

        //                // Проверяем, прошло ли 5 минут с последней неудачной попытки (чтобы не спамить сервер)
        //                bool isRetryTime = DateTime.Now >= _lastUpdateAttempt.AddMinutes(5);

        //                if (isTimeToUpdate && isRetryTime)
        //                {
        //                    _isDownloadingUpdate = true; // Блокируем повторный вход
        //                    _lastUpdateAttempt = DateTime.Now; // Записываем время попытки
        //                    shouldDownload = true;
        //                }
        //            }
        //        } // Закрываем lock (_updateLock)

        //        // ✅ Скачивание происходит вне блокировки, чтобы не freezes таймер
        //        if (shouldDownload)
        //        {
        //            Console.WriteLine("⏳ Время обновления пришло. Пробуем скачать...");

        //            bool success = await UpdateManager.DownloadAndSaveUpdateAsync();

        //            lock (_updateLock)
        //            {
        //                if (success)
        //                {
        //                    Console.WriteLine("✓ Обновление успешно скачано в папку Update. Ожидает применения при перезапуске.");
        //                    _updateAvailableSince = DateTime.MinValue; // Сбрасываем флажок, попытки прекращаются
        //                }
        //                else
        //                {
        //                    Console.WriteLine("⚠️ Скачивание не удалось. Повторная попытка будет при следующем тике таймера (не ранее чем через 5 мин).");
        //                }

        //                _isDownloadingUpdate = false; // Снимаем блокировку
        //            } // Закрываем второй lock (_updateLock)
        //        } // Закрываем if (shouldDownload)
        //    }            
        //    catch (Exception ex)
        //    {
        //        if (!_isDisposed)
        //        {
        //            Console.WriteLine($"✗ Ошибка в обработчике таймера: {ex.Message}");
        //        }
        //    }
        //}


        //Как это работает теперь:
        //Скачивание глючной версии: Программа скачивает глючное обновление V1.1. UpdateManager сохраняет Cash8Avalon.dll и создает текстовый файл version.txt(записывая туда "1.1"). Метод возвращает true.
        //Цикл таймера: Таймер продолжает тикать.При следующем тике вызывается проверка статуса(GetStatusSendDocument). Сервер видит, что запущена старая версия программы(1.0), и снова отвечает "есть обновление". Таймер начинает отсчет 30 минут.
        //Повторная попытка скачивания: Через 30 минут таймер вызывает DownloadAndSaveUpdateAsync().
        //Проверка кэша: UpdateManager читает version.txt, видит там "1.1" и отправляет на сервер версию 1.1 вместо текущей 1.0.
        //Ответ сервера: Сервер видит, что у клиента уже есть последняя версия(1.1), и либо не присылает файл, либо присылает ответ без Base64-строки.
        //Защита от перезакачки: UpdateManager сравнивает версию сервера и версию из version.txt.Понимает, что качать не нужно (сервер <= кэша), возвращает true и отчитывается: "Эта версия уже скачана и ожидает перезапуска."
        //Реакция таймера: Таймер видит true. Он считает, что процесс успешно завершен(обновление у нас есть), сбрасывает флаги и снова засыпает на 30 минут.Таким образом, глючный файл не качается с сервера по кругу, но программа продолжает мониторинг!
        //Выпуск патча: Вы обнаруживаете баг, выпускаете патч V1.2 и выкладываете его на сервер.
        //Поиск патча: При следующем цикле UpdateManager снова отправляет серверу версию из кэша(1.1). Сервер видит, что 1.2 больше чем 1.1, и присылает новый файл.
        //Применение патча в кэше: UpdateManager скачивает V1.2, перезаписывает старый Cash8Avalon.dll и обновляет version.txt на "1.2". Возвращает true.
        //Ожидание перезапуска: Таймер снова засыпает на 30 минут.
        //Запуск: При следующем перезапуске программы кассир применит уже исправленную версию V1.2.


        /// <summary>
        /// Обработчик события таймера
        /// </summary>
        private async void StatusTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            try
            {
                if (_isDisposed) return;

                if (DateTime.Now > _timerExecute.AddSeconds(59))
                {
                    if (_isDisposed) return;

                    GetStatusSendDocument();

                    if (!_isDisposed)
                    {
                        _timerExecute = DateTime.Now;
                        Console.WriteLine($"✓ Статус отправки обновлен в {DateTime.Now:HH:mm:ss}");
                    }
                }

                // ═══════════════════════════════════════════════════════════════
                // ✅ НОВОЕ: Блок отложенного обновления (вместо отдельного таймера)
                // ═══════════════════════════════════════════════════════════════
                bool shouldDownload = false;
                // ✅ ВАЖНО: Блокируем потоки, чтобы избежать параллельного скачивания
                lock (_updateLock)
                {
                    if (_updateAvailableSince != DateTime.MinValue && !_isDownloadingUpdate)
                    {
                        // Проверяем, прошло ли 15 минут(раньш было 30) с момента обнаружения
                        bool isTimeToUpdate = DateTime.Now >= _updateAvailableSince.AddMinutes(15);

                        // Проверяем, прошло ли 5 минут с последней неудачной попытки (чтобы не спамить сервер)
                        bool isRetryTime = DateTime.Now >= _lastUpdateAttempt.AddMinutes(5);

                        if (isTimeToUpdate && isRetryTime)
                        {
                            _isDownloadingUpdate = true; // Блокируем повторный вход
                            _lastUpdateAttempt = DateTime.Now; // Записываем время попытки
                            shouldDownload = true;
                        }
                    }
                } // Закрываем lock (_updateLock)

                // ✅ Скачивание происходит вне блокировки, чтобы не freezes таймер
                if (shouldDownload)
                {
                    Console.WriteLine("⏳ Время обновления пришло. Пробуем скачать...");

                    // ✅ ВОЗВРАЩАЕМСЯ К BOOL
                    bool downloadResult = await UpdateManager.DownloadAndSaveUpdateAsync();

                    lock (_updateLock)
                    {
                        if (downloadResult) // Успешно скачали новую версию ИЛИ уже скачана актуальная
                        {
                            Console.WriteLine("✓ Обновление проверено/скачано. Ожидает применения при перезапуске.");
                            _updateAvailableSince = DateTime.MinValue; // Сбрасываем флажок на 30 минут
                        }
                        else // false - ошибка или нет обновления
                        {
                            Console.WriteLine("⚠️ Скачивание не удалось или нет нового обновления. Повторная попытка будет при следующем тике таймера (не ранее чем через 5 мин).");
                        }

                        _isDownloadingUpdate = false; // Снимаем блокировку
                    } // Закрываем второй lock (_updateLock)
                } // Закрываем if (shouldDownload)
            }
            catch (Exception ex)
            {
                if (!_isDisposed)
                {
                    Console.WriteLine($"✗ Ошибка в обработчике таймера: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Обработка клика по строке
        /// </summary>
        private void OnRowPointerPressed(object sender, PointerPressedEventArgs e)
        {
            try
            {
                if (sender is Border border && border.Tag is int dataRowIndex)
                {
                    // При клике мышкой прокручивать НЕ нужно
                    SelectRow(dataRowIndex, scrollToRow: false);  // false - не прокручивать
                    e.Handled = true;

                    // Устанавливаем фокус на ScrollViewer для обработки клавиатуры
                    _scrollViewer?.Focus();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в обработчике клика строки: {ex.Message}");
            }
        }

        /// <summary>
        /// Обработка клика по таблице (для снятия выделения)
        /// </summary>
        private void OnTableGridPointerPressed(object sender, PointerPressedEventArgs e)
        {
            // Если кликнули не по строке, снимаем выделение
            var source = e.Source as Control;
            if (source is Border border && border.Tag is int)
            {
                // Это строка, обработка будет в OnRowPointerPressed
                return;
            }

            ClearSelection();
            e.Handled = true;
        }

        /// <summary>
        /// Обработка клика по ScrollViewer
        /// </summary>
        private void OnScrollViewerPointerPressed(object sender, PointerPressedEventArgs e)
        {
            // Устанавливаем фокус на ScrollViewer
            _scrollViewer?.Focus();
        }

        /// <summary>
        /// Открытие формы ФП/ТК22 по F10
        /// </summary>
        private async void OpenFPTK22Form()
        {
            try
            {
                Console.WriteLine("F10 нажат - открытие формы FPTK22");

                // Создаем окно ФП
                var fptkWindow = new FPTK22();

                // Находим родительское окно для правильного позиционирования
                Window parentWindow = null;

                // Вариант 1: Через TopLevel
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel is Window currentWindow)
                {
                    parentWindow = currentWindow;
                }

                // Вариант 2: Через Application
                if (parentWindow == null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    parentWindow = desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
                }

                // Настройка размеров и поведения окна
                fptkWindow.Title = "ФП / ТК-22";
                fptkWindow.CanResize = true;
                fptkWindow.CanMaximize = true;
                fptkWindow.CanMinimize = true;
                fptkWindow.Width = 900;
                fptkWindow.Height = 700;
                fptkWindow.MinWidth = 600;
                fptkWindow.MinHeight = 500;

                // Позиционирование
                if (parentWindow != null)
                {
                    fptkWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    // Показываем как модальное окно (блокирует основную форму)
                    await fptkWindow.ShowDialog(parentWindow);
                }
                else
                {
                    fptkWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    fptkWindow.Show();
                }

                Console.WriteLine("✓ Форма FPTK22 открыта");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при открытии FPTK22: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                await MessageBox.Show($"Ошибка при открытии формы ФП: {ex.Message}");
            }
        }



        //        private async void ProcessInsertKey()
        //        {
        //            Console.WriteLine("Insert нажат - создание нового чека");

        //            try
        //            {

        //                // ✅ КУЛДАУН: 2 секунды после закрытия предыдущего чека
        //                if (DateTime.Now < _insertBlockedUntil)
        //                {
        //                    Console.WriteLine(
        //                        $"[Insert] Заблокировано до {_insertBlockedUntil:HH:mm:ss.fff}, " +
        //                        $"осталось {(int)(_insertBlockedUntil - DateTime.Now).TotalMilliseconds} мс");
        //                    return;
        //                }

        //                if (_isProcessingInsert)
        //                {
        //                    Console.WriteLine("Insert уже обрабатывается - пропускаем");
        //                    return;
        //                }

        //                _isProcessingInsert = true;

        //                // Проверка даты на компьютере
        //                if (DateTime.Now <= MainStaticClass.GetMinDateWork)
        //                {
        //                    await MessageBox.Show(
        //                        " У ВАС УСТАНОВЛЕНА НЕПРАВИЛЬНАЯ ДАТА НА КОМПЬЮТЕРЕ !!! ДАЛЬНЕЙШАЯ РАБОТА С ЧЕКАМИ НЕВОЗМОЖНА !!!",
        //                        "Проверка даты на компьютере",
        //                        MessageBoxButton.OK,
        //                        MessageBoxType.Error
        //                    );
        //                    return;
        //                }

        //                // Проверка версии ФН
        //                if (MainStaticClass.CashDeskNumber != 9)
        //                {
        //                    // ⚡ Стартовые проверки ФН теперь идут в фоне (после быстрого открытия
        //                    // списка чеков). Дожидаемся их завершения (до 2 минут), прежде чем
        //                    // обращаться к ФН — иначе возможен параллельный доступ к устройству.
        //                    Task<bool> fiscalInitDone = MainWindow.WaitForFiscalInitAsync();
        //                    bool initFinished = await Task.WhenAny(fiscalInitDone, Task.Delay(TimeSpan.FromMinutes(2))) == fiscalInitDone;
        //                    if (!initFinished)
        //                    {
        //                        await MessageBox.Show(
        //                            "Идёт проверка фискального регистратора (дольше 2 минут).\r\nПодождите немного и попробуйте создать чек ещё раз.",
        //                            "Проверка ФН",
        //                            MessageBoxButton.OK,
        //                            MessageBoxType.Info
        //                        );
        //                        return;
        //                    }

        //                    await MainWindow.FiscalDeviceGate.WaitAsync();
        //                    try
        //                    {
        //                        bool restart = false;
        //                        bool errors = false;
        //                        // ⚡ Обращение к ФН — вне UI-потока: интерфейс не замирает,
        //                        // даже если ФН отвечает медленно.
        //                        await Task.Run(() => MainStaticClass.check_version_fn(ref restart, ref errors));

        //                        if (errors) return;

        //                        if (restart)
        //                        {
        //                            await MessageBox.Show(
        //                                "У вас неверно была установлена версия ФН, НЕОБХОДИМ ПЕРЕЗАПУСК КАССОВОЙ ПРОГРАММЫ !!!",
        //                                "Проверка настройки ФН",
        //                                MessageBoxButton.OK,
        //                                MessageBoxType.Error
        //                            );
        //                            return;
        //                        }
        //                    }
        //                    finally
        //                    {
        //                        MainWindow.FiscalDeviceGate.Release();
        //                    }
        //                }

        //                // Проверка системы налогообложения
        //                if (MainStaticClass.SystemTaxation == 0)
        //                {
        //                    await MessageBox.Show(
        //                        "У вас не заполнена система налогообложения!\r\nСоздание и печать чеков невозможна!\r\nОБРАЩАЙТЕСЬ В БУХГАЛТЕРИЮ!"
        //                    );
        //                    return;
        //                }

        //                // Проверка на заполненность обязательных реквизитов
        //                if (!await AllIsFilled()) return;

        //                // Проверка кассира
        //                var txtCashier = this.FindControl<TextBox>("txtB_cashier");
        //                if (txtCashier == null || string.IsNullOrWhiteSpace(txtCashier.Text))
        //                {
        //                    await MessageBox.Show("Не заполнен кассир");
        //                    return;
        //                }

        //                // Проверка времени с ФН — вне UI-потока и под общим шлюзом ФН,
        //                // чтобы медленный регистратор не подвешивал окно при создании чека.
        //                await MainWindow.FiscalDeviceGate.WaitAsync();
        //                try
        //                {
        //                    await Task.Run(async () => await MainStaticClass.validate_date_time_with_fn(5, MainStaticClass.MainWindow));
        //                }
        //                finally
        //                {
        //                    MainWindow.FiscalDeviceGate.Release();
        //                }

        //                // Создаем окно для нового чека
        //                var checkWindow = new Cash_check();
        //                checkWindow.IsNewCheck = true;
        //                checkWindow.cashier = txtCashier.Text;
        //                checkWindow.OnFormLoaded();

        //                // Находим активное окно
        //                Window parentWindow = null;
        //                var topLevel = TopLevel.GetTopLevel(this);
        //                if (topLevel is Window currentWindow) parentWindow = currentWindow;

        //                if (parentWindow == null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        //                {
        //                    parentWindow = desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
        //                }

        //                // Настройка размеров окна чека
        //                if (parentWindow != null)
        //                {
        //                    double mainWidth = parentWindow.Bounds.Width;
        //                    double mainHeight = parentWindow.Bounds.Height;
        //                    bool parentHasDecorations = parentWindow.SystemDecorations != WindowDecorations.None;
        //                    bool checkHasDecorations = checkWindow.SystemDecorations != WindowDecorations.None;
        //                    const double titleBarHeight = 35;

        //                    if (parentHasDecorations && !checkHasDecorations)
        //                    {
        //                        checkWindow.Width = mainWidth;
        //                        checkWindow.Height = mainHeight + titleBarHeight;
        //                    }
        //                    else
        //                    {
        //                        checkWindow.Width = mainWidth;
        //                        checkWindow.Height = mainHeight;
        //                    }
        //                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        //                }
        //                else
        //                {
        //                    checkWindow.Width = 1200;
        //                    checkWindow.Height = 800;
        //                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        //                }

        //                checkWindow.Title = "Новый чек";
        //                checkWindow.CanResize = false;
        //                checkWindow.CanMaximize = false;
        //                checkWindow.CanMinimize = false;

        //                // Показываем окно
        //                // Пока открыт чек — новогодний снег останавливается; после закрытия чека — продолжается
        //                NyDecor?.Pause();
        //                try
        //                {
        //                    if (parentWindow != null)
        //                    {
        //#if DEBUG
        //                        // ВАРИАНТ ДЛЯ ОТЛАДКИ:
        //                        // Делаем окно модальным, но снимаем Topmost, чтобы студия была доступна.
        //                        // Либо делаем его не модальным, но Topmost, чтобы видеть его поверх студии.

        //                        // Способ А (Модальное, но "вежливое"):
        //                        checkWindow.Topmost = false;
        //                        await ModalWindowHelper.ShowModalWindow(parentWindow, checkWindow, _scrollViewer);

        //                        // Способ Б (Не модальное, но "поверх всего" - если нужно тыкать в студию во время показа):
        //                        // checkWindow.Topmost = true;
        //                        // checkWindow.Show(); 
        //                        // var tcs = new TaskCompletionSource<bool>();
        //                        // checkWindow.Closed += (s, e) => tcs.TrySetResult(true);
        //                        // await tcs.Task;
        //#else
        //        // ВАРИАНТ ДЛЯ РЕЛИЗА:
        //        await ModalWindowHelper.ShowModalWindow(parentWindow, checkWindow, _scrollViewer);
        //#endif
        //                    }
        //                    else
        //                    {
        //                        checkWindow.Show();
        //                        var tcs = new TaskCompletionSource<bool>();
        //                        checkWindow.Closed += (s, e) => tcs.TrySetResult(true);
        //                        await tcs.Task;
        //                    }
        //                    NyDecor?.Resume();
        //                }
        //                catch
        //                {
        //                    NyDecor?.Resume();
        //                    throw;
        //                }

        //                checkWindow = null;

        //                // Обновляем список документов строго после закрытия окна
        //                LoadDocuments();
        //                Console.WriteLine("Окно чека закрыто, список обновлен");

        //                // ✅ ДОПОЛНИТЕЛЬНО: Принудительный фокус на список для Linux XFCE
        //                // Это страховка на случай, если система попытается увести фокус на второй монитор
        //                await Task.Delay(50);
        //                if (_scrollViewer != null)
        //                {
        //                    // Ищем DataGrid или ListBox внутри ScrollViewer
        //                    var listControl = _scrollViewer.GetVisualDescendants()
        //                        .OfType<Control>()
        //                        .FirstOrDefault(c => c is DataGrid || c is ListBox);

        //                    if (listControl != null)
        //                    {
        //                        listControl.Focus();
        //                        Console.WriteLine($"Фокус принудительно возвращен на: {listControl.GetType().Name}");
        //                    }
        //                }
        //            }
        //            catch (Exception ex)
        //            {
        //                Console.WriteLine($"✗ Ошибка при создании нового чека: {ex.Message}");
        //                Console.WriteLine(ex.StackTrace);
        //                await MessageBox.Show($"Ошибка при создании нового чека: {ex.Message}");

        //            }
        //            finally
        //            {
        //                _isProcessingInsert = false;
        //                // ✅ Ставим кулдаун от момента закрытия окна
        //                _insertBlockedUntil = DateTime.Now.AddSeconds(InsertCooldownSeconds);
        //                Console.WriteLine($"[Insert] Кулдаун до {_insertBlockedUntil:HH:mm:ss.fff}");
        //            }
        //        }

        private async void ProcessInsertKey()
        {
            Console.WriteLine("Insert нажат - создание нового чека");

            // ✅ ПРОВЕРКИ — ВНЕ try. Их ранний return НЕ запускает finally,
            //    поэтому кулдаун не продлевается, а чужой флаг не сбрасывается.
            if (DateTime.Now < _insertBlockedUntil)
            {
                Console.WriteLine(
                    $"[Insert] Заблокировано до {_insertBlockedUntil:HH:mm:ss.fff}, " +
                    $"осталось {(int)(_insertBlockedUntil - DateTime.Now).TotalMilliseconds} мс");
                return;
            }

            if (_isProcessingInsert)
            {
                Console.WriteLine("Insert уже обрабатывается - пропускаем");
                return;
            }

            _isProcessingInsert = true;

            // <<< ИЗМЕНЕНО: кулдаун стартует от момента нажатия Insert,
            // а не от закрытия чека / обновления списка.
            // Стоит ПОСЛЕ обеих проверок: отбитые нажатия не продлевают блокировку.
            _insertBlockedUntil = DateTime.Now.AddSeconds(InsertCooldownSeconds);

            try
            {
                // Проверка даты на компьютере
                if (DateTime.Now <= MainStaticClass.GetMinDateWork)
                {
                    await MessageBox.Show(
                        " У ВАС УСТАНОВЛЕНА НЕПРАВИЛЬНАЯ ДАТА НА КОМПЬЮТЕРЕ !!! ДАЛЬНЕЙШАЯ РАБОТА С ЧЕКАМИ НЕВОЗМОЖНА !!!",
                        "Проверка даты на компьютере",
                        MessageBoxButton.OK,
                        MessageBoxType.Error
                    );
                    return;
                }

                // Проверка версии ФН
                if (MainStaticClass.CashDeskNumber != 9)
                {
                    // ⚡ Стартовые проверки ФН теперь идут в фоне (после быстрого открытия
                    // списка чеков). Дожидаемся их завершения (до 2 минут), прежде чем
                    // обращаться к ФН — иначе возможен параллельный доступ к устройству.
                    Task<bool> fiscalInitDone = MainWindow.WaitForFiscalInitAsync();
                    bool initFinished = await Task.WhenAny(fiscalInitDone, Task.Delay(TimeSpan.FromMinutes(2))) == fiscalInitDone;
                    if (!initFinished)
                    {
                        await MessageBox.Show(
                            "Идёт проверка фискального регистратора (дольше 2 минут).\r\nПодождите немного и попробуйте создать чек ещё раз.",
                            "Проверка ФН",
                            MessageBoxButton.OK,
                            MessageBoxType.Info
                        );
                        return;
                    }

                    await MainWindow.FiscalDeviceGate.WaitAsync();
                    try
                    {
                        bool restart = false;
                        bool errors = false;
                        // ⚡ Обращение к ФН — вне UI-потока: интерфейс не замирает,
                        // даже если ФН отвечает медленно.
                        await Task.Run(() => MainStaticClass.check_version_fn(ref restart, ref errors));

                        if (errors) return;

                        if (restart)
                        {
                            await MessageBox.Show(
                                "У вас неверно была установлена версия ФН, НЕОБХОДИМ ПЕРЕЗАПУСК КАССОВОЙ ПРОГРАММЫ !!!",
                                "Проверка настройки ФН",
                                MessageBoxButton.OK,
                                MessageBoxType.Error
                            );
                            return;
                        }
                    }
                    finally
                    {
                        MainWindow.FiscalDeviceGate.Release();
                    }
                }

                // Проверка системы налогообложения
                if (MainStaticClass.SystemTaxation == 0)
                {
                    await MessageBox.Show(
                        "У вас не заполнена система налогообложения!\r\nСоздание и печать чеков невозможна!\r\nОБРАЩАЙТЕСЬ В БУХГАЛТЕРИЮ!"
                    );
                    return;
                }

                // Проверка на заполненность обязательных реквизитов
                if (!await AllIsFilled()) return;

                // Проверка кассира
                var txtCashier = this.FindControl<TextBox>("txtB_cashier");
                if (txtCashier == null || string.IsNullOrWhiteSpace(txtCashier.Text))
                {
                    await MessageBox.Show("Не заполнен кассир");
                    return;
                }

                // Проверка времени с ФН — вне UI-потока и под общим шлюзом ФН,
                // чтобы медленный регистратор не подвешивал окно при создании чека.
                await MainWindow.FiscalDeviceGate.WaitAsync();
                try
                {
                    await Task.Run(async () => await MainStaticClass.validate_date_time_with_fn(5, MainStaticClass.MainWindow));
                }
                finally
                {
                    MainWindow.FiscalDeviceGate.Release();
                }

                // Создаем окно для нового чека
                var checkWindow = new Cash_check();
                checkWindow.IsNewCheck = true;
                checkWindow.cashier = txtCashier.Text;
                checkWindow.OnFormLoaded();

                // Находим активное окно
                Window parentWindow = null;
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel is Window currentWindow) parentWindow = currentWindow;

                if (parentWindow == null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    parentWindow = desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
                }

                // Настройка размеров окна чека
                if (parentWindow != null)
                {
                    double mainWidth = parentWindow.Bounds.Width;
                    double mainHeight = parentWindow.Bounds.Height;
                    bool parentHasDecorations = parentWindow.SystemDecorations != WindowDecorations.None;
                    bool checkHasDecorations = checkWindow.SystemDecorations != WindowDecorations.None;
                    const double titleBarHeight = 35;

                    if (parentHasDecorations && !checkHasDecorations)
                    {
                        checkWindow.Width = mainWidth;
                        checkWindow.Height = mainHeight + titleBarHeight;
                    }
                    else
                    {
                        checkWindow.Width = mainWidth;
                        checkWindow.Height = mainHeight;
                    }
                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                else
                {
                    checkWindow.Width = 1200;
                    checkWindow.Height = 800;
                    checkWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }

                checkWindow.Title = "Новый чек";
                checkWindow.CanResize = false;
                checkWindow.CanMaximize = false;
                checkWindow.CanMinimize = false;

                // Показываем окно
                // Пока открыт чек — новогодний снег останавливается; после закрытия чека — продолжается
                NyDecor?.Pause();
                try
                {
                    if (parentWindow != null)
                    {
#if DEBUG
                        // ВАРИАНТ ДЛЯ ОТЛАДКИ:
                        // Делаем окно модальным, но снимаем Topmost, чтобы студия была доступна.

                        // Способ А (Модальное, но "вежливое"):
                        checkWindow.Topmost = false;
                        await ModalWindowHelper.ShowModalWindow(parentWindow, checkWindow, _scrollViewer);
#else
                // ВАРИАНТ ДЛЯ РЕЛИЗА:
                await ModalWindowHelper.ShowModalWindow(parentWindow, checkWindow, _scrollViewer);
#endif
                    }
                    else
                    {
                        checkWindow.Show();
                        var tcs = new TaskCompletionSource<bool>();
                        checkWindow.Closed += (s, e) => tcs.TrySetResult(true);
                        await tcs.Task;
                    }
                    NyDecor?.Resume();
                }
                catch
                {
                    NyDecor?.Resume();
                    throw;
                }

                checkWindow = null;

                // Обновляем список документов строго после закрытия окна
                LoadDocuments();
                Console.WriteLine("Окно чека закрыто, список обновлен");

                // ✅ ДОПОЛНИТЕЛЬНО: Принудительный фокус на список для Linux XFCE
                // Это страховка на случай, если система попытается увести фокус на второй монитор
                await Task.Delay(50);
                if (_scrollViewer != null)
                {
                    // Ищем DataGrid или ListBox внутри ScrollViewer
                    var listControl = _scrollViewer.GetVisualDescendants()
                        .OfType<Control>()
                        .FirstOrDefault(c => c is DataGrid || c is ListBox);

                    if (listControl != null)
                    {
                        listControl.Focus();
                        Console.WriteLine($"Фокус принудительно возвращен на: {listControl.GetType().Name}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании нового чека: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                await MessageBox.Show($"Ошибка при создании нового чека: {ex.Message}");
            }
            finally
            {
                // <<< ИЗМЕНЕНО: кулдаун здесь больше НЕ ставится — он уже установлен
                // в момент нажатия (см. начало метода). Здесь только снимаем флаг.
                _isProcessingInsert = false;
                Console.WriteLine("[Insert] Флаг снят");
            }
        }

        private async Task<bool> AllIsFilled()
        {
            bool result = true;
            try
            {
                if (MainStaticClass.Nick_Shop.Trim().Length == 0)
                {
                    await MessageBox.Show("Не заполнен код магазина", "Проверка заполнения", MessageBoxButton.OK, MessageBoxType.Error);
                    return false;
                }
                if (MainStaticClass.CashDeskNumber == 0)
                {
                    await MessageBox.Show("Номер кассы не может быть ноль", "Проверка заполнения", MessageBoxButton.OK, MessageBoxType.Error);
                    return false;
                }
                if (MainStaticClass.Cash_Operator.Trim().Length == 0)
                {
                    await MessageBox.Show("Не заполнен Кассир", "Проверка заполнения", MessageBoxButton.OK, MessageBoxType.Error);
                    return false;
                }
            }
            catch (Exception ex)
            {
                await MessageBox.Show(" AllIsFilled " + ex.Message);
            }

            return result;
        }

        /// <summary>
        /// Глобальная обработка клавиатуры
        /// </summary>
        private void OnGlobalKeyDown(object sender, KeyEventArgs e)
        {
            Console.WriteLine($"Key pressed: {e.Key}");

            // Обработка Insert - работает ВЕЗДЕ на форме
            if (e.Key == Key.Insert)
            {
                ProcessInsertKey();
                e.Handled = true;
                return;
            }

            // 🔹 НОВОЕ: Обработка F10 - открытие формы ФП/ТК22
            if (e.Key == Key.F10)
            {
                OpenFPTK22Form();
                e.Handled = true;
                return;
            }

            // Проверяем, есть ли фокус в таблице
            bool isTableFocused = _scrollViewer?.IsFocused == true ||
                                 _tableGrid?.IsFocused == true ||
                                 IsChildFocused(_scrollViewer);


            if (!isTableFocused) return;

            switch (e.Key)
            {
                case Key.Up:
                    MoveSelectionUp();
                    e.Handled = true;
                    break;

                case Key.Down:
                    MoveSelectionDown();
                    e.Handled = true;
                    break;

                case Key.PageUp:
                    MovePageUp();
                    e.Handled = true;
                    break;

                case Key.PageDown:
                    MovePageDown();
                    e.Handled = true;
                    break;

                case Key.Enter:
                    ProcessSelectedItem();
                    e.Handled = true;
                    break;

                case Key.Escape:
                    ClearSelection();
                    e.Handled = true;
                    break;

                case Key.Home:
                    if (_checkItems.Count > 0)
                    {
                        // При Home прокручиваем к первой строке
                        SelectRow(0);
                    }
                    e.Handled = true;
                    break;

                case Key.End:
                    if (_checkItems.Count > 0)
                    {
                        // При End прокручиваем к последней строке
                        SelectRow(_checkItems.Count - 1);
                    }
                    e.Handled = true;
                    break;

                case Key.F5: // Добавьте F5 для обновления
                    LoadDocuments();
                    e.Handled = true;
                    break;
            }
        }

        /// <summary>
        /// Проверка, имеет ли дочерний элемент фокус
        /// </summary>
        private bool IsChildFocused(Control parent)
        {
            if (parent == null) return false;

            foreach (var child in parent.GetVisualChildren())
            {
                if (child is Control control && control.IsFocused)
                    return true;

                if (IsChildFocused(child as Control))
                    return true;
            }

            return false;
        }

        #endregion

        // /// <summary>
        // /// ✅ Асинхронная загрузка документов
        // /// </summary>
        // private async Task LoadDocumentsAsync()
        // {
        //     try
        //     {
        //         if (_isDisposed) return;
        //         Console.WriteLine("=== Асинхронная загрузка документов ===");
        //
        //         var checkBox = this.FindControl<CheckBox>("checkBox_show_3_last_checks");
        //         //var datePicker = this.FindControl<DatePicker>("dateTimePicker1");
        //
        //         if (checkBox == null)// || datePicker == null)
        //         {
        //             Console.WriteLine("✗ Контрол не найдены!");
        //             return;
        //         }
        //
        //         // Получаем параметры
        //         bool showLast3 = checkBox.IsChecked ?? false;
        //         DateTime selectedDate = _currentDate;//datePicker.SelectedDate?.DateTime ?? DateTime.Today;
        //
        //         Console.WriteLine($"Параметры: showLast3={showLast3}, date={selectedDate:yyyy-MM-dd}");
        //         
        //         var ordersCheckBox = this.FindControl<CheckBox>("checkBox_show_orders");
        //         bool showOrders = ordersCheckBox?.IsChecked ?? false;
        //         Console.WriteLine($"Параметры: showLast3={showLast3}, showOrders={showOrders}, date={selectedDate:yyyy-MM-dd}");
        //
        //         // ✅ ЗАГРУЖАЕМ ДАННЫЕ В ФОНОВОМ ПОТОКЕ
        //         var checkItems = await Task.Run(() =>
        //         {
        //             var items = new List<CheckItem>();
        //
        //             try
        //             {
        //                 Console.WriteLine("Загрузка данных из БД...");
        //                 using (var conn = MainStaticClass.NpgsqlConn())
        //                 {
        //                     conn.Open();
        //                     Console.WriteLine("✓ Соединение с БД установлено");
        //                     
        //                     string myQuery = @"
        //                         SELECT checks_header.its_deleted,
        //                                checks_header.date_time_write,
        //                                CASE 
        //                                    WHEN checks_header.client IS NULL 
        //                                         OR TRIM(checks_header.client) = '' 
        //                                    THEN NULL 
        //                                    ELSE clients.name 
        //                                END as client_name,
        //                                checks_header.cash,
        //                                checks_header.remainder,
        //                                checks_header.comment,
        //                                checks_header.its_print,
        //                                checks_header.check_type,
        //                                checks_header.document_number,
        //                                checks_header.its_print_p,
        //                                checks_header.extra,  -- ★★★ ДОБАВЛЕНО (было)
        //                                checks_header.order_state,   -- ★★★ ДОБАВЛЕНО
        //                                checks_header.order_id       -- ★★★ ДОБАВЛЕНО
        //                         FROM checks_header 
        //                         LEFT JOIN clients ON checks_header.client = clients.code 
        //                                          AND clients.code IS NOT NULL 
        //                                          AND TRIM(clients.code) <> ''
        //                         WHERE checks_header.date_time_write BETWEEN @startDate AND @endDate 
        //                           AND its_deleted < 2 
        //                         ORDER BY checks_header.date_time_write";
        //
        //                     if (showLast3)
        //                     {
        //                         myQuery += " DESC LIMIT 3";
        //                     }
        //
        //                     Console.WriteLine($"SQL запрос: {myQuery}");
        //
        //                     using (var command = new NpgsqlCommand(myQuery, conn))
        //                     {
        //                         command.Parameters.AddWithValue("@startDate", selectedDate);
        //                         command.Parameters.AddWithValue("@endDate", selectedDate.AddDays(1));
        //
        //                         using (var reader = command.ExecuteReader())
        //                         {
        //                             // 📋 Получаем ординалы один раз перед циклом - это эффективнее
        //                             var ordinals = new
        //                             {
        //                                 ItsDeleted = reader.GetOrdinal("its_deleted"),
        //                                 DateTimeWrite = reader.GetOrdinal("date_time_write"),
        //                                 ClientName = reader.GetOrdinal("client_name"), // ваш новый алиас
        //                                 Cash = reader.GetOrdinal("cash"),
        //                                 Remainder = reader.GetOrdinal("remainder"),
        //                                 Comment = reader.GetOrdinal("comment"),
        //                                 ItsPrint = reader.GetOrdinal("its_print"),
        //                                 CheckType = reader.GetOrdinal("check_type"),
        //                                 DocumentNumber = reader.GetOrdinal("document_number"),
        //                                 ItsPrintP = reader.GetOrdinal("its_print_p"),
        //                                 Extra = reader.GetOrdinal("extra")
        //                             };
        //
        //                             int count = 0;
        //                             while (reader.Read())
        //                             {
        //                                 count++;
        //                                 Console.WriteLine($"Чтение строки {count}...");
        //
        //                                 var checkItem = new CheckItem();
        //
        //                                 // 0. its_deleted - numeric/decimal
        //                                 checkItem.ItsDeleted = reader.IsDBNull(ordinals.ItsDeleted)
        //                                     ? 0
        //                                     : Convert.ToDecimal(reader.GetValue(ordinals.ItsDeleted));
        //
        //                                 // 1. date_time_write - timestamp
        //                                 checkItem.DateTimeWrite = reader.IsDBNull(ordinals.DateTimeWrite)
        //                                     ? DateTime.MinValue
        //                                     : reader.GetDateTime(ordinals.DateTimeWrite);
        //
        //                                 // 2. client_name - text/varchar (может быть NULL)
        //                                 checkItem.ClientName = reader.IsDBNull(ordinals.ClientName)
        //                                     ? ""
        //                                     : reader.GetString(ordinals.ClientName).Trim();
        //
        //                                 // 3. cash - numeric/decimal
        //                                 checkItem.Cash = reader.IsDBNull(ordinals.Cash)
        //                                     ? 0
        //                                     : Convert.ToDecimal(reader.GetValue(ordinals.Cash));
        //
        //                                 // 4. remainder - numeric/decimal
        //                                 checkItem.Remainder = reader.IsDBNull(ordinals.Remainder)
        //                                     ? 0
        //                                     : Convert.ToDecimal(reader.GetValue(ordinals.Remainder));
        //
        //                                 // 5. comment - text/varchar
        //                                 checkItem.Comment = reader.IsDBNull(ordinals.Comment)
        //                                     ? ""
        //                                     : reader.GetString(ordinals.Comment).Trim();
        //
        //                                 // 6. its_print - boolean
        //                                 checkItem.ItsPrint = reader.IsDBNull(ordinals.ItsPrint)
        //                                     ? false
        //                                     : Convert.ToBoolean(reader.GetValue(ordinals.ItsPrint));
        //
        //                                 // 7. check_type - smallint (0,1,2)
        //                                 if (!reader.IsDBNull(ordinals.CheckType))
        //                                 {
        //                                     object checkTypeObj = reader.GetValue(ordinals.CheckType);
        //                                     checkItem.CheckType = checkTypeObj switch
        //                                     {
        //                                         short s => s switch { 0 => "Продажа", 1 => "Возврат", 2 => "Коррекция", _ => $"Неизвестно ({s})" },
        //                                         int i => i switch { 0 => "Продажа", 1 => "Возврат", 2 => "Коррекция", _ => $"Неизвестно ({i})" },
        //                                         _ => "Неизвестно"
        //                                     };
        //                                 }
        //                                 else
        //                                 {
        //                                     checkItem.CheckType = "Неизвестно";
        //                                 }
        //
        //                                 // 8. document_number - bigint/numeric/varchar
        //                                 if (!reader.IsDBNull(ordinals.DocumentNumber))
        //                                 {
        //                                     checkItem.DocumentNumber = reader.GetValue(ordinals.DocumentNumber) switch
        //                                     {
        //                                         long l => l.ToString(),
        //                                         int i => i.ToString(),
        //                                         decimal d => d.ToString("F0"),
        //                                         object o => o.ToString(),
        //                                         _ => ""
        //                                     };
        //                                 }
        //                                 else
        //                                 {
        //                                     checkItem.DocumentNumber = "";
        //                                 }
        //
        //                                 // 9. its_print_p - boolean
        //                                 checkItem.ItsPrintP = reader.IsDBNull(ordinals.ItsPrintP)
        //                                     ? false
        //                                     : Convert.ToBoolean(reader.GetValue(ordinals.ItsPrintP));
        //
        //                                 checkItem.Extra = reader.IsDBNull(ordinals.Extra)
        //                                     ? false
        //                                     : Convert.ToBoolean(reader.GetValue(ordinals.Extra));
        //
        //                                 items.Add(checkItem);
        //                                 Console.WriteLine($"  - Чек #{checkItem.DocumentNumber}: {checkItem.ClientName}, сумма: {checkItem.Cash}");
        //                             }
        //                             Console.WriteLine($"✓ Прочитано {count} строк из БД");
        //                         }
        //                     }
        //                 }
        //                 Console.WriteLine($"✓ Загружено {items.Count} записей из БД");
        //             }
        //             catch (Exception ex)
        //             {
        //                 Console.WriteLine($"✗ Ошибка при загрузке из БД: {ex.Message}");
        //                 Console.WriteLine(ex.StackTrace);
        //             }
        //
        //             return items;
        //         });
        //
        //         // ✅ ОБНОВЛЯЕМ UI В UI ПОТОКЕ
        //         await Dispatcher.UIThread.InvokeAsync(() =>
        //         {
        //             try
        //             {
        //                 Console.WriteLine($"Обновление таблицы с {checkItems.Count} записями");
        //
        //                 if (checkItems.Count == 0)
        //                 {
        //                     Console.WriteLine("⚠ Нет данных для отображения");
        //                     ClearTable();
        //                     AddMessageRow("Нет данных за выбранную дату");
        //                     return;
        //                 }
        //
        //                 ClearTable();
        //
        //                 for (int i = 0; i < checkItems.Count; i++)
        //                 {
        //                     _checkItems.Add(checkItems[i]);
        //                     AddRowToTable(checkItems[i], i);
        //                 }
        //
        //                 Console.WriteLine($"✓ Таблица обновлена: {_checkItems.Count} записей");
        //
        //                 // Автоматически выделяем первую строку
        //                 if (_checkItems.Count > 0)
        //                 {
        //                     SelectRow(0);
        //                 }
        //
        //                 // Прокручиваем к началу
        //                 if (_scrollViewer != null)
        //                 {
        //                     Dispatcher.UIThread.InvokeAsync(() =>
        //                     {
        //                         _scrollViewer.ScrollToHome();
        //                     }, DispatcherPriority.Background);
        //                 }
        //             }
        //             catch (Exception ex)
        //             {
        //                 Console.WriteLine($"✗ Ошибка при обновлении таблицы: {ex.Message}");
        //                 Console.WriteLine(ex.StackTrace);
        //             }
        //         }, DispatcherPriority.Background);
        //
        //         Console.WriteLine($"✓ Асинхронная загрузка завершена: {checkItems.Count} записей");
        //         RestoreFocusAfterLoad();
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"✗ Ошибка в LoadDocumentsAsync: {ex.Message}");
        //         await MessageBox.Show($"Ошибка загрузки: {ex.Message}");
        //     }
        // }

        /// <summary>
        /// ✅ Асинхронная загрузка документов
        /// </summary>
        private async Task LoadDocumentsAsync()
        {
            try
            {
                if (_isDisposed) return;
                Console.WriteLine("=== Асинхронная загрузка документов ===");

                var checkBox = this.FindControl<CheckBox>("checkBox_show_3_last_checks");
                //var datePicker = this.FindControl<DatePicker>("dateTimePicker1");

                if (checkBox == null) // || datePicker == null)
                {
                    Console.WriteLine("✗ Контрол не найдены!");
                    return;
                }

                // Получаем параметры
                bool showLast3 = checkBox.IsChecked ?? false;
                DateTime selectedDate = _currentDate; //datePicker.SelectedDate?.DateTime ?? DateTime.Today;

                // ==== Интернет-заказ: галочка заказов ====
                // Читаем ДО Task.Run — контролы доступны только в UI-потоке
                var ordersCheckBox = this.FindControl<CheckBox>("checkBox_show_orders");
                bool showOrders = ordersCheckBox?.IsChecked ?? false;

                Console.WriteLine(
                    $"Параметры: showLast3={showLast3}, showOrders={showOrders}, date={selectedDate:yyyy-MM-dd}");

                // ==== Интернет-заказ: WHERE ветвится по галочке ====
                string whereClause = showOrders
                    ? // ВКЛ: ТОЛЬКО заказы — все ожидающие (любая дата) + выполненные сегодня.
                      // Обычные чеки в этом режиме не отображаются (ТЗ).
                      @"WHERE ((order_state = 1 AND its_deleted = 2)
                             OR (order_state = 2 AND its_deleted = 0 AND date_time_write >= CURRENT_DATE))"
                    : // ВЫКЛ: все чеки за дату; выполненные заказы (its_deleted=0) проходят как обычные.
                      @"WHERE checks_header.date_time_write BETWEEN @startDate AND @endDate
                             AND its_deleted < 2";

                // ==== Сортировка: по ТЗ «сначала дата-время, потом номер документа» ====
                string orderByClause = (showLast3 && !showOrders)
                    ? // режим «3 последних» — как было; с заказами лимит несовместим
                      // (DESC взял бы сначала заказы с 23:59:59 и вытеснил обычные чеки)
                    @" ORDER BY checks_header.date_time_write DESC LIMIT 3"
                    : @" ORDER BY checks_header.date_time_write, checks_header.document_number";

                string myQuery = @"
                SELECT checks_header.its_deleted,
                       checks_header.date_time_write,
                       CASE 
                           WHEN checks_header.client IS NULL 
                                OR TRIM(checks_header.client) = '' 
                           THEN NULL 
                           ELSE clients.name 
                       END as client_name,
                       checks_header.cash,
                       checks_header.remainder,
                       checks_header.comment,
                       checks_header.its_print,
                       checks_header.check_type,
                       checks_header.document_number,
                       checks_header.its_print_p,
                       checks_header.extra,
                       checks_header.order_state,
                       checks_header.order_id
                FROM checks_header 
                LEFT JOIN clients ON checks_header.client = clients.code 
                                 AND clients.code IS NOT NULL 
                                 AND TRIM(clients.code) <> ''
                " + whereClause + orderByClause;

                Console.WriteLine($"SQL запрос: {myQuery}");

                // ✅ ЗАГРУЖАЕМ ДАННЫЕ В ФОНОВОМ ПОТОКЕ
                var swDb = System.Diagnostics.Stopwatch.StartNew(); // ⚡ замер чтения БД
                var checkItems = await Task.Run(() =>
                {
                    var items = new List<CheckItem>();

                    try
                    {
                        Console.WriteLine("Загрузка данных из БД...");
                        using (var conn = MainStaticClass.NpgsqlConn())
                        {
                            conn.Open();
                            Console.WriteLine("✓ Соединение с БД установлено");

                            using (var command = new NpgsqlCommand(myQuery, conn))
                            {
                                command.Parameters.AddWithValue("@startDate", selectedDate);
                                command.Parameters.AddWithValue("@endDate", selectedDate.AddDays(1));

                                using (var reader = command.ExecuteReader())
                                {
                                    // 📋 Получаем ординалы один раз перед циклом - это эффективнее
                                    var ordinals = new
                                    {
                                        ItsDeleted = reader.GetOrdinal("its_deleted"),
                                        DateTimeWrite = reader.GetOrdinal("date_time_write"),
                                        ClientName = reader.GetOrdinal("client_name"),
                                        Cash = reader.GetOrdinal("cash"),
                                        Remainder = reader.GetOrdinal("remainder"),
                                        Comment = reader.GetOrdinal("comment"),
                                        ItsPrint = reader.GetOrdinal("its_print"),
                                        CheckType = reader.GetOrdinal("check_type"),
                                        DocumentNumber = reader.GetOrdinal("document_number"),
                                        ItsPrintP = reader.GetOrdinal("its_print_p"),
                                        Extra = reader.GetOrdinal("extra"),
                                        OrderState = reader.GetOrdinal("order_state"),
                                        OrderId = reader.GetOrdinal("order_id")
                                    };

                                    int count = 0;
                                    while (reader.Read())
                                    {
                                        count++;

                                        var checkItem = new CheckItem();

                                        // 0. its_deleted - numeric/decimal
                                        checkItem.ItsDeleted = reader.IsDBNull(ordinals.ItsDeleted)
                                            ? 0
                                            : Convert.ToDecimal(reader.GetValue(ordinals.ItsDeleted));

                                        // 1. date_time_write - timestamp
                                        checkItem.DateTimeWrite = reader.IsDBNull(ordinals.DateTimeWrite)
                                            ? DateTime.MinValue
                                            : reader.GetDateTime(ordinals.DateTimeWrite);

                                        // 2. client_name - text/varchar (может быть NULL)
                                        checkItem.ClientName = reader.IsDBNull(ordinals.ClientName)
                                            ? ""
                                            : reader.GetString(ordinals.ClientName).Trim();

                                        // 3. cash - numeric/decimal
                                        checkItem.Cash = reader.IsDBNull(ordinals.Cash)
                                            ? 0
                                            : Convert.ToDecimal(reader.GetValue(ordinals.Cash));

                                        // 4. remainder - numeric/decimal
                                        checkItem.Remainder = reader.IsDBNull(ordinals.Remainder)
                                            ? 0
                                            : Convert.ToDecimal(reader.GetValue(ordinals.Remainder));

                                        // 5. comment - text/varchar
                                        checkItem.Comment = reader.IsDBNull(ordinals.Comment)
                                            ? ""
                                            : reader.GetString(ordinals.Comment).Trim();

                                        // 6. its_print - boolean
                                        checkItem.ItsPrint = reader.IsDBNull(ordinals.ItsPrint)
                                            ? false
                                            : Convert.ToBoolean(reader.GetValue(ordinals.ItsPrint));

                                        // 7. check_type - smallint (0,1,2)
                                        if (!reader.IsDBNull(ordinals.CheckType))
                                        {
                                            object checkTypeObj = reader.GetValue(ordinals.CheckType);
                                            checkItem.CheckType = checkTypeObj switch
                                            {
                                                short s => s switch
                                                {
                                                    0 => "Продажа",
                                                    1 => "Возврат",
                                                    2 => "Коррекция",
                                                    _ => $"Неизвестно ({s})"
                                                },
                                                int i => i switch
                                                {
                                                    0 => "Продажа",
                                                    1 => "Возврат",
                                                    2 => "Коррекция",
                                                    _ => $"Неизвестно ({i})"
                                                },
                                                _ => "Неизвестно"
                                            };
                                        }
                                        else
                                        {
                                            checkItem.CheckType = "Неизвестно";
                                        }

                                        // 8. document_number
                                        if (!reader.IsDBNull(ordinals.DocumentNumber))
                                        {
                                            checkItem.DocumentNumber = reader.GetValue(ordinals.DocumentNumber) switch
                                            {
                                                long l => l.ToString(),
                                                int i => i.ToString(),
                                                decimal d => d.ToString("F0"),
                                                object o => o.ToString(),
                                                _ => ""
                                            };
                                        }
                                        else
                                        {
                                            checkItem.DocumentNumber = "";
                                        }

                                        // 9. its_print_p - boolean
                                        checkItem.ItsPrintP = reader.IsDBNull(ordinals.ItsPrintP)
                                            ? false
                                            : Convert.ToBoolean(reader.GetValue(ordinals.ItsPrintP));

                                        checkItem.Extra = reader.IsDBNull(ordinals.Extra)
                                            ? false
                                            : Convert.ToBoolean(reader.GetValue(ordinals.Extra));

                                        // ==== Интернет-заказ ====
                                        checkItem.OrderState = reader.IsDBNull(ordinals.OrderState)
                                            ? OrderState.NotOrder
                                            : (OrderState)Convert.ToInt16(reader.GetValue(ordinals.OrderState));

                                        checkItem.OrderId = reader.IsDBNull(ordinals.OrderId)
                                            ? 0
                                            : Convert.ToInt64(reader.GetValue(ordinals.OrderId));

                                        items.Add(checkItem);
                                    }

                                    Console.WriteLine($"✓ Прочитано {count} строк из БД");
                                }
                            }
                        }

                        Console.WriteLine($"✓ Загружено {items.Count} записей из БД");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"✗ Ошибка при загрузке из БД: {ex.Message}");
                        Console.WriteLine(ex.StackTrace);
                    }

                    return items;
                });

                swDb.Stop();
                Console.WriteLine($"[STOPWATCH] Чтение БД (список чеков): {swDb.ElapsedMilliseconds} мс");

                // ⚡ ОБНОВЛЯЕМ UI: приоритет Normal вместо Background — строки таблицы
                // рисуются сразу после прихода данных, а не в самом конце очереди диспетчера.
                // Порциями по 25 строк: первая порция появляется мгновенно,
                // остальные подмешиваются, не блокируя UI-поток.
                if (checkItems.Count == 0)
                {
                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        if (_isDisposed) return;
                        Console.WriteLine("⚠ Нет данных для отображения");
                        ClearTable();
                        AddMessageRow(showOrders ? "Нет заказов" : "Нет данных за выбранную дату");
                    }, DispatcherPriority.Normal);
                }
                else
                {
                    if (_isDisposed) return;

                    // Очищаем таблицу (в т.ч. строку "ЗАГРУЗКА ИЗ БАЗЫ ДАННЫХ") перед добавлением строк
                    ClearTable();

                    var swRender = System.Diagnostics.Stopwatch.StartNew();
                    bool firstRowSelected = false;
                    const int RowsPerBatch = 25; // порция строк на один проход диспетчера

                    for (int start = 0; start < checkItems.Count; start += RowsPerBatch)
                    {
                        int batchStart = start;
                        int batchEnd = Math.Min(start + RowsPerBatch, checkItems.Count);

                        await Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            if (_isDisposed) return;

                            try
                            {
                                for (int i = batchStart; i < batchEnd; i++)
                                {
                                    _checkItems.Add(checkItems[i]);
                                    AddRowToTable(checkItems[i], i);
                                }

                                // Первая порция — сразу выделяем первую строку,
                                // кассир видит готовый список, не дожидаясь остальных порций
                                if (!firstRowSelected && _checkItems.Count > 0)
                                {
                                    firstRowSelected = true;
                                    SelectRow(0);
                                }
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"✗ Ошибка при добавлении строк таблицы: {ex.Message}");
                                Console.WriteLine(ex.StackTrace);
                            }
                        }, DispatcherPriority.Normal);
                    }

                    swRender.Stop();
                    Console.WriteLine($"✓ Таблица обновлена: {checkItems.Count} записей за {swRender.ElapsedMilliseconds} мс");

                    // Прокручиваем к началу
                    if (_scrollViewer != null)
                    {
                        Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            if (!_isDisposed) _scrollViewer.ScrollToHome();
                        }, DispatcherPriority.Background);
                    }
                }

                Console.WriteLine($"✓ Асинхронная загрузка завершена: {checkItems.Count} записей");
                RestoreFocusAfterLoad();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в LoadDocumentsAsync: {ex.Message}");
                await MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }


        /// <summary>
        /// Восстановление фокуса после загрузки данных
        /// </summary>
        private void RestoreFocusAfterLoad()
        {
            try
            {
                Console.WriteLine("Восстановление фокуса после загрузки данных...");

                // Останавливаем предыдущий таймер, если он был
                if (_focusTimer != null)
                {
                    _focusTimer.Stop();
                }

                _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };

                _focusTimer.Tick += (s, e) =>
                {
                    try
                    {
                        // ✅ Проверяем флаг перед любыми действиями
                        if (_isDisposed) return;

                        _focusTimer.Stop();
                        this.Focus();

                        if (_scrollViewer != null && !_isDisposed)
                        {
                            _scrollViewer.Focus();
                            Console.WriteLine("✓ Фокус установлен на ScrollViewer");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"✗ Ошибка в тике таймера фокуса: {ex.Message}");
                    }
                };

                _focusTimer.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Критическая ошибка при восстановлении фокуса: {ex.Message}");
            }
        }

        /// <summary>
        /// Упрощенная принудительная установка фокуса
        /// </summary>
        public void ForceFocusToTable()
        {
            try
            {
                Console.WriteLine("Принудительная установка фокуса на таблицу...");

                // Простой подход: сначала на UserControl, потом на ScrollViewer
                this.Focus();

                if (_scrollViewer != null)
                {
                    _scrollViewer.Focus();
                }

                Console.WriteLine("✓ Фокус установлен");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при установке фокуса: {ex.Message}");
            }
        }



        /// <summary>
        /// Добавление строки с сообщением (если нет данных)
        /// </summary>
        private void AddMessageRow(string message)
        {
            try
            {
                // Добавляем строку для сообщения
                _tableGrid.RowDefinitions.Add(new RowDefinition(30, GridUnitType.Pixel));

                // Создаем TextBlock с сообщением
                var messageText = new TextBlock
                {
                    Text = message,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontStyle = FontStyle.Italic,
                    Foreground = Brushes.Gray
                };

                Grid.SetColumnSpan(messageText, 11);
                Grid.SetRow(messageText, _currentRow);
                _tableGrid.Children.Add(messageText);

                _currentRow++;
                Console.WriteLine($"✓ Добавлено сообщение: {message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении сообщения: {ex.Message}");
            }
        }

        #region Обработчики событий кнопок

        private void InitializeEvents()
        {
            try
            {
                // ✅ Подписываемся на изменение размера контрола
                this.SizeChanged += (s, e) =>
                {
                    UpdateTableScaling();
                };

                var button1 = this.FindControl<Button>("button1");
                if (button1 != null)
                {
                    button1.Click += Button1_Click;
                }

                var fillButton = this.FindControl<Button>("fill");
                if (fillButton != null)
                {
                    fillButton.Click += Fill_Click;
                }

                var checkBox = this.FindControl<CheckBox>("checkBox_show_3_last_checks");
                if (checkBox != null)
                {
                    checkBox.Click += CheckBox_show_3_last_checks_Click;
                }

                var ordersCheckBox = this.FindControl<CheckBox>("checkBox_show_orders");
                if (ordersCheckBox != null)
                {
                    ordersCheckBox.Click += CheckBox_show_orders_Click;
                }

                var updateButton = this.FindControl<Button>("btn_update_status_send");
                if (updateButton != null)
                {
                    updateButton.Click += Btn_update_status_send_Click;
                }

                var checkActionsButton = this.FindControl<Button>("btn_check_actions");
                if (checkActionsButton != null)
                {
                    checkActionsButton.Click += Btn_check_actions_Click;
                }

                var image = this.FindControl<Image>("pictureBox_get_update_program");
                if (image != null)
                {
                    image.DoubleTapped += PictureBox_get_update_program_DoubleTapped;
                }

                Console.WriteLine("✓ События инициализированы");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при инициализации событий: {ex.Message}");
            }
        }

        private void Button1_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Кнопка 'Закрыть' (нижняя) нажата");

            // Вызываем событие закрытия
            RequestClose?.Invoke(this, EventArgs.Empty);

            // Также можно закрыть родительское окно (если открыто отдельно)
            var parentWindow = this.FindAncestorOfType<Window>();
            parentWindow?.Close();
        }

        private void Fill_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Кнопка 'Заполнить' нажата");
            LoadDocuments();
        }

        private void CheckBox_show_3_last_checks_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Чекбокс '3' нажат");
            LoadDocuments();
        }

        /// <summary>
        /// Интернет-заказ: переключение режима отображения (чеки / чеки+заказы)
        /// </summary>
        private async void CheckBox_show_orders_Click(object? sender, RoutedEventArgs e)
        {
            await LoadDocumentsAsync();
        }

        private async void Btn_update_status_send_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Кнопка 'Обновить' нажата");

            // ✅ Проверка перед операцией
            if (_isDisposed) return;

            try
            {
                MainStaticClass.Last_Write_Check = DateTime.Now;

                var sdsp = new SendDataOnSalesPortions();
                await sdsp.send_sales_data_Click(null, null);
                Console.WriteLine("✓ Данные о продажах отправлены");

                // ✅ await вместо fire-and-forget
                await Task.Run(() => GetStatusSendDocument());

                Console.WriteLine("✓ Обновление статуса завершено");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении статуса: {ex.Message}");

                // ✅ Безопасное обновление ошибки
                if (!_isDisposed)
                {
                    await Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        if (!_isDisposed && _txtStatusBox != null)
                        {
                            _txtStatusBox.Text = $"⚠ Ошибка: {ex.Message}";
                        }
                    });
                }
            }
        }

        private void Btn_check_actions_Click(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Кнопка 'ПРОВЕРКА АКЦИЙ' нажата");

            try
            {
                // Создаем и показываем форму проверки акций
                var verifyActionsForm = new VerifyActions();

                // Находим родительское окно для правильного позиционирования
                Window parentWindow = null;

                // Вариант 1: Через TopLevel
                var topLevel = TopLevel.GetTopLevel(this);
                if (topLevel is Window currentWindow)
                {
                    parentWindow = currentWindow;
                }

                // Вариант 2: Через Application
                if (parentWindow == null && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                {
                    parentWindow = desktop.MainWindow ?? desktop.Windows.FirstOrDefault();
                }

                // Настройка окна
                verifyActionsForm.Title = "Проверка акций";
                verifyActionsForm.WindowStartupLocation = WindowStartupLocation.CenterScreen;

                // Управление поведением окна:
                verifyActionsForm.CanResize = true;
                verifyActionsForm.CanMaximize = true;
                verifyActionsForm.CanMinimize = true;

                // Можно установить минимальный размер окна
                verifyActionsForm.MinWidth = 400;
                verifyActionsForm.MinHeight = 300;

                // Размер окна по умолчанию
                verifyActionsForm.Width = 800;
                verifyActionsForm.Height = 600;

                // Подписываемся на события закрытия окна
                verifyActionsForm.Closed += (s, args) =>
                {
                    Console.WriteLine("Окно проверки акций закрыто");
                };

                // Показываем окно
                if (parentWindow != null)
                {
                    verifyActionsForm.Show();
                }
                else
                {
                    verifyActionsForm.Show();
                }

                Console.WriteLine("✓ Форма проверки акций открыта");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при открытии формы проверки акций: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
        }

        private void PictureBox_get_update_program_DoubleTapped(object sender, RoutedEventArgs e)
        {
            Console.WriteLine("Картинка двойной клик");
        }

        #endregion

        /// <summary>
        /// Загрузка документов (синхронный метод для обратной совместимости)
        /// </summary>
        public async void LoadDocuments()
        {
            await LoadDocumentsAsync();
        }
    }
}
