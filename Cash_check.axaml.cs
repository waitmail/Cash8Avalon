using Atol.Drivers10.Fptr;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using AtolConstants = Atol.Drivers10.Fptr.Constants;


namespace Cash8Avalon
{
    /// <summary>
    /// Состояние чека-заказа. Хранится в checks.order_state (smallint).
    /// </summary>
    public enum OrderState : short
    {
        /// <summary>Обычный чек (не интернет-заказ)</summary>
        NotOrder = 0,

        /// <summary>Ожидающий (невыполненный) заказ</summary>
        Waiting = 1,

        /// <summary>Выполненный (оплаченный) заказ</summary>
        Done = 2
    }

    public class PaymentSnapshot
    {
        public decimal CashMoney { get; set; }
        public decimal NonCashMoney { get; set; }
        public decimal CertificateMoney { get; set; }
        public decimal BonusMoney { get; set; }
        public decimal TotalSumAtDiscount { get; set; }
        public DateTime CreatedAt { get; set; }

        public override string ToString()
        {
            return
                $"Нал: {CashMoney:F2}, Карта: {NonCashMoney:F2}, Серт: {CertificateMoney:F2}, Итого: {TotalSumAtDiscount:F2}";
        }
    }

    public partial class Cash_check : Window
    {
        // Класс Requisite1260 теперь внутри класса Cash_check
        public class Requisite1260
        {
            public string? req1262 { get; set; }
            public string? req1263 { get; set; }
            public string? req1264 { get; set; }
            public string? req1265 { get; set; }
        }

        private bool _isPayFormOpening = false;

        public PaymentSnapshot LastPaymentSnapshot { get; set; }

        //private Panel _modalOverlay;
        //private Window _activeDialog;

        // Модели данных
        public Dictionary<string, uint> cdn_markers_result_check = new Dictionary<string, uint>();
        public Dictionary<string, Requisite1260> verifyCDN = new Dictionary<string, Requisite1260>();
        public bool enable_delete = false;
        public string recharge_note = "";
        public List<int> action_num_doc = new List<int>();

        private bool selection_goods = false;
        public bool have_action = false;
        private StringBuilder print_string = new StringBuilder();
        public int to_print_certainly = 0;
        public int to_print_certainly_p = 0;

        public bool closing = true;

        //public bool inpun_action_barcode = false;
        public ArrayList action_barcode_list = new ArrayList();
        public ArrayList action_barcode_bonus_list = new ArrayList();
        private double discount = 0;
        private Pay pay_form;
        public Int64 numdoc = 0;
        private bool inpun_client_barcode = false;
        public bool IsNewCheck = true;
        public string date_time_write = "";
        public string p_sum_pay = "";
        public string p_sum_doc = "";
        public string p_remainder = "";
        public string p_discount = "0";

        public HttpWebRequest request = null;

        //Thread workerThread = null;
        private DateTime start_action = DateTime.Now;

        private DataTable table = new DataTable();

        public string cashier = "";
        public int added_bonus_when_replacing_card = 0;
        public decimal bonuses_it_is_written_off = 0;
        public int bonus_total_centr = 0;
        public int return_bonus = 0;
        public int client_barcode_scanned = 0;
        public bool it_is_possible_to_write_off_bonuses = false;
        public string id_transaction = "";
        private string id_transaction_sale = "";

        public int bonuses_it_is_counted = 0;

        //public string qr_code = "";
        public string id_sale = "";
        public string phone_client = "";
        private string code_bonus_card = "";
        public string spendAllowed = "";
        public string message_processing = "";
        public bool change_bonus_card = false;
        public string id_transaction_terminal = "";
        public string code_authorization_terminal = "";
        public string sale_id_transaction_terminal = "";
        public string sale_code_authorization_terminal = "";
        public DateTime sale_date;
        public int print_to_button = 0;

        public string guid = "";

        //private string guid1 = "";
        public string guid_sales = "";
        public string tax_order = "";
        public bool external_fix = false;
        public decimal sale_non_cash_money = 0m;
        public decimal sale_cash_money = 0m;
        public decimal sale_sertificate_money = 0m;
        public bool payment_by_sbp = false;
        public bool payment_by_sbp_sales = false;

        public event EventHandler Loaded;

        private readonly List<DispatcherTimer> _activeTimers = new List<DispatcherTimer>();
        private bool _isDisposed = false;

        public bool reopened = false;
        public bool print_promo_picture = false;
        public bool PrintFailed = false;



        List<int> qr_code_lenght = new List<int>();

        // Временно отключаем Keeper для отладки
        private bool _isFocusKeeperEnabled = false;

        // Событие для закрытия формы
        //public event EventHandler Closed;

        // Контролы
        public Button BtnFillOnSales { get; private set; }
        public ComboBox CheckType { get; private set; }
        public TextBox NumCash { get; private set; }
        public TextBox User { get; private set; }
        public TextBox Client { get; private set; }
        //public TextBox ClientBarcodeOrPhone { get; private set; }
        public TextBox NumSales { get; private set; }
        public TextBox InputSearchProduct { get; private set; }
        public Button Pay { get; private set; }
        public TextBox Comment { get; private set; }
        public TextBox LastTovar { get; private set; }


        // Добавьте в поля класса Cash_check
        //private TextBlock statusText;



        // Контролы TabItems
        private TabItem _tabProducts;
        private TabItem _tabCertificates;

        // Поля для Grid товаров
        private ScrollViewer _productsScrollViewer;
        private Grid _productsTableGrid;
        private Grid _headerGrid; // <-- ДОБАВИТЬ ЭТО
        private int _productsCurrentRow = 0; // ИЗМЕНИТЬ на 0 (раньше было 1)

        // Поля для Grid сертификатов
        private ScrollViewer _certificatesScrollViewer;
        private Grid _certificatesTableGrid;
        private int _certificatesCurrentRow = 1;

        // Константы для визуальных эффектов
        private static readonly IBrush QUANTITY_INCREASE_COLOR = Brushes.LimeGreen;
        private static readonly IBrush QUANTITY_DECREASE_COLOR = Brushes.Gold; // Желтый для уменьшения
        private static readonly IBrush QUANTITY_MINIMUM_COLOR = Brushes.Red; // Красный для мин. количества
        private static readonly IBrush QUANTITY_ERROR_COLOR = Brushes.OrangeRed;

        // В классе Cash_check добавьте константу
        private const int PRODUCT_FONT_SIZE = 18; // Единый размер шрифта для всех товаров


        // Таймер удержания фокуса
        private DispatcherTimer _focusKeeperTimer;

        // Для дебанса (защиты от частых срабатываний)
        private DateTime _lastFocusRestore = DateTime.MinValue;
        private const int FOCUS_RESTORE_COOLDOWN_MS = 300; // Минимальная пауза между восстановлениями

        public bool IsShowingModal { get; set; } = false;

        private bool _isPaidFinalized = false;

        // Добавить в секцию полей класса Cash_check (где-то после public bool reopened = false;)

        /// <summary>
        /// Флаг: была попытка оплаты через банковский терминал.
        /// После установки блокирует ВСЕ изменения чека.
        /// Доступно только: повтор оплаты (F8) или удаление чека (F9).
        /// </summary>
        public bool PaymentAttempted { get; set; } = false;

        /// <summary>
        /// Специальный флаг
        /// </summary>
        public bool Extra { get; set; } = false;        

        // ==== Интернет-заказ ====

        /// <summary>Состояние чека-заказа. Для обычного чека — NotOrder.</summary>
        public OrderState OrderState { get; set; } = OrderState.NotOrder;

        /// <summary>Номер заказа на ЦС. 0 = не заказ.</summary>
        public long OrderId { get; set; } = 0;

        ///// <summary>
        ///// Дата-время последнего открытия чека-заказа — ТОЛЬКО В ПАМЯТИ.
        ///// В date_time_start записывается исключительно при оплате (ТЗ).
        ///// </summary>
        //public DateTime? OrderOpenedAt { get; set; } = null;


        /// <summary>
        /// Проверяет, заблокирован ли чек от изменений.
        /// Если да — показывает предупреждение и возвращает true.
        /// </summary>
        private async Task<bool> IsPaymentLockedAsync()
        {
            if (PaymentAttempted)
            {
                // Блокируем UI, чтобы кассир больше не мог кликнуть по этим полям
                SetPaymentAttemptedUI();
                await MessageBoxHelper.Show(
                    "⚠ ЧЕК ЗАБЛОКИРОВАН ДЛЯ ИЗМЕНЕНИЙ!\n\n" +
                    "Была попытка оплаты через банковский терминал.\n" +
                    "Возможно, оплата прошла, но программа не получила подтверждение.\n\n" +
                    "Доступные действия:\n" +
                    "• Повторить оплату — F8\n" +
                    "• Удалить чек — F9\n\n" +
                    "Если оплата НЕ прошла — удалите чек и создайте новый.",
                    "Блокировка чека",
                    MessageBoxButton.OK,
                    MessageBoxType.Warning,
                    this);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Частичная блокировка интерфейса после попытки оплаты терминалом.
        /// Разрешает только: F8 (Повтор оплаты), F9 (Удаление чека), Закрытие окна.
        /// </summary>
        public void SetPaymentAttemptedUI()
        {
            // Блокируем ввод товаров и смену типа чека
            if (InputSearchProduct != null) InputSearchProduct.IsEnabled = false;
            if (CheckType != null) CheckType.IsEnabled = false;
            //if (ClientBarcodeOrPhone != null) ClientBarcodeOrPhone.IsEnabled = false;
            if (txtB_inn != null) txtB_inn.IsEnabled = false;
            if (txtB_name != null) txtB_name.IsEnabled = false;
            if (btn_get_name != null) btn_get_name.IsEnabled = false;
            if (BtnFillOnSales != null) BtnFillOnSales.IsEnabled = false;

            // Снимаем фокус с таблицы товаров, чтобы случайно не нажали +/-
            InputSearchProduct?.Focus();
        }



        /// <summary>
        /// Запускает таймер проверки фокуса (для Linux)
        /// </summary>
        private void StartFocusKeeper()
        {
            // Если флаг выключен - просто не запускаем
            if (!_isFocusKeeperEnabled) return;

            if (_focusKeeperTimer == null)
            {
                _focusKeeperTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(2000)
                };
                _focusKeeperTimer.Tick += FocusKeeper_Tick;
            }

            if (this.IsVisible && IsNewCheck && !_focusKeeperTimer.IsEnabled)
            {
                _lastFocusRestore = DateTime.MinValue;
                _focusKeeperTimer.Start();
                Console.WriteLine("✓ Таймер фокуса запущен");
            }
        }

        /// <summary>
        /// Останавливает таймер проверки фокуса
        /// </summary>
        private void StopFocusKeeper()
        {
            if (_focusKeeperTimer != null && _focusKeeperTimer.IsEnabled)
            {
                _focusKeeperTimer.Stop();
                Console.WriteLine("■ Таймер фокуса остановлен");
            }
        }

        /// <summary>
        /// Проверяет, находится ли фокус на важных контролах, где его нельзя трогать
        /// </summary>
        private bool IsFocusOnImportantControl()
        {
            return (Comment?.IsFocused == true) ||
                   //(ClientBarcodeOrPhone?.IsFocused == true) ||
                   (txtB_inn?.IsFocused == true) ||
                   (txtB_name?.IsFocused == true) ||
                   //(Client?.IsFocused == true) ||
                   (InputSearchProduct?.IsFocused == true); // Тоже считаем важным, чтобы не дергать лишний раз
        }

        private void FocusKeeper_Tick(object sender, EventArgs e)
        {
            try
            {
                // 1. Если окно уже помечено на удаление - экстренно останавливаем таймер
                if (_isDisposed)
                {
                    StopFocusKeeper();
                    return;
                }

                // 2. БЕЗОПАСНАЯ ПРОВЕРКА: На Linux при закрытии окна свойства могут бросить исключение
                bool isVisible = false;
                bool isEnabled = false;
                bool isActive = false;

                try
                {
                    isVisible = this.IsVisible;
                }
                catch
                {
                    StopFocusKeeper();
                    return;
                }

                if (!isVisible) return;

                try
                {
                    isEnabled = this.IsEnabled;
                }
                catch
                {
                    StopFocusKeeper();
                    return;
                }

                if (!isEnabled) return;

                try
                {
                    isActive = this.IsActive;
                }
                catch
                {
                    StopFocusKeeper();
                    return;
                }

                if (!isActive) return;

                if (CheckType != null && CheckType.SelectedIndex != 0) return;
                if (_productsScrollViewer != null && _productsScrollViewer.IsFocused) return;
                if (InputSearchProduct != null && InputSearchProduct.IsFocused) return;
                if (IsFocusOnImportantControl()) return;

                if ((DateTime.Now - _lastFocusRestore).TotalMilliseconds < FOCUS_RESTORE_COOLDOWN_MS) return;

                Console.WriteLine("⚠ [FocusKeeper] Фокус потерян! Восстановление...");
                _lastFocusRestore = DateTime.Now;

                // 3. Безопасная активация
                try
                {
                    this.Activate();
                }
                catch
                {
                    // Если Activate упал (окно уже закрывается), убиваем таймер и выходим
                    StopFocusKeeper();
                    return;
                }

                InputSearchProduct?.Focus();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Критическая ошибка таймера фокуса (окно вероятно закрывается): {ex.Message}");
                StopFocusKeeper(); // Обязательно останавливаем при любой ошибке
            }
        }


        // Классы данных для товаров
        public class ProductItem
        {
            public int Code { get; set; }
            public string Tovar { get; set; } = string.Empty;
            public decimal Quantity { get; set; }
            public decimal Price { get; set; }
            public decimal PriceAtDiscount { get; set; }
            public decimal Sum { get; set; }
            public decimal SumAtDiscount { get; set; }
            public int Action { get; set; }
            public int Gift { get; set; }
            public int Action2 { get; set; }
            public string Mark { get; set; } = "0";
            public bool IsSertificate { get; set; } = false; //Это сертификат
            public bool IsFractional { get; set; } = false; //Весовой

            public bool IsMarked { get; set; } = false; //Маркированный            

            //public int MaxQuantity { get; set; } = 0;// Новое поле для хранения максимально допустимого количества для возврата
            public decimal MaxQuantity { get; set; } = 0;

            /// <summary>Строка добавлена к заказу на кассе (не из заказа с ЦС).</summary>
            public bool IsAddedToOrderOnCash { get; set; } = false;
        }

        // Классы данных для сертификатов
        public class CertificateItem
        {
            public string Code { get; set; } = string.Empty;
            public string Certificate { get; set; } = string.Empty;
            public decimal Nominal { get; set; }
            public string Barcode { get; set; } = string.Empty;
        }

        // Коллекции данных для товаров
        public List<ProductItem> _productsData = new List<ProductItem>();
        private List<ProductItem> _productsDataBackup = new List<ProductItem>(); // Резервная копия

        // Коллекции данных для сертификатов
        private List<CertificateItem> _certificatesData = new List<CertificateItem>();

        // Поля для работы с выделением товаров
        private Border _selectedProductRowBorder;
        private int _selectedProductRowIndex = -1;
        private static readonly IBrush PRODUCT_SELECTED_BACKGROUND = Brushes.LightSkyBlue;
        private static readonly IBrush PRODUCT_SELECTED_BORDER = Brushes.DodgerBlue;

        public Cash_check()
        {
            Console.WriteLine("=== Конструктор Cash_check начат ===");

            try
            {

                // 1. Загружаем XAML
                InitializeComponent();

                // 2. Проверяем контролы из XAML
                CheckControls();

                // 3. Создаем Grid программно
                CreateAllGridsProgrammatically();

                // 4. Настраиваем контекстное меню для изменения ширины колонок
                //    (это установит ContextMenu для _productsTableGrid)
                SetupGridContextMenu();

                // 4. Подписываемся на глобальные события клавиатуры
                this.AddHandler(KeyDownEvent, OnGlobalKeyDownForProducts, RoutingStrategies.Tunnel);

                // 5. Дополнительный глобальный обработчик для F7
                this.AddHandler(KeyDownEvent, OnGlobalKeyDownForForm, RoutingStrategies.Tunnel);

                //this.Closed += Cash_check_Closed;

                Console.WriteLine("✓ Конструктор завершен успешно");
                this.ShowInTaskbar = false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ ОШИБКА в конструкторе: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show(ex.Message, "ОШИБКА в конструкторе:",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }

            UpdateWindowTitle();
            this.Opened += OnOpened;
            this.Closed += OnClosed;
            this.Closing += OnWindowClosing;

            Console.WriteLine("=== Конструктор Cash_check завершен ===");
        }

        /// <summary>
        /// Срабатывает ДО закрытия окна - гарантированно останавливает таймер
        /// </summary>
        private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
        {
            _isDisposed = true;
            StopFocusKeeper();
        }

        private async void OnClosed(object? sender, EventArgs e)
        {
            Console.WriteLine("=== Окно Cash_check закрыто, запуск очистки ===");
            await Dispatcher.UIThread.InvokeAsync(Cleanup);
        }


        /// <summary>
        /// ✅ Гарантированная очистка ресурсов
        /// </summary>
        private void Cleanup()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            Console.WriteLine("--- Очистка ресурсов Cash_check ---");

            try
            {
                // 1. Таймеры
                foreach (var timer in _activeTimers.ToList())
                {
                    try
                    {
                        timer?.Stop();
                    }
                    catch
                    {
                    }
                }

                _activeTimers.Clear();

                // 2. События контролов
                UnsubscribeControlEvents();

                // 3. Глобальные события окна
                this.RemoveHandler(KeyDownEvent, OnGlobalKeyDownForProducts);
                this.RemoveHandler(KeyDownEvent, OnGlobalKeyDownForForm);

                // 4. События Grid и ScrollViewer
                if (_productsScrollViewer != null)
                {
                    _productsScrollViewer.ScrollChanged -= OnProductsScrollChanged;
                    _productsScrollViewer.PointerPressed -= OnProductsScrollViewerPointerPressed;
                }

                if (_productsTableGrid != null)
                {
                    _productsTableGrid.PointerPressed -= OnProductsTableGridPointerPressed;
                    _productsTableGrid.ContextMenu = null;
                }

                // 5. Веб-запрос
                request?.Abort();
                request = null;

                // 6. Форма оплаты (разрывает циклическую ссылку!)
                if (pay_form != null)
                {
                    pay_form.cc = null;
                    pay_form = null;
                }

                // 7. Водяные знаки
                RemoveWatermark();
                RemoveWatermarkOverlay();

                // 8. Коллекции данных
                _productsData?.Clear();
                _productsDataBackup?.Clear();
                _certificatesData?.Clear();
                action_barcode_list?.Clear();
                action_barcode_bonus_list?.Clear();

                // 9. DataTable
                table?.Clear();
                table?.Dispose();
                table = null;

                Console.WriteLine("✓ Ресурсы Cash_check очищены");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при очистке Cash_check: {ex.Message}");
            }
        }

        private void UnsubscribeControlEvents()
        {
            try
            {
                if (BtnFillOnSales != null)
                    BtnFillOnSales.Click -= BtnFillOnSales_Click;

                if (CheckType != null)
                    CheckType.SelectionChanged -= CheckType_SelectionChanged;

                //if (ClientBarcodeOrPhone != null)
                //    ClientBarcodeOrPhone.KeyDown -= ClientBarcodeOrPhone_KeyDown;

                if (InputSearchProduct != null)
                    InputSearchProduct.KeyDown -= InputSearchProduct_KeyDown;

                if (Pay != null)
                    Pay.Click -= Pay_Click;

                if (btn_get_name != null)
                    btn_get_name.Click -= btn_get_name_Click;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при отписке: {ex.Message}");
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            // Сначала останавливаем таймер, чтобы он не сработал во время очистки
            StopFocusKeeper();
            //Cleanup();
        }

        private async void OnOpened(object sender, EventArgs e)
        {
            Console.WriteLine("Окно открыто (Opened)");
            if (KeyboardHelper.IsCapsLockOn())
            {
                await MessageBoxHelper.Show(
                    "У ВАС ВКЛЮЧЕНКА КЛАВИША CAPS LOCK БУДУТ ПРОБЛЕМЫ ПРИ СЧИТЫВАНИИ МАРКИРОВКИ!!!",
                    "Проверка при вводе нового чека", this);
            }

            // Если это новый чек, устанавливаем фокус на поле поиска
            if (IsNewCheck)
            {
                await SetFocusToSearchBox();
            }

            // ЗАПУСК ТАЙМЕРА при открытии окна
            StartFocusKeeper();
        }


        #region Вспомогательные методы для работы с шириной колонок

        // Метод для получения заголовка колонки
        private string GetColumnHeader(int columnIndex)
        {
            var headers = new[]
            {
                "Код",
                "Наименование",
                "Кол-во",
                "Цена",
                "Цена ск.",
                "Сумма",
                "Сумма ск.",
                "Акция",
                "Подарок",
                "Акция2",
                "Марк"
            };

            if (columnIndex >= 0 && columnIndex < headers.Length)
                return headers[columnIndex];

            return $"Колонка {columnIndex + 1}";
        }

        // Метод для получения текста ячейки для конкретной колонки
        private string GetCellTextForColumn(ProductItem product, int columnIndex)
        {
            if (product == null)
                return string.Empty;

            switch (columnIndex)
            {
                case 0: return product.Code.ToString();
                case 1: return product.Tovar;
                case 2: return product.Quantity.ToString();
                case 3: return product.Price.ToString("N2");
                case 4: return product.PriceAtDiscount.ToString("N2");
                case 5: return product.Sum.ToString("N2");
                case 6: return product.SumAtDiscount.ToString("N2");
                case 7: return product.Action.ToString();
                case 8: return product.Gift.ToString();
                case 9: return product.Action2.ToString();
                case 10: return product.Mark;
                default: return string.Empty;
            }
        }

        // Исправленный метод для расчета ширины текста
        private double GetTextWidth(string text, double fontSize, FontWeight fontWeight)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            try
            {
                // Упрощенный расчет ширины текста
                // В реальном приложении лучше использовать FormattedText для точного расчета

                // Базовый коэффициент для расчета ширины символа
                double charWidth = fontSize * 0.55; // Примерный коэффициент для нормального шрифта

                // Увеличиваем коэффициент для жирного шрифта
                if (fontWeight == FontWeight.Bold ||
                    fontWeight == FontWeight.SemiBold ||
                    fontWeight == FontWeight.ExtraBold)
                {
                    charWidth *= 1.15; // +15% для жирного шрифта
                }

                // Упрощенный расчет общей ширины
                double totalWidth = 0;

                foreach (char c in text)
                {
                    // Учитываем разные типы символов
                    if (IsWideCharacter(c))
                        totalWidth += charWidth * 1.2; // Широкие символы (кириллица, иероглифы)
                    else if (IsNarrowCharacter(c))
                        totalWidth += charWidth * 0.8; // Узкие символы (цифры, латиница)
                    else if (IsVeryNarrowCharacter(c))
                        totalWidth += charWidth * 0.5; // Очень узкие символы (точки, пробелы)
                    else
                        totalWidth += charWidth; // Обычные символы
                }

                // Минимальная ширина
                return Math.Max(totalWidth, 5);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Ошибка расчета ширины текста: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show(ex.Message, "Ошибка расчета ширины текста",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
                return text.Length * 7; // Фолбэк: 7px на символ
            }
        }

        // Вспомогательные методы для определения типа символов
        private bool IsWideCharacter(char c)
        {
            // Кириллица, греческие символы, иероглифы
            return (c >= 0x0400 && c <= 0x04FF) || // Кириллица
                   (c >= 0x0370 && c <= 0x03FF) || // Греческий
                   (c >= 0x4E00 && c <= 0x9FFF); // Иероглифы CJK
        }

        private bool IsNarrowCharacter(char c)
        {
            // Цифры, латинские буквы
            return (c >= 0x0030 && c <= 0x0039) || // Цифры
                   (c >= 0x0041 && c <= 0x005A) || // Латиница верхний регистр
                   (c >= 0x0061 && c <= 0x007A); // Латиница нижний регистр
        }

        private bool IsVeryNarrowCharacter(char c)
        {
            // Пунктуация, пробелы
            return c == ' ' || c == '.' || c == ',' || c == ':' ||
                   c == ';' || c == '!' || c == '?' || c == '\'' ||
                   c == '"' || c == '(' || c == ')' || c == '[' ||
                   c == ']' || c == '{' || c == '}';
        }

        // Метод для автонастройки ширины конкретной колонки
        private void AutoSizeColumn(int columnIndex)
        {
            try
            {
                if (_productsTableGrid == null || columnIndex < 0 ||
                    columnIndex >= _productsTableGrid.ColumnDefinitions.Count)
                    return;

                double maxWidth = 0;

                // 1. Проверяем заголовок колонки
                var headerText = GetColumnHeader(columnIndex);
                var headerWidth = GetTextWidth(headerText, 12, FontWeight.Bold);
                maxWidth = Math.Max(maxWidth, headerWidth + 20); // +20px на padding

                // 2. Проверяем все строки с данными
                foreach (var product in _productsData)
                {
                    string cellText = GetCellTextForColumn(product, columnIndex);
                    if (!string.IsNullOrEmpty(cellText))
                    {
                        double cellWidth = GetTextWidth(cellText, 18, FontWeight.Normal);
                        maxWidth = Math.Max(maxWidth, cellWidth + 15); // +15px на padding
                    }
                }

                // 3. Устанавливаем минимальные и максимальные ограничения
                double finalWidth = Math.Max(30, Math.Min(maxWidth + 10, 500)); // Min 30px, Max 500px

                _productsTableGrid.ColumnDefinitions[columnIndex].Width =
                    new GridLength(finalWidth, GridUnitType.Pixel);

                Console.WriteLine($"✓ Автонастройка колонки {columnIndex}: {finalWidth:F0}px");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка автонастройки колонки {columnIndex}: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка автонастройки колонки {columnIndex}: {ex.Message}",
                        "Автонастройка колонки",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для установки ширины колонки
        private void SetColumnWidth(int columnIndex, double width)
        {
            try
            {
                if (_productsTableGrid == null || columnIndex < 0 ||
                    columnIndex >= _productsTableGrid.ColumnDefinitions.Count)
                    return;

                // Ограничиваем минимальную и максимальную ширину
                width = Math.Max(30, Math.Min(width, 1000));

                _productsTableGrid.ColumnDefinitions[columnIndex].Width = new GridLength(width, GridUnitType.Pixel);

                Console.WriteLine($"✓ Ширина колонки {columnIndex} установлена: {width}px");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка установки ширины колонки: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка установки ширины колонки: {ex.Message}",
                        "Установки ширины колонки",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для сброса всех колонок к значениям по умолчанию
        private void ResetAllColumnWidths()
        {
            try
            {
                if (_productsTableGrid == null)
                    return;

                // Значения по умолчанию для каждой колонки
                double[] defaultWidths = { 80, 300, 80, 100, 100, 100, 100, 80, 80, 80, 60 };

                for (int i = 0; i < Math.Min(_productsTableGrid.ColumnDefinitions.Count, defaultWidths.Length); i++)
                {
                    SetColumnWidth(i, defaultWidths[i]);
                }

                Console.WriteLine("✓ Ширина всех колонок сброшена к значениям по умолчанию");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка сброса ширины колонок: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка сброса ширины колонок: {ex.Message}", "Сброс ширины колонок",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        #endregion

        // Метод для создания контекстного меню таблицы
        private void SetupGridContextMenu()
        {
            try
            {
                if (_productsTableGrid == null)
                    return;

                // Создаем контекстное меню для Grid
                var contextMenu = new ContextMenu
                {
                    Background = Brushes.White,
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(1)
                };

                // 1. Пункт "Настроить ширину колонок"
                var setupWidthsItem = new MenuItem
                {
                    Header = "Настроить ширину колонок",
                    FontWeight = FontWeight.SemiBold,
                    Icon = new Border
                    {
                        Width = 16,
                        Height = 16,
                        Background = Brushes.SteelBlue,
                        Margin = new Thickness(0, 0, 5, 0)
                    }
                };

                setupWidthsItem.Click += async (s, e) => { await ShowColumnWidthSettingsDialog(); };

                // 2. Пункт "Автонастройка всех колонок"
                var autoSizeItem = new MenuItem
                {
                    Header = "Автонастройка всех колонок",
                    Icon = new Border
                    {
                        Width = 16,
                        Height = 16,
                        Background = Brushes.LightGreen,
                        Margin = new Thickness(0, 0, 5, 0)
                    }
                };

                autoSizeItem.Click += (s, e) =>
                {
                    for (int i = 0; i < _productsTableGrid.ColumnDefinitions.Count; i++)
                    {
                        AutoSizeColumn(i);
                    }
                };

                // 3. Пункт "Сбросить ширину"
                var resetItem = new MenuItem
                {
                    Header = "Сбросить ширину к значениям по умолчанию",
                    Icon = new Border
                    {
                        Width = 16,
                        Height = 16,
                        Background = Brushes.LightCoral,
                        Margin = new Thickness(0, 0, 5, 0)
                    }
                };

                resetItem.Click += (s, e) => { ResetAllColumnWidths(); };

                // 4. Разделитель
                contextMenu.Items.Add(setupWidthsItem);
                contextMenu.Items.Add(autoSizeItem);
                contextMenu.Items.Add(resetItem);
                contextMenu.Items.Add(new Separator());

                // 5. Пункты для каждой колонки
                for (int i = 0; i < _productsTableGrid.ColumnDefinitions.Count; i++)
                {
                    var columnItem = new MenuItem
                    {
                        Header = $"{i + 1}. {GetColumnHeader(i)}"
                    };

                    // Подменю для конкретной колонки
                    var currentWidth = _productsTableGrid.ColumnDefinitions[i].Width.Value;
                    var currentIndex = i;

                    var widthLabel = new MenuItem
                    {
                        Header = $"Текущая ширина: {currentWidth:F0}px",
                        IsEnabled = false,
                        Foreground = Brushes.Gray
                    };

                    var autoSizeColumnItem = new MenuItem
                    {
                        Header = "Автонастройка ширины"
                    };

                    autoSizeColumnItem.Click += (s, e) => { AutoSizeColumn(currentIndex); };

                    var setWidthItem = new MenuItem
                    {
                        Header = "Задать ширину..."
                    };

                    setWidthItem.Click += async (s, e) => { await ShowSingleColumnWidthDialog(currentIndex); };

                    columnItem.Items.Add(widthLabel);
                    columnItem.Items.Add(new Separator());
                    columnItem.Items.Add(autoSizeColumnItem);
                    columnItem.Items.Add(setWidthItem);

                    contextMenu.Items.Add(columnItem);
                }

                // Присваиваем контекстное меню Grid
                _productsTableGrid.ContextMenu = contextMenu;

                Console.WriteLine("✓ Контекстное меню для Grid настроено");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка настройки контекстного меню: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка настройки контекстного меню: {ex.Message}",
                        "Настройка контекстного меню",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Диалог для настройки ширины конкретной колонки
        private async Task ShowSingleColumnWidthDialog(int columnIndex)
        {
            try
            {
                var currentWidth = _productsTableGrid.ColumnDefinitions[columnIndex].Width.Value;
                var header = GetColumnHeader(columnIndex);

                var dialog = new Window
                {
                    Title = $"Ширина колонки: {header}",
                    Width = 350,
                    Height = 200,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    CanResize = false,
                    SizeToContent = SizeToContent.Manual
                };

                var grid = new Grid();
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

                // Заголовок
                var titleText = new TextBlock
                {
                    Text = $"Колонка {columnIndex + 1}: {header}",
                    FontWeight = FontWeight.Bold,
                    FontSize = 14,
                    Margin = new Thickness(10, 10, 10, 5),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(titleText, 0);
                grid.Children.Add(titleText);

                // Текущая ширина
                var currentText = new TextBlock
                {
                    Text = $"Текущая ширина: {currentWidth:F0}px",
                    FontSize = 12,
                    Margin = new Thickness(10, 0, 10, 10),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(currentText, 1);
                grid.Children.Add(currentText);

                // Slider
                var slider = new Slider
                {
                    Minimum = 30,
                    Maximum = 500,
                    Value = currentWidth,
                    Margin = new Thickness(20, 10),
                    TickFrequency = 10,
                    IsSnapToTickEnabled = true,
                    TickPlacement = TickPlacement.BottomRight
                };

                var sliderValue = new TextBlock
                {
                    Text = $"{slider.Value:F0}px",
                    FontSize = 12,
                    Margin = new Thickness(10, 0),
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                slider.ValueChanged += (s, e) => { sliderValue.Text = $"{e.NewValue:F0}px"; };

                Grid.SetRow(slider, 2);
                grid.Children.Add(slider);

                Grid.SetRow(sliderValue, 2);
                Grid.SetRowSpan(sliderValue, 1);
                grid.Children.Add(sliderValue);

                // Кнопки
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 15, 0, 10),
                    Spacing = 20
                };

                var okButton = new Button
                {
                    Content = "OK",
                    Width = 80,
                    Padding = new Thickness(10, 5),
                    IsDefault = true
                };

                var cancelButton = new Button
                {
                    Content = "Отмена",
                    Width = 80,
                    Padding = new Thickness(10, 5),
                    IsCancel = true
                };

                okButton.Click += (s, e) =>
                {
                    SetColumnWidth(columnIndex, slider.Value);
                    dialog.Close();
                };

                cancelButton.Click += (s, e) => { dialog.Close(); };

                buttonPanel.Children.Add(okButton);
                buttonPanel.Children.Add(cancelButton);
                Grid.SetRow(buttonPanel, 3);
                grid.Children.Add(buttonPanel);

                dialog.Content = grid;

                var parentWindow = this.FindAncestorOfType<Window>();
                await dialog.ShowDialog(parentWindow);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка показа диалога ширины колонки: {ex.Message}");

                await MessageBoxHelper.Show($"✗ Ошибка показа диалога ширины колонки: {ex.Message}",
                    "Показ диалога ширины колонки",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        // Диалог для настройки всех колонок
        private async Task ShowColumnWidthSettingsDialog()
        {
            try
            {
                var dialog = new Window
                {
                    Title = "Настройка ширины колонок",
                    Width = 450,
                    Height = 400,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    CanResize = false
                };

                var mainGrid = new Grid();
                mainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                mainGrid.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));
                mainGrid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

                // Заголовок
                var title = new TextBlock
                {
                    Text = "Настройка ширины колонок таблицы",
                    FontWeight = FontWeight.Bold,
                    FontSize = 14,
                    Margin = new Thickness(10),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Grid.SetRow(title, 0);
                mainGrid.Children.Add(title);

                // Список колонок с слайдерами
                var scrollViewer = new ScrollViewer
                {
                    Margin = new Thickness(10),
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto
                };

                var columnsStack = new StackPanel { Spacing = 15 };

                for (int i = 0; i < _productsTableGrid.ColumnDefinitions.Count; i++)
                {
                    var columnPanel = CreateColumnWidthControlPanel(i);
                    columnsStack.Children.Add(columnPanel);
                }

                scrollViewer.Content = columnsStack;
                Grid.SetRow(scrollViewer, 1);
                mainGrid.Children.Add(scrollViewer);

                // Кнопки
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(10),
                    Spacing = 20
                };

                var applyButton = new Button
                {
                    Content = "Применить все",
                    Width = 120,
                    Padding = new Thickness(10, 5),
                    Background = Brushes.LightGreen
                };

                var resetButton = new Button
                {
                    Content = "Сбросить все",
                    Width = 120,
                    Padding = new Thickness(10, 5),
                    Background = Brushes.LightCoral
                };

                var cancelButton = new Button
                {
                    Content = "Отмена",
                    Width = 120,
                    Padding = new Thickness(10, 5),
                    IsCancel = true
                };

                applyButton.Click += (s, e) =>
                {
                    // Применяем все изменения
                    foreach (var child in columnsStack.Children)
                    {
                        if (child is Grid columnGrid && columnGrid.Tag is int colIndex)
                        {
                            var slider = columnGrid.Children
                                .OfType<Slider>()
                                .FirstOrDefault();

                            if (slider != null)
                            {
                                SetColumnWidth(colIndex, slider.Value);
                            }
                        }
                    }

                    dialog.Close();
                };

                resetButton.Click += (s, e) =>
                {
                    ResetAllColumnWidths();
                    dialog.Close();
                };

                cancelButton.Click += (s, e) => { dialog.Close(); };

                buttonPanel.Children.Add(applyButton);
                buttonPanel.Children.Add(resetButton);
                buttonPanel.Children.Add(cancelButton);
                Grid.SetRow(buttonPanel, 2);
                mainGrid.Children.Add(buttonPanel);

                dialog.Content = mainGrid;

                var parentWindow = this.FindAncestorOfType<Window>();
                await dialog.ShowDialog(parentWindow);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка показа диалога настроек колонок: {ex.Message}");
                await MessageBoxHelper.Show($"✗ Ошибка показа диалога настроек колонок: {ex.Message}",
                    "Показ диалога настроек колонок",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        // Создает панель управления для одной колонки
        private Grid CreateColumnWidthControlPanel(int columnIndex)
        {
            var grid = new Grid();
            grid.Tag = columnIndex; // Сохраняем индекс колонки
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(2, GridUnitType.Star)));
            grid.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(3, GridUnitType.Star)));

            var currentWidth = _productsTableGrid.ColumnDefinitions[columnIndex].Width.Value;
            var header = GetColumnHeader(columnIndex);

            // Название колонки
            var label = new TextBlock
            {
                Text = $"{columnIndex + 1}. {header}",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(label, 0);
            grid.Children.Add(label);

            // Slider с текущим значением
            var slider = new Slider
            {
                Minimum = 30,
                Maximum = 500,
                Value = currentWidth,
                TickFrequency = 10,
                IsSnapToTickEnabled = true
            };

            var valueText = new TextBlock
            {
                Text = $"{currentWidth:F0}px",
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(10, 0, 0, 0),
                MinWidth = 60
            };

            slider.ValueChanged += (s, e) => { valueText.Text = $"{e.NewValue:F0}px"; };

            var sliderContainer = new Grid();
            sliderContainer.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            sliderContainer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            Grid.SetColumn(slider, 0);
            sliderContainer.Children.Add(slider);

            Grid.SetColumn(valueText, 1);
            sliderContainer.Children.Add(valueText);

            Grid.SetColumn(sliderContainer, 1);
            grid.Children.Add(sliderContainer);

            return grid;
        }

        protected override async void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            // Теперь ищем конкретно num_cash
            var _num_cash = this.FindControl<TextBox>("num_cash");
            //_num_cash.Text = "КАССА № " + MainStaticClass.CashDeskNumber.ToString();
            _num_cash.Text = "№ " + MainStaticClass.CashDeskNumber.ToString();
            _num_cash.Tag = MainStaticClass.CashDeskNumber;

            //Создание таблицы для перераспределения акций
            DataColumn dc = new DataColumn("Code", System.Type.GetType("System.Int32"));
            table.Columns.Add(dc);
            dc = new DataColumn("Tovar", System.Type.GetType("System.String"));
            table.Columns.Add(dc);
            dc = new DataColumn("Quantity", System.Type.GetType("System.Int32"));
            table.Columns.Add(dc);
            dc = new DataColumn("Price", System.Type.GetType("System.Decimal"));
            table.Columns.Add(dc);
            dc = new DataColumn("PriceAtDiscount", System.Type.GetType("System.Decimal"));
            table.Columns.Add(dc);
            dc = new DataColumn("Sum", System.Type.GetType("System.Decimal"));
            table.Columns.Add(dc);
            dc = new DataColumn("SumAtDiscount", System.Type.GetType("System.Decimal"));
            table.Columns.Add(dc);
            dc = new DataColumn("Action", System.Type.GetType("System.Int32"));
            table.Columns.Add(dc);
            dc = new DataColumn("Gift", System.Type.GetType("System.Int32"));
            table.Columns.Add(dc);
            dc = new DataColumn("Action2", System.Type.GetType("System.Int32"));
            table.Columns.Add(dc);

            this.txtB_search_product.Focus();

            if (MainStaticClass.GetVersionFn == 1)
            {
                checkBox_print_check.IsVisible = false;
            }

            checkBox_print_check.IsChecked = true;

            if (IsNewCheck)
            {
                guid = Guid.NewGuid().ToString();

                checkBox_to_print_repeatedly.IsVisible = false;
                txtB_non_cash_money.IsVisible = false;
                txtB_sertificate_money.IsVisible = false;
                txtB_cash_money.IsVisible = false;
                txtB_bonus_money.IsVisible = false;

                this.txtB_search_product.Focus();

                //this.date_time_start.Text = "Чек   " + DateTime.Now.ToString("yyy-MM-dd HH:mm:ss");
                this.date_time_start.Text = DateTime.Now.ToString("yyy-MM-dd HH:mm:ss");
                this.Discount = 0;
                this.user.Text = MainStaticClass.Cash_Operator;
                this.user.Tag = MainStaticClass.Cash_Operator_Client_Code; //gaa поменять на инн
                numdoc = await get_new_number_document();
                if (numdoc == 0)
                {
                    await MessageBoxHelper.Show("Ошибка при получении номера документа.",
                        "Проверка при получении номер документа", this);
                    MainStaticClass.WriteRecordErrorLog("Ошибка при получении номера документа", "Cash_check_Load", 0,
                        MainStaticClass.CashDeskNumber, "При вводе нового документа получен нулевой номер");
                    this.Close();
                }

                this.txtB_num_doc.Text = this.numdoc.ToString();
                MainStaticClass.write_event_in_log(" Ввод нового документа ", "Документ чек", numdoc.ToString());
                this.check_type.SelectedIndex = 0;
                this.check_type.IsEnabled = true;
                set_sale_disburse_button();

            }
            else
            {
                reopened = true;
                SetFormReadOnly(true);

                int status = await get_its_deleted_document();
                if ((status == 0) || (status == 1))
                {
                    this.check_type.IsEnabled = false;
                    this.txtB_search_product.IsEnabled = false;
                    this.comment.IsEnabled = false;
                    ToOpenTheWrittenDownDocument();
                    enable_print();
                    if (MainStaticClass.Code_right_of_user != 1)
                    {
                        this.pay.IsEnabled = false;
                    }
                }
            }


            if (IsNewCheck)
            {
                selection_goods = true;
                this.txtB_search_product.Focus();
                //список допустимых длин qr кодов                
                qr_code_lenght.Add(29);
                qr_code_lenght.Add(30);
                qr_code_lenght.Add(31);
                qr_code_lenght.Add(32);
                qr_code_lenght.Add(37);
                qr_code_lenght.Add(40);
                qr_code_lenght.Add(41);
                qr_code_lenght.Add(76);
                qr_code_lenght.Add(83);
                qr_code_lenght.Add(115);
                qr_code_lenght.Add(127);

                if (await MainStaticClass.PrintingUsingLibraries() == 1)
                {
                    IFptr fptr = MainStaticClass.FPTR;

                    if (!fptr.isOpened())
                    {
                        fptr.open();
                    }

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHIFT_STATE);
                    fptr.queryData();
                    if (AtolConstants.LIBFPTR_SS_CLOSED == fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_SHIFT_STATE))
                    {
                        await MessageBox.Show(
                            "У вас закрыта смена вы не сможете продавать маркированный товар, будете получать ошибку 422.Необходимо сделать внесение наличных в кассу. ",
                            "Проверка состояния смены", this);
                    }
                }
            }
            else
            {
                // ═══════════════════════════════════════════════════
                // НАЧАЛО БЛОКА БЛОКИРОВКИ ПРОСРОЧЕННЫХ EXTRA ЧЕКОВ
                // ═══════════════════════════════════════════════════
                bool isExtraCheckOutOfDate = false;
                if (this.Extra && !string.IsNullOrEmpty(date_time_write))
                {
                    string[] expectedFormats =
                        { "yyyy-MM-dd HH:mm:ss", "dd-MM-yyyy HH:mm:ss", "dd.MM.yyyy HH:mm:ss", "yyyy.MM.dd HH:mm:ss" };
                    if (DateTime.TryParseExact(date_time_write.Trim(), expectedFormats,
                            System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None,
                            out DateTime dtWrite))
                    {
                        if (dtWrite.Date != DateTime.Now.Date)
                        {
                            isExtraCheckOutOfDate = true;
                        }
                    }
                }
                // ═══════════════════════════════════════════════════
                // КОНЕЦ БЛОКА БЛОКИРОВКИ
                // ═══════════════════════════════════════════════════
                if (isExtraCheckOutOfDate)
                {
                    await MessageBoxHelper.Show(
                        "Печать чеков с признаком 'Extra' доступна только день в день (сегодня на сегодня).",
                        "Ограничение печати",
                        MessageBoxButton.OK, MessageBoxType.Warning, this);
                
                    this.pay.IsEnabled = false;
                    this.checkBox_to_print_repeatedly.IsEnabled = false;
                    this.checkBox_to_print_repeatedly_p.IsEnabled = false;
                }
                else if (MainStaticClass.Use_Fiscall_Print)
                {
                    if ((MainStaticClass.SystemTaxation != 3) && (MainStaticClass.SystemTaxation != 5))
                    {
                        if (await ItcPrinted())
                        {
                            this.pay.IsEnabled = false;
                            this.checkBox_to_print_repeatedly.IsEnabled = false;
                        }
                        else
                        {
                            this.pay.IsEnabled = true;
                            this.checkBox_to_print_repeatedly.IsEnabled = true;
                        }
                    }
                    else if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
                    {
                        if (await ItcPrinted())
                        {
                            this.checkBox_to_print_repeatedly.IsEnabled = false;
                        }

                        if (await ItcPrintedP())
                        {
                            this.checkBox_to_print_repeatedly_p.IsEnabled = false;
                        }

                        if (await ItcPrinted() && await this.ItcPrintedP())
                        {
                            this.pay.IsEnabled = false;
                        }
                    }
                }
            }

            UpdateWindowTitle();
            UpdatePaymentInfoRowVisibility();
        }

        private void UpdatePaymentInfoRowVisibility()
        {
            try
            {
                var paymentInfoRow = this.FindControl<Border>("PaymentInfoRow");
                if (paymentInfoRow != null)
                {
                    paymentInfoRow.IsVisible = !IsNewCheck;

                    if (IsNewCheck)
                    {
                        Console.WriteLine("✓ Строка с платежной информацией скрыта (новый чек)");
                    }
                    else
                    {
                        Console.WriteLine("✓ Строка с платежной информацией показана (открытый чек)");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении видимости строки платежей: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при обновлении видимости строки платежей: {ex.Message}",
                        "Обновление видимости строки платежей",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }



        /// <summary>
        /// Обновляет заголовок окна в стандартном формате
        /// Формат: "Чек №[номер] от [дата начала]"
        /// </summary>
        private void UpdateWindowTitle()
        {
            try
            {
                string title = "Чек";

                if (numdoc > 0)
                {
                    title += $" №{numdoc}";
                }

                if (!string.IsNullOrEmpty(date_time_start?.Text))
                {
                    string datePart = date_time_start.Text;

                    if (datePart.StartsWith("Чек"))
                    {
                        datePart = datePart.Substring(3).Trim();
                    }

                    if (!string.IsNullOrEmpty(datePart))
                    {
                        title += $" от {datePart}";
                    }
                }

                // Обновляем Title окна
                this.Title = title;

                // Обновляем кастомный заголовок
                var titleTextBlock = this.FindControl<TextBlock>("titleTextBlock");
                if (titleTextBlock != null)
                {
                    titleTextBlock.Text = title;
                }

                Console.WriteLine($"✓ Заголовок окна обновлен: {title}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении заголовка: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при обновлении заголовка: {ex.Message}",
                        "Обновление заголовка окна",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
                this.Title = "Чек";
            }
        }


        private void SetFormReadOnly(bool readOnly)
        {
            try
            {
                Console.WriteLine($"Установка режима только для чтения: {readOnly}");

                // Блокируем элементы
                //txtB_search_product.IsEnabled = !readOnly;
                InputSearchProduct.IsEnabled = !readOnly;
                //client_barcode.IsEnabled = !readOnly;
                //pay.IsEnabled = !readOnly && MainStaticClass.Code_right_of_user == 1;
                //check_type.IsEnabled = !readOnly;
                CheckType.IsEnabled = !readOnly;
                comment.IsEnabled = !readOnly;
                txtB_inn.IsEnabled = !readOnly;
                txtB_name.IsEnabled = !readOnly;
                btn_get_name.IsEnabled = !readOnly;
                txtB_email_telephone.IsEnabled = !readOnly;
                //txtB_num_sales.IsVisible= !readOnly;
                NumSales.IsVisible = false;
                btn_fill_on_sales.IsEnabled = !readOnly;


                // Добавляем/удаляем водяной знак
                if (readOnly)
                {
                    this.Title = $"Просмотр чека №{numdoc}";

                    // Даем время на отрисовку интерфейса
                    Dispatcher.UIThread.InvokeAsync(() => { AddSimpleWatermark("ТОЛЬКО ПРОСМОТР"); },
                        DispatcherPriority.Background);
                }
                else
                {
                    this.Title = $"Чек №{numdoc}";

                    // Удаляем водяной знак
                    Dispatcher.UIThread.InvokeAsync(() =>
                    {
                        RemoveWatermark();
                        RemoveWatermarkOverlay();
                    }, DispatcherPriority.Background);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при установке режима только для чтения: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при установке режима только для чтения: {ex.Message}",
                        "Установка режима только для чтения",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private Border _watermarkOverlay;

        private void RemoveWatermarkOverlay()
        {
            try
            {
                if (_watermarkOverlay != null && _watermarkOverlay.Parent is Grid parentGrid)
                {
                    parentGrid.Children.Remove(_watermarkOverlay);
                    _watermarkOverlay = null;
                    Console.WriteLine("✓ Водяной знак удален");
                }
            }
            catch (Exception ex)
            {
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при удалении водяного знака: {ex.Message}",
                        "Удаление водяного знака",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private void AddSimpleWatermark(string text)
        {
            try
            {
                // Создаем TextBlock с водяным знаком
                var watermark = new TextBlock
                {
                    Text = text,
                    FontSize = 56,
                    FontWeight = FontWeight.Bold,
                    Foreground = new SolidColorBrush(Color.FromArgb(30, 128, 128, 128)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    RenderTransform = new RotateTransform(-30),
                    IsHitTestVisible = false,
                    Name = "SimpleWatermark"
                };

                // Создаем Grid-контейнер
                var watermarkGrid = new Grid
                {
                    IsHitTestVisible = false,
                    Background = Brushes.Transparent,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };

                watermarkGrid.Children.Add(watermark);

                // Добавляем прямо в Content окна через StackPanel
                if (this.Content is StackPanel stackPanel)
                {
                    stackPanel.Children.Add(watermarkGrid);
                }
                else if (this.Content is Grid grid)
                {
                    grid.Children.Add(watermarkGrid);
                    Grid.SetRowSpan(watermarkGrid, grid.RowDefinitions.Count);
                    Grid.SetColumnSpan(watermarkGrid, grid.ColumnDefinitions.Count);
                }
                else
                {
                    // Создаем новый контейнер
                    var container = new Grid();
                    var currentContent = this.Content as Control;
                    this.Content = null;
                    container.Children.Add(currentContent);
                    container.Children.Add(watermarkGrid);
                    this.Content = container;
                }

                Console.WriteLine($"✓ Простой водяной знак добавлен: {text}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении водяного знака: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при добавлении водяного знака: {ex.Message}",
                        "Добавление водяного знака",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private Canvas _watermarkCanvas;

        ///// <summary>
        ///// Удаляет водяной знак
        ///// </summary>
        private void RemoveWatermark()
        {
            try
            {
                if (_watermarkCanvas != null)
                {
                    // Удаляем Canvas из родительского контейнера
                    if (_watermarkCanvas.Parent is Grid parentGrid)
                    {
                        parentGrid.Children.Remove(_watermarkCanvas);
                    }

                    _watermarkCanvas = null;
                    Console.WriteLine("✓ Водяной знак удален");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при удалении водяного знака: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при удалении водяного знака: {ex.Message}",
                        "Удаление водяного знака",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        public double Discount
        {
            get { return discount; }
            set { discount = value; }
        }


        public void OnFormLoaded()
        {
            Console.WriteLine("Форма чека загружена и данные инициализированы");

            // 3. Инициализируем данные формы
            InitializeFormData();
        }

        // В класс Cash_check добавьте этот метод
        public async Task SetFocusToSearchBox()
        {
            if (InputSearchProduct == null)
            {
                // Находим TextBox для поиска товара
                InputSearchProduct = this.FindControl<TextBox>("txtB_search_product");
            }

            if (InputSearchProduct == null)
            {
                Console.WriteLine("✗ Поле поиска (txtB_search_product) не найдено");

                await MessageBoxHelper.Show("✗ Поле поиска (txtB_search_product) не найдено",
                    "Поиск поля (txtB_search_product)",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }

            InputSearchProduct.Focus();

            // Для Linux нужна небольшая задержка
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                await Task.Delay(50);
                this.Activate();
                await Task.Delay(50);
            }

            // Устанавливаем фокус
            InputSearchProduct.Focus();

            // Дополнительная попытка через Dispatcher для гарантии
            Dispatcher.UIThread.Post(() => InputSearchProduct.Focus(), DispatcherPriority.Input);

            Console.WriteLine($"✓ Фокус установлен на поле поиска");
        }



        // ВАЖНО: async void допустим ТОЛЬКО для обработчиков событий
        private async void OnGlobalKeyDownForForm(object sender, KeyEventArgs e)
        {
            try
            {

                // ===== ГЛАВНОЕ ИСПРАВЛЕНИЕ =====
                // Если фокус находится внутри модального дочернего окна (TovarNotFound, Pay и т.д.),
                // то родительское окно Cash_check НЕ должно реагировать на клавиши!
                if (e.Source is Visual sourceVisual)
                {
                    var sourceWindow = sourceVisual.FindAncestorOfType<Window>();
                    if (sourceWindow != null && sourceWindow != this)
                    {
                        // Событие пришло из другого (дочернего модального) окна — пропускаем
                        return;
                    }
                }
                // ===============================

                switch (e.Key)
                {
                    case Key.F5:
                        if (await IsPaymentLockedAsync())
                        {
                            e.Handled = true;
                            break;
                        }

                        if ((IsNewCheck) && (CheckType.SelectedIndex == 0))
                        {
                            // Используем await, так как метод возвращает Task<bool?>
                            await ShowQueryWindowBarcode(1, 0, 0);
                        }

                        e.Handled = true;
                        break;

                    case Key.F6:
                        if (await IsPaymentLockedAsync())
                        {
                            e.Handled = true;
                            break;
                        }

                        if ((IsNewCheck) && (CheckType.SelectedIndex == 0))
                        {
                            // Если этот метод async void, await не нужен, но если он Task - нужен await
                            // Судя по прошлому коду, он async void, поэтому просто вызываем
                            ShowSimpleClientDialog();
                        }

                        e.Handled = true;
                        break;

                    case Key.F7:
                        // Просто возврат фокуса
                        e.Handled = true;
                        if (IsNewCheck)
                        {
                            InputSearchProduct.Focus();
                        }

                        break;

                    case Key.Escape:
                        e.Handled = true;
                        if ((_productsData.Count == 0) || (!IsNewCheck))
                        {
                            this.Close();
                        }

                        break;

                    case Key.F8:
                        // Pay_Click - это async void, поэтому await не нужен (и невозможен)
                        // Но мы вызываем его напрямую.
                        this.Pay_Click(null, null);
                        e.Handled = true;
                        break;

                    case Key.F9:
                        if (IsNewCheck)
                        {
                            DeletedThisDocument();
                        }

                        e.Handled = true;
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в OnGlobalKeyDownForForm: {ex.Message}");
                // Ваш код обработки ошибок
                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка в OnGlobalKeyDownForForm: {ex.Message}",
                        "OnGlobalKeyDownForForm",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private async void DeletedThisDocument()
        {
            // 1. Защита от двойного запуска с использованием единого свойства
            if (this.IsShowingModal)
            {
                Console.WriteLine("⚠ Попытка повторного запуска удаления документа. Пропуск.");
                return;
            }

            IsShowingModal = true; // Блокируем любые другие модальные вызовы и повторные клики

            try
            {
                if (_productsData.Count == 0)
                {
                    await MessageBoxHelper.Show("Нет строк", "Проверка при удалении", this);
                    return;
                }

                if (MainStaticClass.Code_right_of_user != 1)
                {
                    enable_delete = false;
                    var interfaceSwitching = new Interface_switching();
                    interfaceSwitching.caller_type = 3;
                    interfaceSwitching.cc = this;
                    interfaceSwitching.not_change_Cash_Operator = true;

                    var result = await interfaceSwitching.ShowDialog<bool?>(this);

                    if (!enable_delete)
                    {
                        await MessageBoxHelper.Show("Вам запрещено удалять документы",
                            "Права доступа",
                            MessageBoxButton.OK,
                            MessageBoxType.Warning, this);
                        return;
                    }
                }

                var reasonsDialog = new ReasonsDeletionCheck();
                reasonsDialog.Title = "Удаление документа";

                StopFocusKeeper();
                var dialogResult = await reasonsDialog.ShowDialog<bool?>(this);

                if (dialogResult != true || string.IsNullOrEmpty(reasonsDialog.Reason))
                {
                    Console.WriteLine("⚠ Удаление документа отменено пользователем");
                    return;
                }

                this.comment.Text += " >>" + reasonsDialog.Reason + "<<";

                // Оптимизация: вызываем расчет суммы 1 раз вместо 2
                decimal sumToDelete = calculation_of_the_sum_of_the_document();

                // 2. Обертка опасной операции (работа с БД)
                try
                {
                    await write_new_document(0, sumToDelete, "0", "0", false, "0", "0", "0", "1");

                    closing = false;
                    this.Close(); // Закрываем окно только если запись в БД прошла успешно
                }
                catch (Exception ex)
                {
                    // Если БД упала, окно НЕ закрывается, показываем ошибку
                    Console.Error.WriteLine($"Ошибка при записи удаляемого документа: {ex.Message}");
                    await MessageBoxHelper.Show($"Ошибка при удалении документа:\n{ex.Message}", "Ошибка БД",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                    // Не делаем return, чтобы внешний finally восстановил фокус, так как окно осталось открытым
                }
            }
            catch (Exception ex)
            {
                // Глобальный перехват непредвиденных ошибок
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "DeletedThisDocument");
                await MessageBoxHelper.Show($"Непредвиденная ошибка:\n{ex.Message}", "Ошибка", MessageBoxButton.OK,
                    MessageBoxType.Error, this);
            }
            finally
            {
                // Восстанавливаем фокус только если окно НЕ закрывается
                // Логика: closing = false устанавливается только при успешной записи в БД перед this.Close().
                // Если closing == true, значит произошла отмена или ошибка БД, и окно остается открытым.
                if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0 && closing)
                {
                    StartFocusKeeper();
                }

                IsShowingModal = false;
            }
        }

        private async Task<bool?> ShowQueryWindowBarcode(int call_type, int count, int num_doc)
        {
            // 1. Защита от двойного вызова
            if (this.IsShowingModal)
            {
                Console.WriteLine("⚠ ShowQueryWindowBarcode уже выполняется, пропуск.");
                return null;
            }

            IsShowingModal = true;
            bool? result = null;

            InputActionBarcode dialog = null;
            StopFocusKeeper();

            try
            {
                dialog = new InputActionBarcode();
                dialog.count = count;
                dialog.num_doc = num_doc;
                dialog.call_type = 1;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.CanResize = false;
                dialog.SystemDecorations = SystemDecorations.None;
                dialog.Topmost = true;

                result = await dialog.ShowModalBlocking(this);
                string enteredBarcode = dialog.EnteredBarcode; // Сохраняем значение
                if (result == true && !string.IsNullOrEmpty(enteredBarcode))
                {
                    if (!(await CheckAction(enteredBarcode)))
                    {
                        await MessageBoxHelper.Show("Акция с таким штрихкодом не найдена", "Проверка ввода",
                            MessageBoxButton.OK, MessageBoxType.Warning, this);
                    }
                    else
                    {
                        if (enteredBarcode.Trim().Length > 4)
                        {
                            if (action_barcode_list.IndexOf(enteredBarcode) == -1)
                            {
                                action_barcode_list.Add(enteredBarcode); //Для обычных акций
                            }
                        }
                        else
                        {
                            if (action_barcode_bonus_list.IndexOf(enteredBarcode) == -1)
                            {
                                action_barcode_bonus_list.Add(enteredBarcode); //Для бонусных акций
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка: {ex.Message}");
                await MessageBoxHelper.Show($"Ошибка: {ex.Message}", "Поиск клиента", MessageBoxButton.OK,
                    MessageBoxType.Error, this);
            }
            finally
            {
                //dialog?.Close();
                InputSearchProduct.Focus();

                if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0)
                {
                    StartFocusKeeper();
                }

                IsShowingModal = false; // Обязательно сбрасываем флаг
            }

            return result;
        }

        /*Проверяет есть ли акция с таким штрихкодом в настоящее время или нет ?
         * если есть возвращает true иначе false
         */
        public async Task<bool> CheckAction(string barcode)
        {
            if (barcode.Trim().Length == 0)
            {
                return false;
            }

            NpgsqlConnection? conn = null;
            NpgsqlCommand? command = null;
            int count_action = 0;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query = "";
                if (barcode.Trim().Length > 4)
                {
                    query = "SELECT COUNT(*) FROM action_header WHERE '" + DateTime.Now.Date.ToString("yyy-MM-dd") +
                            "' between date_started AND date_end AND TRIM(barcode)='" + barcode + "'";
                }
                else
                {
                    query = "SELECT COUNT(*) FROM action_header WHERE '" + DateTime.Now.Date.ToString("yyy-MM-dd") +
                            "' between date_started AND date_end AND TRIM(promo_code)='" + barcode + "'";
                }

                command = new NpgsqlCommand(query, conn);
                count_action = Convert.ToInt32(command.ExecuteScalar());
                conn.Close();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибка при работе с базой данных " + ex.Message, "CheckAction",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }

            finally
            {
                if (conn != null)
                {
                    if (conn?.State == ConnectionState.Open)
                    {
                        conn.Close();
                    }
                }
            }

            if (count_action > 0)
            {
                return true;
            }
            else
            {
                return false;
            }
        }

        private async void ShowSimpleClientDialog()
        {
            // 1. Защита от двойного вызова
            if (this.IsShowingModal)
            {
                Console.WriteLine("⚠ ShowSimpleClientDialog уже выполняется, пропуск.");
                return;
            }

            IsShowingModal = true;
            InputActionBarcode? dialog = null;
            StopFocusKeeper();

            try
            {
                if (this.Client.Tag != null) return;

                dialog = new InputActionBarcode();
                dialog.call_type = 7;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                dialog.CanResize = false;
                dialog.SystemDecorations = SystemDecorations.None;
                dialog.Topmost = true;

                bool? result = await dialog.ShowModalBlocking(this);
                string enteredBarcode = dialog.EnteredBarcode; // Сохраняем значение

                if (result == true && !string.IsNullOrEmpty(enteredBarcode))
                {
                    ProcessClientDiscount(enteredBarcode);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка: {ex.Message}");
                await MessageBoxHelper.Show($"Ошибка: {ex.Message}", "Поиск клиента", MessageBoxButton.OK,
                    MessageBoxType.Error, this);
            }
            finally
            {
                await MessageBoxHelper.ActivateWindow(this);
                InputSearchProduct.Focus();
                // Добавляем await
                await Dispatcher.UIThread.InvokeAsync(() => { this.InputSearchProduct.Focus(); },
                    DispatcherPriority.Render);
                if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0)
                {
                    StartFocusKeeper();
                }

                IsShowingModal = false; // Обязательно сбрасываем флаг
            }
        }


        //private async Task CheckControls()
        //{
        //    try
        //    {


        //        Console.WriteLine("=== Проверка и заполнение контролов ===");

        //        BtnFillOnSales = this.FindControl<Button>("btn_fill_on_sales");
        //        if (BtnFillOnSales != null)
        //        {
        //            BtnFillOnSales.Click += BtnFillOnSales_Click;
        //        }

        //        CheckType = this.FindControl<ComboBox>("check_type");

        //        if (CheckType != null)
        //        {
        //            CheckType.SelectionChanged += CheckType_SelectionChanged;
        //        }


        //        Client = this.FindControl<TextBox>("client");
        //        NumCash = this.FindControl<TextBox>("num_cash");
        //        User = this.FindControl<TextBox>("user");
        //        Comment = this.FindControl<TextBox>("comment");
        //        LastTovar = this.FindControl<TextBox>("last_tovar"); // Если решили сделать публичным

        //        ClientBarcodeOrPhone = this.FindControl<TextBox>("client_barcode");
        //        if (ClientBarcodeOrPhone != null)
        //        {
        //            ClientBarcodeOrPhone.KeyDown += ClientBarcodeOrPhone_KeyDown;
        //        }

        //        //client_barcode
        //        NumSales = this.FindControl<TextBox>("txtB_num_sales");
        //        InputSearchProduct = this.FindControl<TextBox>("txtB_search_product");
        //        InputSearchProduct.Focus();

        //        // Подписка на события поиска товара
        //        if (InputSearchProduct != null)
        //        {
        //            InputSearchProduct.KeyDown += InputSearchProduct_KeyDown;
        //            // Или: InputSearchProduct.KeyDown += OnSearchProductKeyDown;
        //        }

        //        Pay = this.FindControl<Button>("pay");

        //        Pay.Click += Pay_Click;

        //        _tabProducts = this.FindControl<TabItem>("tabProducts");
        //        _tabCertificates = this.FindControl<TabItem>("tabCertificates");

        //        btn_get_name.Click += btn_get_name_Click;

        //        Console.WriteLine("✓ Все основные контролы проверены");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Ошибка при проверке контролов: {ex.Message}");
        //        await Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"Ошибка при проверке контролов: {ex.Message}", "Проверка контролов",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //    }
        //}



        // ═══════════════════════════════════════════════════════════════
        // ПОЛЯ КЛАССА: снимок типа операции (живёт вне UI)
        // ═══════════════════════════════════════════════════════════════
        // 0 = Продажа, 1 = Возврат, 2 = Коррекция.
        // Фиксируется в UI-потоке при инициализации, при переключении комбобокса
        // и при старте платежа. Бизнес-логика (валидация терминальных данных)
        // читает ЭТО ПОЛЕ, а не контрол: чтение SelectedIndex по факту ответа
        // терминала — гонка с SelectionChanged и риск прочитать уже
        // переключённое или сброшенное значение.
        private int _checkTypeValue = 0;

        /// <summary> Текущий тип операции: 0 продажа, 1 возврат, 2 коррекция. </summary>
        private int CheckTypeValue
        {
            get { return _checkTypeValue; }
        }

        // ═══════════════════════════════════════════════════════════════
        // ПРОВЕРКА И ЗАПОЛНЕНИЕ КОНТРОЛОВ
        // ═══════════════════════════════════════════════════════════════
        private async Task CheckControls()
        {
            try
            {
                Console.WriteLine("=== Проверка и заполнение контролов ===");

                // ---- Кнопки ----
                BtnFillOnSales = this.FindControl<Button>("btn_fill_on_sales");
                if (BtnFillOnSales != null)
                {
                    BtnFillOnSales.Click += BtnFillOnSales_Click;
                }

                // ---- Тип чека (продажа/возврат/коррекция) ----
                CheckType = this.FindControl<ComboBox>("check_type");
                if (CheckType != null)
                {
                    CheckType.SelectionChanged += CheckType_SelectionChanged;
                    // Если при открытии формы комбобокс уже стоит не на продаже
                    // (значение по умолчанию из разметки) — снимаем тип СЕЙЧАС,
                    // чтобы поле не отставало от реального состояния:
                    SyncCheckTypeValue();
                }

                // ---- Текстовые поля ----
                Client = this.FindControl<TextBox>("client");
                NumCash = this.FindControl<TextBox>("num_cash");
                User = this.FindControl<TextBox>("user");
                Comment = this.FindControl<TextBox>("comment");
                LastTovar = this.FindControl<TextBox>("last_tovar");

                //ClientBarcodeOrPhone = this.FindControl<TextBox>("client_barcode");
                //if (ClientBarcodeOrPhone != null)
                //{
                //    ClientBarcodeOrPhone.KeyDown += ClientBarcodeOrPhone_KeyDown;
                //}

                NumSales = this.FindControl<TextBox>("txtB_num_sales");

                // ---- Поиск товара ----
                InputSearchProduct = this.FindControl<TextBox>("txtB_search_product");
                if (InputSearchProduct != null)
                {
                    InputSearchProduct.KeyDown += InputSearchProduct_KeyDown;

                    // Откладываем фокус до полной сборки визуального дерева:
                    // синхронный Focus() в инициализации часто уходит впустую.
                    // Приоритет не указываем: DispatcherPriority.Loaded есть не во всех
                    // версиях Avalonia, Post без приоритета работает везде.
                    Dispatcher.UIThread.Post(new Action(() =>
                    {
                        if (InputSearchProduct != null)
                        {
                            InputSearchProduct.Focus();
                        }
                    }));
                }

                // ---- Оплата ----
                Pay = this.FindControl<Button>("pay");
                if (Pay != null)
                {
                    Pay.Click += Pay_Click;
                }

                // ---- Вкладки ----
                _tabProducts = this.FindControl<TabItem>("tabProducts");
                _tabCertificates = this.FindControl<TabItem>("tabCertificates");

                // ---- Всплывающая кнопка ----
                if (btn_get_name != null)
                {
                    btn_get_name.Click += btn_get_name_Click;
                }

                // ---- Контроль целостности: ненайденные контролы — единым списком в лог ----
                // Ценность списка — в полноте: «кнопка не реагирует» при живом приложении
                // почти всегда = контрол переименован в разметке; причина будет в логе,
                // а не в NRE-стеке в случайном месте.
                List<string> missing = new List<string>();
                if (BtnFillOnSales == null) missing.Add("btn_fill_on_sales");
                if (CheckType == null) missing.Add("check_type");
                if (Client == null) missing.Add("client");
                if (NumCash == null) missing.Add("num_cash");
                if (User == null) missing.Add("user");
                if (Comment == null) missing.Add("comment");
                if (LastTovar == null) missing.Add("last_tovar");
                //if (ClientBarcodeOrPhone == null) missing.Add("client_barcode");
                if (NumSales == null) missing.Add("txtB_num_sales");
                if (InputSearchProduct == null) missing.Add("txtB_search_product");
                if (Pay == null) missing.Add("pay");
                if (_tabProducts == null) missing.Add("tabProducts");
                if (_tabCertificates == null) missing.Add("tabCertificates");
                if (btn_get_name == null) missing.Add("btn_get_name");

                if (missing.Count > 0)
                {
                    string names = string.Join(", ", missing);

                    Console.WriteLine("⚠ Не найдены контролы: " + names);

                    // Ошибка целостности UI — в errors_log: разметка и код разъехались.
                    // Это инцидент для ИТ (кнопка/поле не работают), не аудит — потому
                    // errors_log, а не logs.
                    MainStaticClass.WriteRecordErrorLog(
                        "Не найдены контролы: " + names,        // errorMessage
                        "CheckControls",                        // methodName
                        numdoc,                                 // numDoc
                        MainStaticClass.CashDeskNumber,         // cashDeskNumber
                        "UI integrity: контролы отсутствуют в разметке");   // description
                }

                Console.WriteLine("✓ Все основные контролы проверены");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при проверке контролов: {ex.Message}");
                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"Ошибка при проверке контролов: {ex.Message}", "Проверка контролов",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        /// <summary>
        /// Снимок текущего типа чека из комбобокса в ПОЛЕ ДАННЫХ.
        /// Вызывается: при инициализации (CheckControls), при переключении
        /// (CheckType_SelectionChanged) и при старте платежа (Pay_Click).
        ///
        /// ЗАЩИТА ОТ -1 (пустой/сброшенный комбобокс): НЕ подменяем нулём —
        /// это тихо переквалифицировало бы возврат/коррекцию в продажу и вернуло
        /// ложное критическое окно «возврат невозможен». Сохраняем последний
        /// достоверный снимок. Отсечение сброшенной формы — в Pay_Click, там
        /// -1 обрабатывается явно («не начинать операцию»).
        /// </summary>
        private void SyncCheckTypeValue()
        {
            if (CheckType != null)
            {
                int index = CheckType.SelectedIndex;

                if (index >= 0)
                {
                    _checkTypeValue = index;      // 0 продажа, 1 возврат, 2 коррекция
                }
            }
        }

        private async void BtnFillOnSales_Click(object? sender, RoutedEventArgs e)
        {
            await MessageBoxHelper.Show(
                "Уменьшение количества происходит по нажатию на кнопку -(минус) на цифровой клавиатуре, увеличение + ",
                "Возврат товара", MessageBoxButton.OK, MessageBoxType.Info, this);
            await FillOnSalesAsync();
        }

        #region Заполнение возврата из продажи

        /// <summary>
        /// Заполнение товаров по чеку продажи (для возврата)
        /// </summary>
        private async Task FillOnSalesAsync()
        {
            try
            {
                // Проверяем, что номер чека введен
                if (string.IsNullOrWhiteSpace(NumSales?.Text))
                {
                    await MessageBox.Show("Введите номер чека продажи",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning,
                        this);
                    return;
                }

                // Проверяем, что это чек возврата
                if (CheckType.SelectedIndex != 1)
                {
                    await MessageBox.Show("Данная функция доступна только для чеков возврата",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning,
                        this);
                    return;
                }

                // Подтверждение перезаполнения
                if (_productsData.Count > 0)
                {
                    var result = await MessageBox.Show(
                        "Перезаполнить товары в чеке?",
                        "Подтверждение",
                        MessageBoxButton.YesNo,
                        MessageBoxType.Question,
                        this);

                    if (result != MessageBoxResult.Yes)
                        return;

                    // Очищаем текущие товары
                    _productsData.Clear();
                    _certificatesData.Clear();
                    RefreshProductsGrid();
                    UpdateTotalSum();
                }

                // Загружаем товары из указанного чека продажи
                await LoadSalesItemsAsync(NumSales.Text.Trim());

                // Обновляем общую сумму
                UpdateTotalSum();

                // Выделяем первую строку, если есть товары
                if (_productsData.Count > 0)
                {
                    SelectProductRow(0);
                    _productsScrollViewer?.Focus();
                }

                // Блокируем ввод товаров
                //if (txtB_search_product != null)
                //    txtB_search_product.IsEnabled = false;


                if (InputSearchProduct != null)
                    InputSearchProduct.IsEnabled = false;
                if (CheckType != null)
                    CheckType.IsEnabled = false;
                if (NumSales != null)
                    NumSales.IsEnabled = false;
                if (btn_fill_on_sales != null)
                    btn_fill_on_sales.IsEnabled = false;

                // Показываем информацию о чеках продажи
                if (!string.IsNullOrEmpty(sale_id_transaction_terminal) ||
                    !string.IsNullOrEmpty(sale_code_authorization_terminal))
                {
                    Comment.Text = $"По чеку №{NumSales.Text} от {sale_date:dd.MM.yyyy HH:mm}";
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в FillOnSalesAsync: {ex.Message}");
                await MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);
            }
        }


        /// <summary>
        /// Загрузка товаров из чека продажи с учетом возвратов
        /// </summary>
        private async Task LoadSalesItemsAsync(string documentNumber)
        {
            MainStaticClass.write_event_in_log($"Загрузка товаров по чеку продажи №{documentNumber}",
                "Документ чек",
                numdoc.ToString());

            NpgsqlConnection? conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                await conn.OpenAsync();

                //    // 1. Получаем информацию о чеке продажи
                //    string query = @"
                //SELECT id_transaction_terminal, code_authorization_terminal, date_time_write, 
                //       non_cash_money, guid, extra 
                //FROM checks_header 
                //WHERE document_number = @docNumber";
                // 1. Получаем информацию о чеке продажи
                string query = @"
                SELECT id_transaction_terminal, code_authorization_terminal, date_time_write,
                non_cash_money, cash_money,sertificate_money, guid, extra FROM checks_header
                WHERE document_number = @docNumber";

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@docNumber", Convert.ToInt64(documentNumber));
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            sale_id_transaction_terminal = reader["id_transaction_terminal"]?.ToString() ?? "";
                            sale_code_authorization_terminal = reader["code_authorization_terminal"]?.ToString() ?? "";
                            sale_date = Convert.ToDateTime(reader["date_time_write"]);
                            sale_non_cash_money = Convert.ToDecimal(reader["non_cash_money"]);
                            sale_cash_money = reader.GetDecimal(reader.GetOrdinal("cash_money"));
                            sale_sertificate_money = reader.GetDecimal(reader.GetOrdinal("sertificate_money"));
                            id_sale = reader["guid"]?.ToString() ?? "";
                            Extra = Convert.ToBoolean(reader["extra"]);
                        }
                        else
                        {
                            await MessageBoxHelper.Show($"Чек продажи №{documentNumber} не найден за последние 14 дней",
                                "Информация",
                                MessageBoxButton.OK,
                                MessageBoxType.Warning,
                                this);
                            return;
                        }
                    }
                }

                // 2. Получаем товары из чека продажи и вычитаем возвращенные
                query = @"
            SELECT 
                dt.tovar_code, 
                dt.name,
                SUM(dt.quantity) AS quantity,
                dt.price, 
                dt.price_at_a_discount, 
                SUM(dt.sum) AS sum,
                SUM(dt.sum_at_a_discount) AS sum_at_a_discount, 
                dt.id_transaction,
                dt.client,
                dt.item_marker,
                dt.fractional,
                dt.its_marked,
                dt.its_certificate
            FROM (
                -- Товары из чека продажи
                SELECT 
                    ct.tovar_code, 
                    t.name,
                    ct.quantity AS quantity, 
                    ct.price, 
                    ct.price_at_a_discount, 
                    ct.sum, 
                    ct.sum_at_a_discount,
                    ch.id_transaction, 
                    ch.client, 
                    ct.item_marker,
                    t.fractional,
                    t.its_marked,
                    t.its_certificate
                FROM checks_table ct
                LEFT JOIN tovar t ON ct.tovar_code = t.code
                LEFT JOIN checks_header ch ON ct.document_number = ch.document_number
                WHERE ct.guid = @id_sale 
                  AND ch.check_type = 0 
                  AND ch.its_deleted = 0
                  AND ch.date_time_write BETWEEN @date_start AND @date_end
                
                UNION ALL
                
                -- Возвращенные товары (с минусом)
                SELECT 
                    ct.tovar_code, 
                    t.name,
                    -ct.quantity, 
                    ct.price, 
                    ct.price_at_a_discount, 
                    -ct.sum, 
                    -ct.sum_at_a_discount, 
                    ch.id_transaction,
                    ch.client, 
                    ct.item_marker,
                    t.fractional,
                    t.its_marked,
                    t.its_certificate
                FROM checks_table ct
                LEFT JOIN tovar t ON ct.tovar_code = t.code
                LEFT JOIN checks_header ch ON ct.document_number = ch.document_number
                WHERE ch.id_sale = @id_sale 
                  AND ch.check_type = 1 
                  AND ch.its_deleted = 0
                  AND ch.date_time_write BETWEEN @date_start AND @date_end
            ) AS dt
            GROUP BY 
                dt.tovar_code, 
                dt.name, 
                dt.price, 
                dt.price_at_a_discount, 
                dt.id_transaction,
                dt.client,
                dt.item_marker,
                dt.fractional,
                dt.its_marked,
                dt.its_certificate
            HAVING SUM(dt.quantity) > 0";

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id_sale", id_sale);
                    cmd.Parameters.AddWithValue("@date_start", DateTime.Now.AddDays(-14).Date);
                    cmd.Parameters.AddWithValue("@date_end", DateTime.Now.AddDays(1).Date);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        bool hasItems = false;

                        while (await reader.ReadAsync())
                        {
                            hasItems = true;

                            //int saleQuantity = Convert.ToInt32(reader["quantity"]);
                            decimal saleQuantity = Convert.ToDecimal(reader["quantity"]);
                            bool isCertificate = Convert.ToBoolean(reader["its_certificate"]);

                            // Получаем цены и суммы для проверки
                            decimal priceAtDiscount = Convert.ToDecimal(reader["price_at_a_discount"]);
                            decimal price = Convert.ToDecimal(reader["price"]);
                            decimal sum = Convert.ToDecimal(reader["sum"]);
                            decimal sumAtDiscount = Convert.ToDecimal(reader["sum_at_a_discount"]);

                            // ═══════════════════════════════════════════════════
                            // РАЗДЕЛЕНИЕ СЕРТИФИКАТОВ:
                            // Если это сертификат И цена/сумма отрицательные -> это сертификат ОПЛАТЫ (во вкладку сертификатов)
                            // Если это сертификат И цена/сумма положительные -> это ПРОДАННЫЙ сертификат (в таблицу товаров как обычный товар)
                            // ═══════════════════════════════════════════════════
                            if (isCertificate && priceAtDiscount < 0)
                            {
                                // Это сертификат оплаты — добавляем во вкладку сертификатов
                                var certItem = new CertificateItem
                                {
                                    Code = reader["tovar_code"].ToString(),
                                    Certificate = reader["name"].ToString().Trim(),
                                    Nominal = Math.Abs(sumAtDiscount),
                                    Barcode = reader["item_marker"].ToString().Replace("vasya2021", "'").Trim()
                                };
                                _certificatesData.Add(certItem);
                            }
                            else
                            {
                                // Это обычный товар ИЛИ проданный сертификат (сумма > 0)
                                // Проданные сертификаты возвращаются как обычные товары

                                ProductFlags flags = ProductFlags.None;
                                if (isCertificate) flags |= ProductFlags.Certificate;
                                if (Convert.ToBoolean(reader["its_marked"])) flags |= ProductFlags.Marked;
                                if (Convert.ToBoolean(reader["fractional"])) flags |= ProductFlags.Fractional;

                                var productData = new ProductData(
                                    Convert.ToInt64(reader["tovar_code"]),
                                    reader["name"].ToString().Trim(),
                                    price,
                                    flags
                                );

                                if (string.IsNullOrEmpty(id_transaction_sale))
                                {
                                    id_transaction_sale = reader["id_transaction"]?.ToString() ?? "";
                                }

                                if (!string.IsNullOrEmpty(reader["client"]?.ToString()))
                                {
                                    string clientCode = reader["client"].ToString().Trim();
                                    if (!string.IsNullOrEmpty(clientCode) && Client != null)
                                    {
                                        Client.Tag = clientCode;
                                        Client.Text = clientCode;
                                        //if (ClientBarcodeOrPhone != null)
                                        //    ClientBarcodeOrPhone.IsEnabled = false;
                                    }
                                }

                                var productItem = new ProductItem
                                {
                                    Code = Convert.ToInt32(reader["tovar_code"]),
                                    Tovar = reader["name"].ToString().Trim(),
                                    Quantity = saleQuantity,
                                    MaxQuantity = saleQuantity,
                                    Price = price,
                                    PriceAtDiscount = priceAtDiscount,
                                    Sum = sum,
                                    SumAtDiscount = sumAtDiscount,
                                    Action = 0,
                                    Gift = 0,
                                    Action2 = 0,
                                    Mark = reader["item_marker"]?.ToString().Replace("vasya2021", "'").Trim() ?? "0",
                                    IsSertificate =
                                        isCertificate, // Флаг сохраняется, чтобы логика чека понимала, что это сертификат
                                    IsFractional = Convert.ToBoolean(reader["fractional"]),
                                    IsMarked = Convert.ToBoolean(reader["its_marked"])
                                };

                                _productsData.Add(productItem);
                                Console.WriteLine(
                                    $"✓ Добавлен товар: {productItem.Tovar}, кол-во: {productItem.Quantity}, сертификат: {productItem.IsSertificate}");
                            }
                        }

                        if (!hasItems)
                        {
                            await MessageBoxHelper.Show(
                                $"В чеке продажи №{documentNumber} нет доступных для возврата товаров",
                                "Информация",
                                MessageBoxButton.OK,
                                MessageBoxType.Info,
                                this);
                        }
                    }
                }

                // 3. Обновляем Grid
                if (_productsData.Count > 0 || _certificatesData.Count > 0)
                {
                    RefreshProductsGrid();

                    if (_certificatesData.Count > 0 && _certificatesTableGrid != null)
                    {
                        while (_certificatesTableGrid.RowDefinitions.Count > 1)
                            _certificatesTableGrid.RowDefinitions.RemoveAt(_certificatesTableGrid.RowDefinitions.Count -
                                                                           1);

                        var elementsToRemove = _certificatesTableGrid.Children
                            .Where(c => Grid.GetRow(c) > 0)
                            .ToList();

                        foreach (var element in elementsToRemove)
                            _certificatesTableGrid.Children.Remove(element);

                        _certificatesCurrentRow = 1;
                        AddCertificatesGridRows(_certificatesTableGrid, ref _certificatesCurrentRow, _certificatesData);
                    }

                    if (InputSearchProduct != null)
                    {
                        InputSearchProduct.IsEnabled = false;
                        InputSearchProduct.Text = string.Empty;
                    }

                    if (btn_fill_on_sales != null)
                    {
                        btn_fill_on_sales.IsEnabled = false;
                    }

                    MainStaticClass.write_event_in_log(
                        $"Загружено товаров: {_productsData.Count}, сертификатов: {_certificatesData.Count}",
                        "Документ чек", numdoc.ToString());
                    await write_new_document(0, calculation_of_the_sum_of_the_document(), "0", "0", false, "0", "0",
                        "0", "0");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка БД: {ex.Message}");
                await MessageBoxHelper.Show($"Ошибка базы данных: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);
                throw;
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                    await conn.CloseAsync();
            }
        }

        #endregion


        /// <summary>
        /// Создать резервную копию данных товаров (аналог клонирования ListView)
        /// </summary>
        private void BackupProductsData()
        {
            MainStaticClass.write_event_in_log(" Копируем табличную часть в резервную копию ", "Документ чек",
                numdoc.ToString());

            _productsDataBackup.Clear();

            foreach (var product in _productsData)
            {
                var backupItem = new ProductItem
                {
                    Code = product.Code,
                    Tovar = product.Tovar,
                    Quantity = product.Quantity,
                    Price = product.Price,
                    PriceAtDiscount = product.PriceAtDiscount,
                    Sum = product.Sum,
                    SumAtDiscount = product.SumAtDiscount,
                    Action = product.Action,
                    Gift = product.Gift,
                    Action2 = product.Action2,
                    Mark = product.Mark,

                    // Критичные флаги
                    IsSertificate = product.IsSertificate,
                    IsFractional = product.IsFractional,
                    IsMarked = product.IsMarked,

                    // Сохраняем ограничение для возвратов
                    MaxQuantity =
                        product.MaxQuantity //при возврате и возврате из окна оплаты не позволит увеличить количество свыше проданного, там при оплате оно провериттся, но лучше проверять везде и всегда 
                };

                _productsDataBackup.Add(backupItem);
            }

            Console.WriteLine($"✓ Создана резервная копия: {_productsDataBackup.Count} записей");
        }

        /// <summary>
        /// Восстановить данные из резервной копии
        /// </summary>
        /// <summary>
        /// Восстановить данные из резервной копии
        /// </summary>
        private void RestoreProductsData()
        {
            MainStaticClass.write_event_in_log(" Восстанавливаем табличную часть из резервной копии ", "Документ чек",
                numdoc.ToString());

            // Очищаем текущие данные
            _productsData.Clear();

            // Копируем из резервной копии
            foreach (var backupItem in _productsDataBackup)
            {
                var restoredItem = new ProductItem
                {
                    Code = backupItem.Code,
                    Tovar = backupItem.Tovar,
                    Quantity = backupItem.Quantity,
                    Price = backupItem.Price,
                    PriceAtDiscount = backupItem.PriceAtDiscount,
                    Sum = backupItem.Sum,
                    SumAtDiscount = backupItem.SumAtDiscount,
                    Action = backupItem.Action,
                    Gift = backupItem.Gift,
                    Action2 = backupItem.Action2,
                    Mark = backupItem.Mark,

                    // ★★★ ВОССТАНАВЛИВАЕМ ФЛАГИ ★★★
                    IsSertificate = backupItem.IsSertificate,
                    IsFractional = backupItem.IsFractional,
                    IsMarked = backupItem.IsMarked,
                    MaxQuantity = backupItem.MaxQuantity
                };

                _productsData.Add(restoredItem);
            }

            // Обновляем Grid
            RefreshProductsGrid();

            // Выделяем первую строку если есть данные
            if (_productsData.Count > 0)
            {
                SelectProductRow(0);
            }

            Console.WriteLine($"✓ Восстановлено из резервной копии: {_productsData.Count} записей");
        }

        private async void Pay_Click(object? sender, RoutedEventArgs e)
        {

            // Защита от печати просроченных Extra-чеков (даже через горячие клавиши)
            if (!IsNewCheck && this.Extra && !string.IsNullOrEmpty(date_time_write))
            {
                string[] expectedFormats = { "yyyy-MM-dd HH:mm:ss", "dd-MM-yyyy HH:mm:ss", "dd.MM.yyyy HH:mm:ss", "yyyy.MM.dd HH:mm:ss" };
                if (DateTime.TryParseExact(date_time_write.Trim(), expectedFormats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dtWrite))
                {
                    if (dtWrite.Date != DateTime.Now.Date)
                    {
                        await MessageBoxHelper.Show(
                            "Печать чеков с признаком 'Extra' доступна только день в день!", 
                            "Ограничение печати", 
                            MessageBoxButton.OK, MessageBoxType.Warning, this);
                        return;
                    }
                }
            }

            Console.WriteLine($"Перед проверкой возможности печати");
            if (await MainStaticClass.PrintingUsingLibraries() == 1)
            {
                if (MainStaticClass.GetFiscalsForbidden)
                {
                    await MessageBoxHelper.Show("Вам запрещена печать на фискальном регистраторе",
                        "Проверки при печати", MessageBoxButton.OK, MessageBoxType.Error, this);
                    return;
                }
            }

            Console.WriteLine($"После проверки возможности печати");


            if (IsNewCheck)
            {
                // ПРОВЕРКА 1: Количество товаров в чеке (новый чек)
                if (CheckType.SelectedIndex == 0) // Только для чека "Продажа"
                {
                    int productCount = _productsData.Count; // Используем коллекцию данных

                    if (productCount < 3)
                    {
                        await MessageBoxHelper.Show("В чеке менее 3 строк, предложить покупателю доп.товар.",
                            "В чеке менее 3 строк",
                            MessageBoxButton.OK,
                            MessageBoxType.Info,
                            this);
                        //return; // Прерываем дальнейшее выполнение
                    }
                }
            }

            recharge_note = "";
            print_to_button = 1;
            // Дополнительные проверки из вашего оригинального кода
            if (_productsData.Count == 0)
            {
                await MessageBoxHelper.Show("Нет строк", "Проверки перед записью документа", MessageBoxButton.OK,
                    MessageBoxType.Warning, this);
                return;
            }


            if (await GetItsDeletedDocument() == 1)
            {
                await MessageBoxHelper.Show("Удаленный чек не может быть распечатан", "Проверка при печати",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
                return;
            }

            TextBox InnText = this.FindControl<TextBox>("txtB_inn");
            TextBox NameOrgText = this.FindControl<TextBox>("txtB_name");

            // Проверка на null контролов
            if (InnText == null || NameOrgText == null) return;

            // Безопасное получение текста
            string inn = (InnText.Text ?? "").Trim();
            string name = (NameOrgText.Text ?? "").Trim();

            // Проверка заполнения полей (только одно из двух заполнено)
            bool onlyInnFilled = !string.IsNullOrEmpty(inn) && string.IsNullOrEmpty(name);
            bool onlyNameFilled = string.IsNullOrEmpty(inn) && !string.IsNullOrEmpty(name);

            if (onlyInnFilled || onlyNameFilled)
            {
                await MessageBoxHelper.Show("Если заполнен ИНН, то должно быть заполнено и наименование, и наоборот",
                    "Проверка при печати",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this
                );
                return;
            }



            if (IsNewCheck)
            {
                //kitchen_print(this);
                Console.WriteLine($"Перед show_pay_form()");
                show_pay_form();
            }
            else
            {
                if (MainStaticClass.Use_Fiscall_Print)
                {
                    if ((MainStaticClass.SystemTaxation != 3) && (MainStaticClass.SystemTaxation != 5))
                    {
                        if (!await ItcPrinted())
                        {
                            if (this.check_type.SelectedIndex == 0)
                            {
                                await fiscall_print_pay();
                            }
                            else
                            {
                                FiscallPrintDisburse(txtB_cash_money.Text, txtB_non_cash_money.Text);
                            }
                        }
                    }
                    else if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
                    {
                        if (!await ItcPrinted() || !await ItcPrintedP())
                        {
                            if (this.check_type.SelectedIndex == 0)
                            {
                                await fiscall_print_pay();
                            }
                            else
                            {
                                FiscallPrintDisburse(txtB_cash_money.Text, txtB_non_cash_money.Text);
                            }
                        }

                        //    }
                    }


                    this.Close();
                }
            }

        }

        private async void FiscallPrintDisburse(string cash_money, string non_cash_money)
        {
            decimal sum_pay = this.calculation_of_the_sum_of_the_document();
            if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
            {
                if (IsNewCheck)
                {
                    await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0", "0");
                }

                PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);
                await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                this.Close();
            }
            else
            {
                //string sum_pay = this.calculation_of_the_sum_of_the_document().ToString();
                if (IsNewCheck)
                {
                    await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0", "0");
                }

                PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                await printingUsingLibraries.print_sell_2_or_return_sell(this);
                this.Close();
            }
        }



        ///// <summary>
        ///// Восстанавливает маркировки в DataTable после обработки акций.
        ///// Строго запрещено создавать новые строки, если они не являются результатом разделения схлопнувшейся строки.
        ///// </summary>
        //private DataTable RestoreMarkingsAfterActions(DataTable dtProcessed, List<ProductItem> backup)
        //{
        //    DataTable dtFixed = dtProcessed.Copy();

        //    // Локальная функция для строгой валидации маркировки
        //    bool IsValidMarking(string mark)
        //    {
        //        if (string.IsNullOrWhiteSpace(mark)) return false;
        //        string trimmed = mark.Trim();
        //        if (trimmed == "0") return false;
        //        // Код маркировки (DataMatrix) не может быть короче 14 символов
        //        return trimmed.Length >= 14;
        //    }

        //    // 1. Собираем оригинальные маркировки из бэкапа по коду товара
        //    var backupMarkingsByCode = new Dictionary<int, List<string>>();
        //    foreach (var product in backup)
        //    {
        //        if (product.IsMarked && IsValidMarking(product.Mark))
        //        {
        //            if (!backupMarkingsByCode.TryGetValue(product.Code, out var list))
        //            {
        //                list = new List<string>();
        //                backupMarkingsByCode[product.Code] = list;
        //            }
        //            list.Add(product.Mark.Trim());
        //        }
        //    }

        //    if (backupMarkingsByCode.Count == 0)
        //        return dtFixed;

        //    // 2. Собираем текущие маркировки из обработанной таблицы (с защитой от дубликатов)
        //    var currentMarkingsByCode = new Dictionary<int, List<string>>();
        //    foreach (DataRow row in dtFixed.Rows)
        //    {
        //        string marking = (row["marking"] == DBNull.Value || row["marking"] == null) ? "" : row["marking"].ToString().Trim();

        //        if (IsValidMarking(marking))
        //        {
        //            int code = Convert.ToInt32(row["tovar_code"]);
        //            if (!currentMarkingsByCode.TryGetValue(code, out var list))
        //            {
        //                list = new List<string>();
        //                currentMarkingsByCode[code] = list;
        //            }

        //            // ВАЖНО: Добавляем только если такого кода еще нет (игнорируем дубликаты, созданные акциями)
        //            if (!list.Contains(marking))
        //            {
        //                list.Add(marking);
        //            }
        //            else
        //            {
        //                // Если нашли дубликат, логируем это как аномалию
        //                MainStaticClass.WriteRecordErrorLog(
        //                    "Обнаружен дубликат маркировки при восстановлении",
        //                    "RestoreMarkingsAfterActions",
        //                    this.numdoc,
        //                    MainStaticClass.CashDeskNumber,
        //                    $"Код: {code}, Марк: {marking}");
        //            }
        //        }
        //    }

        //    // 3. Формируем очереди потерянных маркировок
        //    var missingMarkingsQueues = new Dictionary<int, Queue<string>>();
        //    foreach (var kvp in backupMarkingsByCode)
        //    {
        //        int code = kvp.Key;
        //        var original = kvp.Value;
        //        var current = currentMarkingsByCode.TryGetValue(code, out var curList) ? curList : new List<string>();

        //        var missing = original.Except(current).ToList();
        //        if (missing.Count > 0)
        //            missingMarkingsQueues[code] = new Queue<string>(missing);
        //    }

        //    if (missingMarkingsQueues.Count == 0)
        //        return dtFixed;

        //    // Сохраняем первичный порядок чека из бэкапа в файл для разбора полетов
        //    SaveBackupToFile(backup, this.numdoc, MainStaticClass.CashDeskNumber);

        //    // 4. Восстановление: идём снизу вверх
        //    var rowsToAdd = new List<DataRow>();
        //    var rowsToRemove = new List<DataRow>();

        //    for (int i = dtFixed.Rows.Count - 1; i >= 0; i--)
        //    {
        //        DataRow row = dtFixed.Rows[i];
        //        int code = Convert.ToInt32(row["tovar_code"]);

        //        if (!missingMarkingsQueues.TryGetValue(code, out var queue) || queue.Count == 0)
        //            continue;

        //        string currentMarking = (row["marking"] == DBNull.Value || row["marking"] == null) ? "" : row["marking"].ToString().Trim();
        //        bool hasValidMarking = IsValidMarking(currentMarking);

        //        decimal qty = Convert.ToDecimal(row["quantity"]);
        //        decimal priceFull = Convert.ToDecimal(row["price"]);
        //        decimal priceDisc = Convert.ToDecimal(row["price_at_discount"]);

        //        // Если строка имеет ВАЛИДНУЮ маркировку, но quantity > 1 (ошибка группировки)
        //        if (hasValidMarking && qty > 1)
        //        {
        //            int totalQty = (int)qty;

        //            MainStaticClass.WriteRecordErrorLog(
        //                $"Акция сгруппировала маркированный товар (qty={qty})",
        //                "RestoreMarkingsAfterActions",
        //                this.numdoc,
        //                MainStaticClass.CashDeskNumber,
        //                $"Код: {code}, Марк: {currentMarking}");

        //            row["quantity"] = 1m;
        //            row["sum_full"] = Math.Round(1m * priceFull, 2);
        //            row["sum_at_discount"] = Math.Round(1m * priceDisc, 2);

        //            int marksInQueue = queue.Count;
        //            int remainingUnmarkedQty = totalQty - 1 - marksInQueue;

        //            for (int j = 0; j < marksInQueue; j++)
        //            {
        //                string missingMark = queue.Dequeue();
        //                DataRow newRow = dtFixed.NewRow();
        //                newRow.ItemArray = row.ItemArray; // Копируем ВСЕ данные, включая правильную акцию и цену!
        //                newRow["quantity"] = 1m;
        //                newRow["sum_full"] = Math.Round(1m * priceFull, 2);
        //                newRow["sum_at_discount"] = Math.Round(1m * priceDisc, 2);
        //                newRow["marking"] = missingMark;
        //                rowsToAdd.Add(newRow);
        //            }

        //            if (remainingUnmarkedQty > 0)
        //            {
        //                DataRow unmarkedRow = dtFixed.NewRow();
        //                unmarkedRow.ItemArray = row.ItemArray;
        //                unmarkedRow["quantity"] = remainingUnmarkedQty;
        //                unmarkedRow["sum_full"] = Math.Round(remainingUnmarkedQty * priceFull, 2);
        //                unmarkedRow["sum_at_discount"] = Math.Round(remainingUnmarkedQty * priceDisc, 2);
        //                unmarkedRow["marking"] = "0";
        //                rowsToAdd.Add(unmarkedRow);
        //            }

        //            continue;
        //        }

        //        // Если строка БЕЗ валидной маркировки
        //        if (!hasValidMarking)
        //        {
        //            if (qty == 1)
        //            {
        //                string restoredMark = queue.Dequeue();
        //                row["marking"] = restoredMark;

        //                MainStaticClass.WriteRecordErrorLog(
        //                    "Акция удалила маркировку из строки (qty=1)",
        //                    "RestoreMarkingsAfterActions",
        //                    this.numdoc,
        //                    MainStaticClass.CashDeskNumber,
        //                    $"Код: {code}, Восстановлена: {restoredMark}");
        //            }
        //            else if (qty > 1)
        //            {
        //                int unitsToExtract = Math.Min((int)qty, queue.Count);

        //                MainStaticClass.WriteRecordErrorLog(
        //                    $"Акция сгруппировала маркированный товар и удалила маркировки (qty={qty})",
        //                    "RestoreMarkingsAfterActions",
        //                    this.numdoc,
        //                    MainStaticClass.CashDeskNumber,
        //                    $"Код: {code}, Восстановлено маркировок: {unitsToExtract}");

        //                for (int j = 0; j < unitsToExtract; j++)
        //                {
        //                    string missingMark = queue.Dequeue();
        //                    DataRow newRow = dtFixed.NewRow();
        //                    newRow.ItemArray = row.ItemArray; // Копируем ВСЕ данные, включая правильную акцию и цену!
        //                    newRow["quantity"] = 1m;
        //                    newRow["sum_full"] = Math.Round(1m * priceFull, 2);
        //                    newRow["sum_at_discount"] = Math.Round(1m * priceDisc, 2);
        //                    newRow["marking"] = missingMark;
        //                    rowsToAdd.Add(newRow);
        //                }

        //                decimal remainingQty = qty - unitsToExtract;
        //                row["quantity"] = remainingQty;
        //                row["sum_full"] = Math.Round(remainingQty * priceFull, 2);
        //                row["sum_at_discount"] = Math.Round(remainingQty * priceDisc, 2);
        //                row["marking"] = "0";

        //                if (remainingQty == 0)
        //                    rowsToRemove.Add(row);
        //            }
        //        }
        //    }

        //    foreach (var newRow in rowsToAdd)
        //        dtFixed.Rows.Add(newRow);

        //    foreach (var row in rowsToRemove)
        //        dtFixed.Rows.Remove(row);

        //    // 5. БЕЗОПАСНЫЙ ЛОГГИНГ: Если маркировки всё ещё потеряны, просто фиксируем это.
        //    // МЫ БОЛЬШЕ НЕ СОЗДАЕМ НОВЫЕ СТРОКИ ИЗ БЭКАПА!
        //    foreach (var kvp in missingMarkingsQueues)
        //    {
        //        int code = kvp.Key;
        //        Queue<string> marks = kvp.Value;
        //        if (marks.Count == 0) continue;

        //        string lostMarks = string.Join(", ", marks);
        //        MainStaticClass.WriteRecordErrorLog(
        //            $"Не удалось восстановить маркировки для товара {code}. В таблице нет подходящих строк для их прикрепления.",
        //            "RestoreMarkingsAfterActions",
        //            this.numdoc,
        //            MainStaticClass.CashDeskNumber,
        //            $"Потерянные маркировки: {lostMarks}");
        //    }

        //    // 6. Очистка нулевых строк
        //    for (int i = dtFixed.Rows.Count - 1; i >= 0; i--)
        //    {
        //        if (Convert.ToDecimal(dtFixed.Rows[i]["quantity"]) == 0)
        //        {
        //            MainStaticClass.WriteRecordErrorLog(
        //                "Удаление строки с нулевым количеством при восстановлении маркировок",
        //                "RestoreMarkingsAfterActions",
        //                this.numdoc,
        //                MainStaticClass.CashDeskNumber,
        //                $"Код товара: {dtFixed.Rows[i]["tovar_code"]}");

        //            dtFixed.Rows.RemoveAt(i);
        //        }
        //    }

        //    return dtFixed;
        //}

        /// <summary>
        /// Восстанавливает маркировки (DataMatrix) и штрихкоды сертификатов в DataTable после обработки акций.
        /// Строго запрещено создавать новые строки, если они не являются результатом разделения схлопнувшейся строки.
        /// </summary>
        private DataTable RestoreMarkingsAfterActions(DataTable dtProcessed, List<ProductItem> backup)
        {
            DataTable dtFixed = dtProcessed.Copy();

            // Множество кодов товаров, которые являются сертификатами
            var certificateCodes = new HashSet<int>();
            foreach (var product in backup)
            {
                if (product.IsSertificate)
                {
                    certificateCodes.Add(product.Code);
                }
            }

            // Локальная функция для строгой валидации маркировки/штрихкода
            bool IsValidMarking(string mark, int productCode)
            {
                if (string.IsNullOrWhiteSpace(mark)) return false;
                string trimmed = mark.Trim();
                if (trimmed == "0") return false;

                // Если это сертификат, его штрихкод может быть любой длины (например, 13 символов EAN-13)
                if (certificateCodes.Contains(productCode))
                {
                    return trimmed.Length > 0;
                }

                // Для обычных товаров код маркировки (DataMatrix) не может быть короче 14 символов
                return trimmed.Length >= 14;
            }

            // 1. Собираем оригинальные маркировки из бэкапа по коду товара
            var backupMarkingsByCode = new Dictionary<int, List<string>>();
            foreach (var product in backup)
            {
                // ✅ КРИТИЧЕСКОЕ ИСПРАВЛЕНИЕ: 
                // У сертификатов IsMarked = false, поэтому добавляем проверку IsSertificate
                bool isRelevant = product.IsMarked || product.IsSertificate;

                if (isRelevant && IsValidMarking(product.Mark, product.Code))
                {
                    if (!backupMarkingsByCode.TryGetValue(product.Code, out var list))
                    {
                        list = new List<string>();
                        backupMarkingsByCode[product.Code] = list;
                    }

                    // Защита от дубликатов в самом бэкапе
                    if (!list.Contains(product.Mark.Trim()))
                    {
                        list.Add(product.Mark.Trim());
                    }
                }
            }

            if (backupMarkingsByCode.Count == 0)
                return dtFixed;

            // 2. Собираем текущие маркировки из обработанной таблицы (с защитой от дубликатов)
            var currentMarkingsByCode = new Dictionary<int, List<string>>();
            foreach (DataRow row in dtFixed.Rows)
            {
                string marking = (row["marking"] == DBNull.Value || row["marking"] == null)
                    ? ""
                    : row["marking"].ToString().Trim();
                int code = Convert.ToInt32(row["tovar_code"]);

                if (IsValidMarking(marking, code))
                {
                    if (!currentMarkingsByCode.TryGetValue(code, out var list))
                    {
                        list = new List<string>();
                        currentMarkingsByCode[code] = list;
                    }

                    // ВАЖНО: Добавляем только если такого кода еще нет (игнорируем дубликаты, созданные акциями)
                    if (!list.Contains(marking))
                    {
                        list.Add(marking);
                    }
                    else
                    {
                        // Если нашли дубликат, логируем это как аномалию
                        MainStaticClass.WriteRecordErrorLog(
                            "Обнаружен дубликат маркировки при восстановлении",
                            "RestoreMarkingsAfterActions",
                            this.numdoc,
                            MainStaticClass.CashDeskNumber,
                            $"Код: {code}, Марк: {marking}");
                    }
                }
            }

            // 3. Формируем очереди потерянных маркировок
            var missingMarkingsQueues = new Dictionary<int, Queue<string>>();
            foreach (var kvp in backupMarkingsByCode)
            {
                int code = kvp.Key;
                var original = kvp.Value;
                var current = currentMarkingsByCode.TryGetValue(code, out var curList) ? curList : new List<string>();

                var missing = original.Except(current).ToList();
                if (missing.Count > 0)
                    missingMarkingsQueues[code] = new Queue<string>(missing);
            }

            if (missingMarkingsQueues.Count == 0)
                return dtFixed;

            // Сохраняем первичный порядок чека из бэкапа в файл для разбора полетов
            SaveBackupToFile(backup, this.numdoc, MainStaticClass.CashDeskNumber);

            // 4. Восстановление: идём снизу вверх
            var rowsToAdd = new List<DataRow>();
            var rowsToRemove = new List<DataRow>();

            for (int i = dtFixed.Rows.Count - 1; i >= 0; i--)
            {
                DataRow row = dtFixed.Rows[i];
                int code = Convert.ToInt32(row["tovar_code"]);

                if (!missingMarkingsQueues.TryGetValue(code, out var queue) || queue.Count == 0)
                    continue;

                string currentMarking = (row["marking"] == DBNull.Value || row["marking"] == null)
                    ? ""
                    : row["marking"].ToString().Trim();
                bool hasValidMarking = IsValidMarking(currentMarking, code);

                decimal qty = Convert.ToDecimal(row["quantity"]);
                decimal priceFull = Convert.ToDecimal(row["price"]);
                decimal priceDisc = Convert.ToDecimal(row["price_at_discount"]);

                // Если строка имеет ВАЛИДНУЮ маркировку, но quantity > 1 (ошибка группировки)
                if (hasValidMarking && qty > 1)
                {
                    int totalQty = (int)qty;

                    MainStaticClass.WriteRecordErrorLog(
                        $"Акция сгруппировала маркированный товар (qty={qty})",
                        "RestoreMarkingsAfterActions",
                        this.numdoc,
                        MainStaticClass.CashDeskNumber,
                        $"Код: {code}, Марк: {currentMarking}");

                    row["quantity"] = 1m;
                    row["sum_full"] = Math.Round(1m * priceFull, 2);
                    row["sum_at_discount"] = Math.Round(1m * priceDisc, 2);

                    int marksInQueue = queue.Count;
                    int remainingUnmarkedQty = totalQty - 1 - marksInQueue;

                    for (int j = 0; j < marksInQueue; j++)
                    {
                        string missingMark = queue.Dequeue();
                        DataRow newRow = dtFixed.NewRow();
                        newRow.ItemArray = row.ItemArray;
                        newRow["quantity"] = 1m;
                        newRow["sum_full"] = Math.Round(1m * priceFull, 2);
                        newRow["sum_at_discount"] = Math.Round(1m * priceDisc, 2);
                        newRow["marking"] = missingMark;
                        rowsToAdd.Add(newRow);
                    }

                    if (remainingUnmarkedQty > 0)
                    {
                        DataRow unmarkedRow = dtFixed.NewRow();
                        unmarkedRow.ItemArray = row.ItemArray;
                        unmarkedRow["quantity"] = remainingUnmarkedQty;
                        unmarkedRow["sum_full"] = Math.Round(remainingUnmarkedQty * priceFull, 2);
                        unmarkedRow["sum_at_discount"] = Math.Round(remainingUnmarkedQty * priceDisc, 2);
                        unmarkedRow["marking"] = "0";
                        rowsToAdd.Add(unmarkedRow);
                    }

                    continue;
                }

                // Если строка БЕЗ валидной маркировки (например, акция затерла её нулем)
                if (!hasValidMarking)
                {
                    if (qty == 1)
                    {
                        string restoredMark = queue.Dequeue();
                        row["marking"] = restoredMark;

                        MainStaticClass.WriteRecordErrorLog(
                            "Акция удалила маркировку/штрихкод из строки (qty=1)",
                            "RestoreMarkingsAfterActions",
                            this.numdoc,
                            MainStaticClass.CashDeskNumber,
                            $"Код: {code}, Восстановлена: {restoredMark}");
                    }
                    else if (qty > 1)
                    {
                        int unitsToExtract = Math.Min((int)qty, queue.Count);

                        MainStaticClass.WriteRecordErrorLog(
                            $"Акция сгруппировала товар и удалила маркировки (qty={qty})",
                            "RestoreMarkingsAfterActions",
                            this.numdoc,
                            MainStaticClass.CashDeskNumber,
                            $"Код: {code}, Восстановлено маркировок: {unitsToExtract}");

                        for (int j = 0; j < unitsToExtract; j++)
                        {
                            string missingMark = queue.Dequeue();
                            DataRow newRow = dtFixed.NewRow();
                            newRow.ItemArray = row.ItemArray;
                            newRow["quantity"] = 1m;
                            newRow["sum_full"] = Math.Round(1m * priceFull, 2);
                            newRow["sum_at_discount"] = Math.Round(1m * priceDisc, 2);
                            newRow["marking"] = missingMark;
                            rowsToAdd.Add(newRow);
                        }

                        decimal remainingQty = qty - unitsToExtract;
                        row["quantity"] = remainingQty;
                        row["sum_full"] = Math.Round(remainingQty * priceFull, 2);
                        row["sum_at_discount"] = Math.Round(remainingQty * priceDisc, 2);
                        row["marking"] = "0";

                        if (remainingQty == 0)
                            rowsToRemove.Add(row);
                    }
                }
            }

            foreach (var newRow in rowsToAdd)
                dtFixed.Rows.Add(newRow);

            foreach (var row in rowsToRemove)
                dtFixed.Rows.Remove(row);

            // 5. БЕЗОПАСНЫЙ ЛОГГИНГ: Если коды всё ещё потеряны, просто фиксируем это.
            foreach (var kvp in missingMarkingsQueues)
            {
                int code = kvp.Key;
                Queue<string> marks = kvp.Value;
                if (marks.Count == 0) continue;

                string lostMarks = string.Join(", ", marks);
                MainStaticClass.WriteRecordErrorLog(
                    $"Не удалось восстановить коды для товара {code}. В таблице нет подходящих строк для их прикрепления.",
                    "RestoreMarkingsAfterActions",
                    this.numdoc,
                    MainStaticClass.CashDeskNumber,
                    $"Потерянные коды: {lostMarks}");
            }

            // 6. Очистка нулевых строк
            for (int i = dtFixed.Rows.Count - 1; i >= 0; i--)
            {
                if (Convert.ToDecimal(dtFixed.Rows[i]["quantity"]) == 0)
                {
                    MainStaticClass.WriteRecordErrorLog(
                        "Удаление строки с нулевым количеством при восстановлении маркировок",
                        "RestoreMarkingsAfterActions",
                        this.numdoc,
                        MainStaticClass.CashDeskNumber,
                        $"Код товара: {dtFixed.Rows[i]["tovar_code"]}");

                    dtFixed.Rows.RemoveAt(i);
                }
            }

            return dtFixed;
        }

        /// <summary>
        /// Сохраняет содержимое чека из бэкапа в текстовый файл для разбора инцидентов.
        /// Сохраняет оригинальный порядок сканирования.
        /// </summary>
        private void SaveBackupToFile(List<ProductItem> backup, long docNum, short cashDesk)
        {
            try
            {
                string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs_MarkingBackup");
                if (!Directory.Exists(logDir))
                    Directory.CreateDirectory(logDir);

                string fileName =
                    Path.Combine(logDir, $"Backup_{docNum}_{cashDesk}_{DateTime.Now:yyyyMMdd_HHmmss}.txt");

                using (StreamWriter sw = new StreamWriter(fileName, false, Encoding.UTF8))
                {
                    sw.WriteLine($"Бэкап чека № {docNum} | К: {cashDesk} | Время: {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
                    sw.WriteLine(new string('-', 120));
                    sw.WriteLine($"{"Код",-10} | {"Кол-во",-7} | {"Цена",-10} | {"Маркировка",-35} | {"Товар"}");
                    sw.WriteLine(new string('-', 120));

                    foreach (var item in backup)
                    {
                        string markDisplay =
                            string.IsNullOrEmpty(item.Mark) || item.Mark.Trim() == "0" ? "" : item.Mark;
                        sw.WriteLine(
                            $"{item.Code,-10} | {item.Quantity,-7} | {item.Price,-10} | {markDisplay,-35} | {item.Tovar}");
                    }

                    sw.WriteLine(new string('-', 120));
                    sw.WriteLine($"Итого строк в бэкапе: {backup.Count}");
                }
            }
            catch (Exception ex)
            {
                // Если не удалось сохранить файл, просто пишем в основной лог, чтобы не уронить кассу
                MainStaticClass.WriteRecordErrorLog(
                    "Ошибка сохранения бэкапа чека в файл",
                    "SaveBackupToFile",
                    docNum,
                    cashDesk,
                    ex.Message);
            }
        }

        //private async void show_pay_form()
        //{
        //    // ═══════════════════════════════════════════════
        //    //  ГВАРД: Защита от двойного клика / повторного вызова
        //    // ═══════════════════════════════════════════════
        //    if (_isPayFormOpening)
        //    {
        //        Console.WriteLine("⚠ show_pay_form уже выполняется, пропуск повторного вызова");
        //        return;
        //    }

        //    _isPayFormOpening = true; // Закрываем замок

        //    // ==========================================
        //    // ВАЖНО: Отключаем таймер перед открытием модального окна
        //    // ==========================================
        //    StopFocusKeeper();

        //    if ((CheckType.SelectedIndex == 0) && (IsNewCheck))
        //    {
        //        InputSearchProduct.Focus();
        //    }

        //    MainStaticClass.write_event_in_log("Попытка перейти в окно оплаты", "Документ чек", numdoc.ToString());
        //    //pay_form.InitializeComponent();
        //    pay_form.pay_bonus.Text = "0";
        //    pay_form.pay_bonus.IsVisible = false;
        //    pay_form.pay_bonus_many.Text = "0";
        //    pay_form.pay_bonus.IsEnabled = false;

        //    pay_form.cc = this;

        //    if (this.check_type.SelectedIndex == 0)
        //    {

        //        /*Копируем табличную часть один ListView в другой
        //         *  чтобы если оплата отменится и с чеком будут дальше работать
        //         *  отменить все рассчитанные акции одним махом
        //         */
        //        MainStaticClass.write_event_in_log(" Копируем табличную часть один ListView в другой ", "Документ чек", numdoc.ToString());
        //        BackupProductsData();

        //        MainStaticClass.write_event_in_log(" Попытка обработать акции по штрихкодам ", "Документ чек", numdoc.ToString());
        //        //Console.WriteLine($"✓ Попытка обработать акции: {_productsDataBackup.Count} записей");
        //        DataTable dataTable = await to_define_the_action_dt(true);//Обработка на дисконтные акции с использованием datatable 
        //        //Console.WriteLine($"✓ После обработки акция: {_productsDataBackup.Count} записей");
        //        _productsData = CreateProductsFromDataTable(dataTable);
        //        //Console.WriteLine($"✓ Загрузка данных в коллекцию из обработки акций: {_productsDataBackup.Count} записей");
        //        await RecalculateAllProducts(true);
        //        //Console.WriteLine($"✓ Пересчет в чеке : {_productsDataBackup.Count} записей");
        //        selection_goods = false;

        //        MainStaticClass.write_event_in_log(" Попытка пересчитать чек ", "Документ чек", numdoc.ToString());
        //        //recalculate_all();
        //        // КОНЕЦ ПРОВЕРОЧНЫЙ ПЕРЕСЧЕТ ПО АКЦИЯМ               

        //        //MessageBoxHelper.Show(calculation_of_the_sum_of_the_document().ToString());
        //        //MessageBoxHelper.Show(calculation_of_the_sum_of_the_document().ToString("F", System.Globalization.CultureInfo.CurrentCulture));

        //        pay_form.pay_sum.Text = calculation_of_the_sum_of_the_document().ToString("F2", System.Globalization.CultureInfo.CurrentCulture);
        //        //Console.WriteLine($"✓ Перед записью документа: {_productsDataBackup.Count} записей");
        //        write_new_document("0", calculation_of_the_sum_of_the_document().ToString(), "0", "0", false, "0", "0", "0", "0", false);//нужно для того чтобы в окне оплаты взять сумму из БД
        //        //Console.WriteLine($"✓ После записи документа: {_productsDataBackup.Count} записей");
        //    }
        //    else//Это возврат
        //    {
        //        pay_form.pay_sum.Text = calculation_of_the_sum_of_the_document().ToString("F2", System.Globalization.CultureInfo.CurrentCulture);
        //    }

        //    //pay_form.txtB_cash_sum.Focus();

        //    Console.WriteLine($"✓ Перед передачей на 2 экран : {_productsDataBackup.Count} записей");
        //    //При переходе в окно оплаты цены должны быть отрисованы
        //    SendDataToCustomerScreen(1, 1, 1);
        //    Console.WriteLine($"✓ После передачи на 2 экран : {_productsDataBackup.Count} записей");

        //    // Создаем окно оплаты
        //    //var payWindow = new Pay();
        //    //payWindow.InitializeComponent();

        //    // Настраиваем данные в окне
        //    pay_form.Title = "Оплата";
        //    pay_form.Width = 800;  // Размеры как в XAML
        //    pay_form.Height = 600;
        //    pay_form.CanResize = false;  // Скорее всего это уже в XAML

        //    // Получаем размеры главного окна
        //    double mainWidth = this.Bounds.Width;
        //    double mainHeight = this.Bounds.Height;

        //    // Проверяем, есть ли у родительского окна системные декорации
        //    bool parentHasDecorations = this.SystemDecorations != SystemDecorations.None;
        //    bool payFormHasDecorations = pay_form.SystemDecorations != SystemDecorations.None;

        //    // Примерная высота заголовка Windows
        //    const double titleBarHeight = 35; // Среднее значение 30-40px

        //    if (parentHasDecorations && !payFormHasDecorations)
        //    {
        //        // Главное окно имеет системный заголовок, форма оплаты - нет
        //        // Форма оплаты будет ниже на высоту заголовка, поэтому нужно компенсировать
        //        pay_form.Width = mainWidth;
        //        pay_form.Height = mainHeight + titleBarHeight;

        //        Console.WriteLine($"Компенсируем разницу в высоте: +{titleBarHeight}px");
        //        Console.WriteLine($"Размеры: главное окно={mainHeight}px, форма оплаты={pay_form.Height}px");
        //    }
        //    else
        //    {
        //        // Окна имеют одинаковый тип декораций
        //        pay_form.Width = mainWidth;
        //        pay_form.Height = mainHeight;
        //    }

        //    // Позиционируем по центру главного окна
        //    pay_form.WindowStartupLocation = WindowStartupLocation.CenterOwner;                        
        //    await ModalWindowHelper.ShowModalWindow(this, pay_form, InputSearchProduct);          



        //    if (Convert.ToBoolean(pay_form.Tag) == true)
        //    {
        //        //await Task.Delay(500);
        //        this.Close();
        //    }
        //    else
        //    {
        //        //this.Focus();
        //        //if ((CheckType.SelectedIndex == 0) && (IsNewCheck))
        //        //{
        //        //    InputSearchProduct.Focus();
        //        //}\
        //        // Даем небольшую паузу, чтобы WM успел вернуть управление окну
        //        await Task.Delay(100);
        //        StartFocusKeeper();
        //        pay_form = new Pay();
        //        //await ActivateWindow(this);
        //    }
        //}

        /// <summary>
        /// Проверяет наличие товаров с нулевым/отрицательным количеством.
        /// Подсвечивает ошибки красным, показывает предупреждение и блокирует действие.
        /// Возвращает true, если проверка пройдена, false - если найдены ошибки.
        /// </summary>
        private async Task<bool> ValidateZeroQuantitiesAsync()
        {
            bool hasZeroQuantity = false;
            var zeroQuantityMessages = new StringBuilder();

            for (int i = 0; i < _productsData.Count; i++)
            {
                var product = _productsData[i];

                if (product.Quantity <= 0)
                {
                    hasZeroQuantity = true;

                    // Логируем инцидент
                    MainStaticClass.WriteRecordErrorLog(
                        $"Обнаружен товар с нулевым/отрицательным количеством",
                        "ValidateZeroQuantities",
                        numdoc,
                        MainStaticClass.CashDeskNumber,
                        $"Строка: {i + 1}, Код: {product.Code}, Товар: {product.Tovar}, Кол-во: {product.Quantity}");

                    // Формируем сообщение
                    zeroQuantityMessages.AppendLine($"• Строка {i + 1}: {product.Tovar} (кол-во: {product.Quantity})");

                    // Подсвечиваем строку красным (метод из предыдущего ответа)
                    HighlightRowAsError(i);
                }
            }

            // Если были найдены нули
            if (hasZeroQuantity)
            {
                // Показываем предупреждение кассиру
                await MessageBoxHelper.Show(
                    $"ВНИМАНИЕ! В чеке есть товары с нулевым/отрицательным количеством:\n\n" +
                    $"{zeroQuantityMessages.ToString()}\n" +
                    $"ДЕЙСТВИЕ ЗАБЛОКИРОВАНО!\n\n" +
                    $"ОБЯЗАТЕЛЬНО исправьте количество (нажмите Enter на строке) " +
                    $"или удалите эти товары (клавиша Delete).",
                    "Ошибка: нулевое количество!",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);

                // Выделяем первую проблемную строку
                var firstError = _productsData.FirstOrDefault(p => p.Quantity <= 0);
                if (firstError != null)
                {
                    int errorIndex = _productsData.IndexOf(firstError);
                    SelectProductRow(errorIndex);
                    _productsScrollViewer?.Focus();
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// Подсвечивает строку товара красным цветом как ошибочную
        /// </summary>
        private void HighlightRowAsError(int dataIndex)
        {
            try
            {
                int gridRowIndex = dataIndex;

                // Ищем Border строки и красим его в красный
                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is Border border && Grid.GetRow(border) == gridRowIndex &&
                        Grid.GetColumnSpan(border) == 11)
                    {
                        border.Background =
                            new SolidColorBrush(Color.FromArgb(80, 255, 0, 0)); // Полупрозрачный красный
                        border.BorderBrush = Brushes.Red;
                        border.BorderThickness = new Thickness(2);
                        break;
                    }
                }

                // Также можно мигнуть ячейкой количества для привлечения внимания
                FlashCellBorder(gridRowIndex, 2, Brushes.Red, 3);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка подсветки строки: {ex.Message}");
            }
        }


        /// <summary>
        /// Проверяет математику в строках и возвращает достоверную сумму документа.
        /// Логирует состояние при переходе в оплату.
        /// </summary>
        public decimal ValidateAndFixSumConsistency(string context)
        {
            bool anyLineFixed = false;

            try
            {
                // ═══════════════════════════════════════════
                // ШАГ 1: Проверяем математику КАЖДОЙ СТРОКИ
                // ═══════════════════════════════════════════
                for (int i = 0; i < _productsData.Count; i++)
                {
                    var product = _productsData[i];

                    decimal expectedSumAtDiscount = Math.Round(
                        product.Quantity * product.PriceAtDiscount,
                        2, MidpointRounding.AwayFromZero);

                    decimal expectedSum = Math.Round(
                        product.Quantity * product.Price,
                        2, MidpointRounding.AwayFromZero);

                    if (product.SumAtDiscount != expectedSumAtDiscount)
                    {
                        MainStaticClass.WriteRecordErrorLog(
                            $"Расхождение SumAtDiscount в строке #{i}",
                            "ValidateAndFixSumConsistency",
                            numdoc, MainStaticClass.CashDeskNumber,
                            $"Контекст: {context}\n" +
                            $"Код: {product.Code}, Товар: {product.Tovar}\n" +
                            $"Было: {product.SumAtDiscount}, Должно: {expectedSumAtDiscount}");

                        product.SumAtDiscount = expectedSumAtDiscount;
                        anyLineFixed = true;
                    }

                    if (product.Sum != expectedSum)
                    {
                        product.Sum = expectedSum;
                        anyLineFixed = true;
                    }
                }

                // ═══════════════════════════════════════════
                // ШАГ 2: Считаем ИТОГОВУЮ СУММУ один раз
                // ═══════════════════════════════════════════
                decimal actualTotal = _productsData.Sum(p => p.SumAtDiscount);

                if (anyLineFixed)
                {
                    RefreshProductsGrid();
                    UpdateTotalSum();
                    MainStaticClass.write_event_in_log(
                        $"Исправлена математика в строках. Новая сумма: {actualTotal}. Контекст: {context}",
                        "ValidateAndFixSumConsistency", numdoc.ToString());
                }
                else
                {
                    // ✅ ТОТ САМЫЙ ЛОГ: "При переходе в окно оплаты всё было гуд"
                    MainStaticClass.write_event_in_log(
                        $"✓ Проверка сумм пройдена. Сумма строк = {actualTotal}. Контекст: {context}",
                        "ValidateAndFixSumConsistency", numdoc.ToString());
                }

                return actualTotal;
            }
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, numdoc, MainStaticClass.CashDeskNumber,
                    $"ValidateAndFixSumConsistency FAILED. Context: {context}");
                // В случае ошибки возвращаем то, что есть
                return calculation_of_the_sum_of_the_document();
            }
        }

        /// <summary>
        /// ГЛОБАЛЬНАЯ ПРОВЕРКА: Сравнивает общее количество товаров до и после акций.
        /// </summary>
        private async Task<bool> ValidateGlobalIntegrityAsync()
        {
            decimal backupTotalQty = _productsDataBackup.Sum(p => p.Quantity);
            decimal currentTotalQty = _productsData.Sum(p => p.Quantity);

            if (backupTotalQty != currentTotalQty)
            {
                string errorMsg = $"КРИТИЧЕСКАЯ ОШИБКА ЦЕЛОСТНОСТИ ЧЕКА!\n\n" +
                                  $"Количество товара ДО акций: {backupTotalQty}\n" +
                                  $"Количество товара ПОСЛЕ акций: {currentTotalQty}\n\n" +
                                  $"Оплата ЗАБЛОКИРОВАНА. Товары были потеряны при расчете акций. " +
                                  $"Отмените оплату и вызовите системного администратора.";

                MainStaticClass.WriteRecordErrorLog(errorMsg, "ValidateGlobalIntegrityAsync", numdoc,
                    MainStaticClass.CashDeskNumber, "Потеря строк");

                await MessageBoxHelper.Show(errorMsg, "СБОЙ ОБРАБОТКИ АКЦИЙ", MessageBoxButton.OK, MessageBoxType.Error,
                    this);
                return false;
            }

            return true;
        }

        private async void openDrawer()
        {
            if (await MainStaticClass.PrintingUsingLibraries() == 1)
            {
                try
                {
                    IFptr fptr = MainStaticClass.FPTR;
                    if (!fptr.isOpened())
                    {
                        fptr.open();
                    }

                    fptr.openDrawer();
                }
                catch (Exception ex)
                {
                    await MessageBox.Show("Ошибки при попытке открыть денежный ящик: " + ex.Message);
                }
            }
        }


        private async void show_pay_form()
        {
            // ═══════════════════════════════════════════════
            //  ГВАРД: Защита от двойного клика / повторного вызова
            // ═══════════════════════════════════════════════
            if (_isPayFormOpening)
            {
                Console.WriteLine("⚠ show_pay_form уже выполняется, пропуск повторного вызова");
                return;
            }

            _isPayFormOpening = true; // Закрываем замок

            StopFocusKeeper();

            try
            {
                // ★★★ ЗАЩИТА: Не пускаем в оплату с нулевым количеством ★★★
                if (!await ValidateZeroQuantitiesAsync())
                {
                    return;
                }

                // ★★★ НОВАЯ ЗАЩИТА: Не пускаем в оплату с битым сертификатом ★★★
                if (!await ValidateCertificatesAsync())
                {
                    return;
                }

                if ((CheckType.SelectedIndex == 0) && (IsNewCheck))
                {
                    InputSearchProduct.Focus();
                }

                MainStaticClass.write_event_in_log("Попытка перейти в окно оплаты", "Документ чек", numdoc.ToString());

                pay_form = new Pay();

                pay_form.SetBonusControlsState(isVisible: false, isEnabled: false);
                pay_form.BonusSum = "0";
                pay_form.BonusMany = "0";
                pay_form.cc = this;

                if (this.CheckType.SelectedIndex == 0)
                {
                    // ═══════════════════════════════════════════════════════════
                    // РАЗДЕЛЕНИЕ ЛОГИКИ: Первичный вход vs Повторный вход (F8)
                    // ═══════════════════════════════════════════════════════════
                    if (PaymentAttempted)
                    {
                        // --- ПОВТОРНАЯ ПОПЫТКА ОПЛАТЫ ---
                        // НЕ трогаем акции, НЕ пересчитываем товары, НЕ создаём бэкап!
                        // Сумма берётся как есть из текущего состояния чека.
                        Console.WriteLine(
                            "⚠ Повторный вход в оплату (PaymentAttempted=true). Акции НЕ пересчитываются!");
                        MainStaticClass.write_event_in_log("Повторный вход в оплату. Акции НЕ пересчитываются",
                            "Документ чек", numdoc.ToString());
                    }
                    else
                    {
                        // --- ПЕРВИЧНАЯ ОПЛАТА ---
                        Console.WriteLine("✓ Первичный вход в оплату. Обработка акций и создание бэкапа");
                        MainStaticClass.write_event_in_log("Копируем табличную часть в резервную копию", "Документ чек",
                            numdoc.ToString());
                        BackupProductsData();

                        // ЛОГ 1: Состояние до расчета акций
                        LogProductsState("1. До расчета акций (Backup)");

                        MainStaticClass.write_event_in_log("Попытка обработать акции по штрихкодам", "Документ чек",
                            numdoc.ToString());
                        DataTable dataTable = await to_define_the_action_dt(true);
                        dataTable = RestoreMarkingsAfterActions(dataTable, _productsDataBackup);

                        // ЛОГ 3: Состояние после восстановления маркировок
                        LogProductsState("2. После RestoreMarkingsAfterActions");

                        _productsData = CreateProductsFromDataTable(dataTable);
                        await RecalculateAllProducts(true);
                        selection_goods = false;

                        if (!await ValidateGlobalIntegrityAsync())
                        {
                            StartFocusKeeper();
                            return;
                        }

                        //ValidateAndFixSumConsistency("show_pay_form (после обработки акций)");
                    }

                    //MainStaticClass.write_event_in_log("Попытка пересчитать чек", "Документ чек", numdoc.ToString());

                    //pay_form.PaySum = calculation_of_the_sum_of_the_document().ToString("F2", System.Globalization.CultureInfo.CurrentCulture);

                    //// ✅ Запись в БД происходит В ЛЮБОМ СЛУЧАЕ (и при первичной, и при повторной оплате)
                    //await write_new_document("0", calculation_of_the_sum_of_the_document().ToString(), "0", "0", false, "0", "0", "0", "0", false);
                    decimal verifiedSum = ValidateAndFixSumConsistency("show_pay_form (перед открытием оплаты)");
                    string sumForPayAndDb = verifiedSum.ToString("F2", System.Globalization.CultureInfo.CurrentCulture);

                    // Передаём зафиксированную сумму в форму оплаты
                    pay_form.PaySum = sumForPayAndDb;
                    if (await MainStaticClass.GetOffline2Async())
                    {
                        pay_form.Extra = true;
                    }
                    else
                    {
                        pay_form.Extra = false;
                    }

                    // Передаём зафиксированную сумму в БД (с await!)
                    await write_new_document(0, verifiedSum, "0", "0", false, "0", "0", "0", "0", false);
                }
                else
                {
                    pay_form.PaySum = calculation_of_the_sum_of_the_document()
                        .ToString("F2", System.Globalization.CultureInfo.CurrentCulture);
                }

                Console.WriteLine($"✓ Перед передачей на 2 экран : {_productsDataBackup.Count} записей");
                SendDataToCustomerScreen(1, 1, 1);
                Console.WriteLine($"✓ После передачи на 2 экран : {_productsDataBackup.Count} записей");

                pay_form.Title = "Оплата";
                pay_form.Width = 800;
                pay_form.Height = 600;
                pay_form.CanResize = false;

                double mainWidth = this.Bounds.Width;
                double mainHeight = this.Bounds.Height;
                bool parentHasDecorations = this.SystemDecorations != SystemDecorations.None;
                bool payFormHasDecorations = pay_form.SystemDecorations != SystemDecorations.None;
                const double titleBarHeight = 35;

                if (parentHasDecorations && !payFormHasDecorations)
                {
                    pay_form.Width = mainWidth;
                    pay_form.Height = mainHeight + titleBarHeight;
                    Console.WriteLine($"Компенсируем разницу в высоте: +{titleBarHeight}px");
                }
                else
                {
                    pay_form.Width = mainWidth;
                    pay_form.Height = mainHeight;
                }

                pay_form.WindowStartupLocation = WindowStartupLocation.CenterOwner;

                await ModalWindowHelper.ShowModalWindow(this, pay_form, InputSearchProduct);

                // ✅ ПРАВИЛЬНАЯ замена Task.Delay: 
                // Ждём, пока UI-поток ТОЧНО закроет и дорисует всё, что нужно. 
                // Это занимает ровно столько времени, сколько нужно (и на слабом, и на мощном ПК)
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

                // 🔥 ИСПРАВЛЕНО: Безопасная проверка Tag. Convert.ToBoolean может упасть, 
                // если Tag = null или строка. Конструкция "is true" работает железобетонно.
                if (pay_form.Tag is true)
                {
                    // Даем UI еще один цикл на подготовку к закрытию главного окна
                    await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                    this.Close();
                }
                else
                {
                    await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                    StartFocusKeeper();
                    // pay_form = new Pay(); - согласен, это здесь не нужно
                }
            }
            finally
            {
                _isPayFormOpening = false; // Открываем замок

                // Разрываем циклическую ссылку и очищаем
                if (pay_form != null)
                {
                    // ⚠️ Никаких Task.Delay здесь не нужно! 
                    // Присвоение ссылок = 0 тактов процессора
                    pay_form.cc = null;
                    pay_form = null;
                }
            }
        }

        /*Оплата отменена
         *загружаем старое состояние табличной части которое было до расчета акций
         *
         */
        public async void cancel_action()
        {
            this.Focus();

            // Перезапускаем таймер на всякий случай
            StartFocusKeeper();

            if (check_type.SelectedIndex != 0)
            {
                return;
            }

            selection_goods = true;

            //RestoreProductsData();
            // ═══════════════════════════════════════════════════════════
            // ВАЖНО: Если была попытка оплаты (PaymentAttempted),
            // мы НЕ ДОЛЖНЫ восстанавливать товары из бэкапа!
            // Иначе мы откатим чек в состояние ДО первой попытки,
            // потеряв связь с возможной транзакцией банковского терминала.
            // ═══════════════════════════════════════════════════════════
            if (PaymentAttempted)
            {
                Console.WriteLine("⚠ Отмена оплаты при заблокированном чеке: восстановление из бэкапа ПРОПУЩЕНО");
                MainStaticClass.write_event_in_log("Отмена оплаты при заблокированном чеке: восстановление ПРОПУЩЕНО",
                    "Документ чек", numdoc.ToString());
                // Товары остаются в текущем состоянии (с уже рассчитанными акциями)
            }
            else
            {
                // Стандартная логика: возвращаем чек к исходному состоянию до расчета акций
                RestoreProductsData();
            }


            await RecalculateAllProducts();
            if ((CheckType.SelectedIndex == 0) && (IsNewCheck))
            {

                // ✅ ИСПРАВЛЕНИЕ: Ставим задачу фокуса в очередь ПОСЛЕ отрисовки
                Dispatcher.UIThread.Post(() =>
                {
                    InputSearchProduct.Focus();

                    // Если это TextBox, полезно также установить каретку в конец или выделить текст
                    if (InputSearchProduct is TextBox textBox)
                    {
                        textBox.CaretIndex = textBox.Text?.Length ?? 0;
                        // textBox.SelectAll(); // Можно раскомментировать, если нужно выделять всё
                    }
                }, DispatcherPriority.ApplicationIdle); // Приоритет "когда приложение свободно"
            }
        }

        private void LogProductsState(string context)
        {
            try
            {
                // Сериализуем текущее состояние товаров в компактный JSON (одной строкой)
                string json = JsonConvert.SerializeObject(_productsData, Formatting.None);

                // Обрезаем, если лог не рассчитан на огромные тексты (оставляем 3900 символов)
                //if (json.Length > 3900)
                //    json = json.Substring(0, 3900) + "...";

                // Пишем в event_log
                MainStaticClass.write_event_in_log(
                    $"Снапшот ТЧ [{context}]: {json}",
                    "Состояние чека (JSON)",
                    numdoc.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка логирования состояния: {ex.Message}");
            }
        }

        public bool ValidateCheckSumAtDiscount()
        {
            bool result = true;
            foreach (var product in _productsData)
            {
                if (product.SumAtDiscount <= 0)
                {
                    result = false;
                    break;
                }
            }

            return result;
        }


        /// <summary>
        /// variant это форма оплаты
        /// 0 наличные        
        /// 1 карта
        /// 2 сертификат
        /// </summary>
        /// <param name="variant"></param>
        /// <returns></returns>
        public double[] get_summ1_systemtaxation3(int variant)
        {
            double[] result = new double[3];

            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query = "";
                if (variant == 0)
                {
                    query =
                        "SELECT SUM(cash_money - cash_money1),SUM(non_cash_money - non_cash_money1),SUM(sertificate_money - sertificate_money1) FROM checks_header WHERE document_number=" +
                        numdoc;
                }
                else
                {
                    query =
                        "SELECT cash_money1,non_cash_money1,sertificate_money1 FROM checks_header WHERE document_number=" +
                        numdoc.ToString();
                }

                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    result[0] = Convert.ToDouble(reader[0]);
                    result[1] = Convert.ToDouble(reader[1]);
                    result[2] = Convert.ToDouble(reader[2]);
                }

                reader.Close();
                command.Dispose();
            }
            catch (Exception ex)
            {
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show(ex.Message, "Чтение 2 суммы ",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                    conn.Dispose();
                }
            }

            return result;
        }


        /// <summary>
        /// печать возвратной накладной
        /// 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public async Task<bool> sale_cancellation_Click(string cash_money, string non_cash_money)
        {
            try
            {
                if (_productsData.Count == 0)
                {
                    await MessageBoxHelper.Show(" Нет строк ", " Проверки перед записью документа ", this);
                    return false;
                }

                if (MainStaticClass.Use_Fiscall_Print)
                {
                    // Теперь мы ждем результат от печати
                    return await fiscall_print_disburse(cash_money, non_cash_money);
                }

                return true; // Если фискальный принтер не используется, считаем успехом
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в sale_cancellation_Click: {ex.Message}");
                // Если нужно, здесь можно показать ошибку, но fiscall_print_disburse уже показывает
                return false;
            }
        }


        // private async Task<bool> fiscall_print_disburse(string cash_money, string non_cash_money)
        // {
        //     try
        //     {
        //         if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
        //         {
        //             decimal sum_pay = this.calculation_of_the_sum_of_the_document();
        //             if (IsNewCheck)
        //             {
        //                 if (!await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0", "0"))
        //                     return false; // Ошибка записи в БД
        //             }
        //
        //             PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
        //             bool result1 = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);
        //             if (!result1) return false; // Если первый чек не напечатался, второй не пытаемся
        //
        //             bool result2 = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
        //             if (!result2) return false;
        //
        //             this.Close(); // Закрываем ТОЛЬКО если всё прошло успешно
        //             return true;
        //         }
        //         else
        //         {
        //             decimal sum_pay = this.calculation_of_the_sum_of_the_document();
        //             if (IsNewCheck)
        //             {
        //                 if (!await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0", "0"))
        //                     return false;
        //             }
        //
        //             PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
        //             bool printResult = await printingUsingLibraries.print_sell_2_or_return_sell(this);
        //
        //             if (printResult)
        //             {
        //                 this.Close(); // Закрываем ТОЛЬКО если всё прошло успешно
        //             }
        //             return printResult;
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"✗ КРИТИЧЕСКАЯ ОШИБКА в fiscall_print_disburse: {ex.Message}");
        //
        //         if (!_isDisposed && this.IsVisible)
        //         {
        //             await Dispatcher.UIThread.InvokeAsync(async () =>
        //             {
        //                 await MessageBoxHelper.Show($"Ошибка при фискальной печати возврата:\n{ex.Message}", "Ошибка печати", MessageBoxButton.OK, MessageBoxType.Error, this);
        //             });
        //         }
        //
        //         // ВАЖНО: Мы НЕ вызываем this.Close() здесь! 
        //         // Если упала исключительная ошибка, окно чека должно остаться открытым.
        //         return false;
        //     }
        // }

        private async Task<bool> fiscall_print_disburse(string cash_money, string non_cash_money)
        {
            try
            {
                if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
                {
                    decimal sum_pay = this.calculation_of_the_sum_of_the_document();
                    if (IsNewCheck)
                    {
                        if (!await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0",
                                "0"))
                            return false; // Ошибка записи в БД
                    }

                    // ✅ ИСПРАВЛЕНИЕ: Если признак Extra включен — отменяем печать, открываем ящик и закрываем чек
                    if (this.Extra)
                    {
                        openDrawer();
                        this.Close();
                        return true;
                    }

                    PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                    bool result1 = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);
                    if (!result1) return false; // Если первый чек не напечатался, второй не пытаемся

                    bool result2 = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                    if (!result2) return false;

                    this.Close(); // Закрываем ТОЛЬКО если всё прошло успешно
                    return true;
                }
                else
                {
                    decimal sum_pay = this.calculation_of_the_sum_of_the_document();
                    if (IsNewCheck)
                    {
                        if (!await write_new_document(sum_pay, sum_pay, "0", "0", true, cash_money, non_cash_money, "0",
                                "0"))
                            return false;
                    }

                    // ✅ ИСПРАВЛЕНИЕ: Если признак Extra включен — отменяем печать, открываем ящик и закрываем чек
                    if (this.Extra)
                    {
                        openDrawer();
                        this.Close();
                        return true;
                    }

                    PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                    bool printResult = await printingUsingLibraries.print_sell_2_or_return_sell(this);

                    if (printResult)
                    {
                        this.Close(); // Закрываем ТОЛЬКО если всё прошло успешно
                    }

                    return printResult;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ КРИТИЧЕСКАЯ ОШИБКА в fiscall_print_disburse: {ex.Message}");

                if (!_isDisposed && this.IsVisible)
                {
                    await Dispatcher.UIThread.InvokeAsync(async () =>
                    {
                        await MessageBoxHelper.Show($"Ошибка при фискальной печати возврата:\n{ex.Message}",
                            "Ошибка печати", MessageBoxButton.OK, MessageBoxType.Error, this);
                    });
                }

                return false;
            }
        }

        // public async Task<bool> it_is_paid(decimal pay, decimal sum_doc, string remainder, string pay_bonus_many, bool last_rewrite, string cash_money, string non_cash_money, string sertificate_money)
        // {
        //     bool result = true;
        //
        //     // ИЗМЕНЕНИЕ ЗДЕСЬ: добавляем || last_rewrite
        //     //Это необходимо если при печати закончилась бумага и затем из окна оплаты происходит повторные попытки печати
        //     //и получалось что когда чек уже не новый из окна оплаты предварительная запись шла ,
        //     //а здесь уже нет и чек оставался во втором статусе, а это не правильно  
        //     if (IsNewCheck || last_rewrite)//По идее это будет актуально для сбера, но потом уберу.            
        //     {
        //         MainStaticClass.write_event_in_log(" Финальная запись документа ", "Документ чек", numdoc.ToString());
        //         result = await write_new_document(pay, sum_doc, remainder, pay_bonus_many, last_rewrite, cash_money, non_cash_money, sertificate_money, "0");
        //     }
        //
        //     if (!this.Extra)
        //     {
        //         if (result)
        //         {
        //             if (MainStaticClass.Use_Fiscall_Print)
        //             {
        //                 MainStaticClass.write_event_in_log("Попытка распечатать чек ", "Документ чек", numdoc.ToString());
        //                 result = await fiscall_print_pay();
        //             }
        //         }
        //     }
        //     else
        //     {
        //         openDrawer();
        //     }
        //
        //     return result;
        // }

        public async Task<bool> it_is_paid(decimal pay, decimal sum_doc, string remainder, string pay_bonus_many,
            bool last_rewrite, string cash_money, string non_cash_money, string sertificate_money)
        {
            // 🛡️ УРОВЕНЬ 2: Блокировка на уровне бизнес-логики (Защита от Зомби-задач)
            if (_isPaidFinalized)
            {
                MainStaticClass.write_event_in_log(
                    "⛔ КРИТИЧЕСКАЯ БЛОКИРОВКА: Повторный вызов it_is_paid (Зомби-задача)! Печать и запись прерваны.",
                    "PaymentGuard", numdoc.ToString());

                // ★ БЕЗОПАСНЫЙ ВЫЗОВ ДЛЯ КАССИРА/ИТ ★
                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    // 🔥 ЗАЩИТА: Если окно чека уже закрыто первым потоком, не пытаемся показать MessageBox
                    if (_isDisposed || !this.IsVisible)
                    {
                        MainStaticClass.write_event_in_log("Окно чека уже закрыто, MessageBox пропущен.",
                            "PaymentGuard", numdoc.ToString());
                        return;
                    }

                    // Используем MessageBox.Show напрямую (так как MessageBoxHelper устарел)
                    await MessageBox.Show(
                        "⚠ ВНИМАНИЕ!\n\nСистема заблокировала попытку ПОВТОРНОЙ печати чека.\nОплата уже была успешно проведена и фискализирована ранее.\n\nЕсли первый чек не вышел (зажевало бумагу и т.д.), нажмите кнопку «Печать» или перепроведите чек.\n\nОбязательно сообщите в ИТ-отдел номер чека: " +
                        numdoc,
                        "Защита от дубликата",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning,
                        this
                    );
                });

                return true;
            }

            bool result = true;

            if (IsNewCheck || last_rewrite)
            {
                MainStaticClass.write_event_in_log(" Финальная запись документа ", "Документ чек", numdoc.ToString());
                result = await write_new_document(pay, sum_doc, remainder, pay_bonus_many, last_rewrite, cash_money,
                    non_cash_money, sertificate_money, "0");
            }

            if (!this.Extra)
            {
                if (result)
                {
                    if (MainStaticClass.Use_Fiscall_Print)
                    {
                        MainStaticClass.write_event_in_log("Попытка распечатать чек ", "Документ чек",
                            numdoc.ToString());
                        result = await fiscall_print_pay();
                    }
                }
            }
            else
            {
                openDrawer();
            }

            // 🔒 Устанавливаем флаг только если финализация прошла успешно
            if (result)
            {
                _isPaidFinalized = true;
            }

            return result;
        }

        public decimal calculation_of_the_sum_of_the_document()
        {
            // В вашем коде есть вызовы этого метода, например:
            // pay_form.pay_sum.Text = calculation_of_the_sum_of_the_document().ToString("F", System.Globalization.CultureInfo.CurrentCulture);

            decimal total = 0;
            foreach (var product in _productsData)
            {
                total += product.SumAtDiscount;
            }

            return total;
        }

        /// <summary>
        /// Получение сумм по типам оплаты для 3 типа налогообложения
        /// расчет сумм идет перед записью и храниться в базе 
        /// возвращаются суммы по формам оплаты только для 2 чека
        /// </summary>
        private async Task<double[]> get_cash_on_type_payment_3_new(double sum_cash, double sum_non_cashe,
            double sum_sertificate)
        {
            double[] result = new double[3];
            result[0] = sum_cash;
            result[1] = sum_non_cashe;
            result[2] = sum_sertificate;

            double[] result_variant_1 = new double[3];
            result_variant_1[0] = sum_cash;
            result_variant_1[1] = sum_non_cashe;
            result_variant_1[2] = sum_sertificate;

            try
            {
                // Часть 1: Товары без маркировки (длина маркировки < 14 символов)
                double sum_print = 0;

                // Заменяем: foreach (ListViewItem lvi in listView1.Items)
                // На: foreach (var product in _productsData)
                foreach (var product in _productsData)
                {
                    // lvi.SubItems[14].Text = продукт.Mark (колонка 14 = маркировка)
                    // lvi.SubItems[7].Text = продукт.Sum (колонка 7 = сумма)
                    if (product.Mark?.Trim().Length < 14)
                    {
                        sum_print += (double)product.SumAtDiscount;
                    }
                }
// #if DEBUG
//                 if (System.Diagnostics.Debugger.IsAttached)
//                 {
//                     System.Diagnostics.Debugger.Break();
//                 }
// #endif


                if (result[0] > 0)
                {
                    if (result[0] >= sum_print)
                    {
                        result[0] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                        result[1] = 0;
                        result[2] = 0;
                    }

                    if (result[0] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[0], 2, MidpointRounding.AwayFromZero);
                    }
                }

                if (result[1] > 0)
                {
                    if (result[1] >= sum_print)
                    {
                        result[1] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                        result[2] = 0;
                    }

                    if (result[1] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[1], 2, MidpointRounding.AwayFromZero);
                    }
                }

                if (result[2] > 0)
                {
                    if (result[2] >= sum_print)
                    {
                        result[2] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                    }

                    if (result[2] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[2], 2, MidpointRounding.AwayFromZero);
                    }
                }

                result_variant_1[0] = Math.Round(result_variant_1[0] - result[0], 2, MidpointRounding.AwayFromZero);
                result_variant_1[1] = Math.Round(result_variant_1[1] - result[1], 2, MidpointRounding.AwayFromZero);
                result_variant_1[2] = Math.Round(result_variant_1[2] - result[2], 2, MidpointRounding.AwayFromZero);

                result[0] = result_variant_1[0];
                result[1] = result_variant_1[1];
                result[2] = result_variant_1[2];

                // Часть 2: Товары с маркировкой (длина маркировки > 13 символов)
                sum_print = 0;

                // Вторая итерация по товарам с маркировкой
                foreach (var product in _productsData)
                {
                    // Проверка длины маркировки (> 13 символов)
                    if (!string.IsNullOrEmpty(product.Mark) && product.Mark.Trim().Length > 14)
                    {
                        sum_print += (double)product.SumAtDiscount;
                    }
                }

                if (result[0] > 0)
                {
                    if (result[0] >= sum_print)
                    {
                        result[0] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                        result[1] = 0;
                        result[2] = 0;
                    }

                    if (result[0] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[0], 2, MidpointRounding.AwayFromZero);
                    }
                }

                if (result[1] > 0)
                {
                    if (result[1] >= sum_print)
                    {
                        result[1] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                        result[2] = 0;
                    }

                    if (result[1] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[1], 2, MidpointRounding.AwayFromZero);
                    }
                }

                if (result[2] > 0)
                {
                    if (result[2] >= sum_print)
                    {
                        result[2] = sum_print;
                        sum_print = 0; // Вся сумма распределена
                    }

                    if (result[2] < sum_print)
                    {
                        sum_print = Math.Round(sum_print - result[2], 2, MidpointRounding.AwayFromZero);
                    }
                }
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Произошли ошибки при получении сумм по типам оплаты: " + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);
            }

            return result;
        }

        public decimal calculation_of_the_discount_of_the_document()
        {
            // Этот метод, вероятно, рассчитывает общую сумму скидки
            decimal totalDiscount = 0;
            foreach (var product in _productsData)
            {
                decimal itemDiscount = (product.Sum - product.SumAtDiscount);
                totalDiscount += itemDiscount;
            }

            return totalDiscount;
        }


        /// <summary>
        /// Проверяет, что все сертификаты в чеке имеют корректный штрихкод.
        /// Если сертификат добавлен без штрихкода (Mark="0" или пусто), блокирует запись в БД.
        /// </summary>
        private async Task<bool> ValidateCertificatesAsync()
        {
            foreach (var product in _productsData)
            {
                if (product.IsSertificate)
                {
                    if (string.IsNullOrWhiteSpace(product.Mark) || product.Mark.Trim() == "0")
                    {
                        // Логируем критическую ошибку для ИТ-отдела
                        MainStaticClass.WriteRecordErrorLog(
                            "Попытка записи сертификата без штрихкода (Mark='0')",
                            "ValidateCertificatesAsync",
                            numdoc,
                            MainStaticClass.CashDeskNumber,
                            $"Код товара: {product.Code}, Наименование: {product.Tovar}");

                        // Показываем ошибку кассиру
                        await MessageBoxHelper.Show(
                            "⚠ ОШИБКА ПРИ ДОБАВЛЕНИИ СЕРТИФИКАТА!\n\n" +
                            $"Сертификат '{product.Tovar}' был добавлен в чек без штрихкода.\n" +
                            "СОХРАНЕНИЕ ЧЕКА НЕВОЗМОЖНО!\n\n" +
                            "ОБРАТИТЕСЬ В ИТ ОТДЕЛ.\n" +
                            "Для продолжения работы удалите этот сертификат из чека (выделите строку и нажмите клавишу Delete).",
                            "Критическая ошибка",
                            MessageBoxButton.OK,
                            MessageBoxType.Error,
                            this);

                        // Подсвечиваем проблемную строку красным (если метод есть) или просто выделяем её
                        int errorIndex = _productsData.IndexOf(product);
                        if (errorIndex >= 0)
                        {
                            HighlightRowAsError(errorIndex); // Ваш метод подсветки ошибок
                            SelectProductRow(errorIndex);
                            _productsScrollViewer?.Focus();
                        }

                        return false; // Блокируем запись
                    }
                }
            }

            return true; // Всё в порядке, можно записывать
        }


        /// <summary>
        /// процедура для записи обычного документа
        /// </summary>
        public async Task<bool> write_new_document(decimal pay, decimal sum_doc, string remainder,
            string pay_bonus_many,
            bool last_rewrite, string cash_money, string non_cash_money,
            string sertificate_money, string its_deleted, bool sendToScreen = true)
        {

            //ValidateAndFixSumConsistency("write_new_document (перед записью в БД)");            
            //sum_doc = calculation_of_the_sum_of_the_document().ToString();

            if (sum_doc == 0)
            {
                sum_doc = calculation_of_the_sum_of_the_document();
            }

            bonuses_it_is_written_off = Convert.ToDecimal(pay_bonus_many);
            bool result = false;

            // Проверяем общее количество строк (товары + сертификаты)
            if (_productsData.Count == 0 && _certificatesData.Count == 0)
            {
                return result;
            }

            // ★★★ ЗАЩИТА: Проверка на нулевое количество перед записью в БД ★★★
            if (!await ValidateZeroQuantitiesAsync())
            {
                return result; // Прерываем запись документа, если есть нули
            }

            // ★★★ НОВАЯ ЗАЩИТА: Проверка сертификатов на наличие штрихкода ★★★
            if (!await ValidateCertificatesAsync())
            {
                return result; // Прерываем запись документа, если сертификат поврежден
            }

            // ==== Интернет-заказ ====
            // Записи ожидающего заказа до оплаты не существует: правки живут в памяти окна,
            // в БД заказ остаётся в том виде, как загружен с ЦС.
            bool isOrderBeingPaid = OrderState == OrderState.Waiting && last_rewrite;

            if (OrderState == OrderState.Waiting && !last_rewrite)
            {
                return result; // страховка: никаких промежуточных записей заказа
            }

            double[] sum1 = new double[3];
            sum1[0] = 0;
            sum1[1] = 0;
            sum1[2] = 0;

            if ((MainStaticClass.SystemTaxation == 3) || (MainStaticClass.SystemTaxation == 5))
            {
                if (last_rewrite)
                {
                    sum1 = await get_cash_on_type_payment_3_new(
                        Convert.ToDouble(cash_money.Replace(".", ",")),
                        Convert.ToDouble(non_cash_money.Replace(".", ",")),
                        Convert.ToDouble(sertificate_money.Replace(".", ",")));
                    //if (OrderId != 0)
                    //{
                    //    this.OrderState = OrderState.Done;
                    //}
                }
            }

            NpgsqlConnection conn = null;
            NpgsqlTransaction tran = null;

            try
            {

                //decimal nonCash = Convert.ToDecimal(non_cash_money.Replace(".", ","));
                //if (nonCash > 0)
                //{
                //    this.Extra = false;
                //}

                decimal nonCash = Convert.ToDecimal(non_cash_money.Replace(".", ","));
                // Точечная корректировка: сбрасываем Extra только для продажи. 
                // Для возврата Extra не должен меняться никак!
                // Ибо он разово заполняется из продажи.
                if (nonCash > 0 && this.CheckType.SelectedIndex == 0)
                {
                    this.Extra = false;
                }

                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                tran = conn.BeginTransaction();
                NpgsqlCommand command = new NpgsqlCommand(
                    "DELETE FROM checks_table WHERE document_number=@num_doc;" +
                    "DELETE FROM checks_header WHERE document_number=@num_doc;",
                    conn);

                command.Parameters.AddWithValue("num_doc", numdoc);
                command.Transaction = tran;
                command.ExecuteNonQuery();

                date_time_write = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

                command = new NpgsqlCommand("INSERT INTO checks_header(" +
                                            "document_number," +
                                            "date_time_start," +
                                            "client," +
                                            "cash_desk_number," +
                                            "comment," +
                                            "cash," +
                                            "remainder," +
                                            "date_time_write," +
                                            "discount," +
                                            "autor," +
                                            "its_deleted," +
                                            "action_num_doc," +
                                            "check_type," +
                                            "have_action," +
                                            "bonuses_it_is_written_off," +
                                            "is_sent," +
                                            "cash_money," +
                                            "non_cash_money," +
                                            "sertificate_money," +
                                            "id_transaction," +
                                            //"bonus_is_on," +
                                            "its_print," +
                                            "id_transaction_sale," +
                                            "clientInfo_vatin," +
                                            "clientInfo_name," +
                                            "id_sale," +
                                            "sent_to_processing_center," +
                                            "requisite," +
                                            "bonuses_it_is_counted," +
                                            //"viza_d,"+
                                            "id_transaction_terminal," +
                                            "system_taxation," +
                                            "code_authorization_terminal," +
                                            "cash_money1," +
                                            "non_cash_money1," +
                                            "sertificate_money1," +
                                            "guid," +
                                            //"guid1," +
                                            "payment_by_sbp," +
                                            "Extra," +
                                            "order_state," +           
                                            "order_id) VALUES(" +                                                  
                                            "@document_number," +
                                            "@date_time_start," +
                                            "@client," +
                                            "@cash_desk_number," +
                                            "@comment," +
                                            "@cash," +
                                            "@remainder," +
                                            "@date_time_write," +
                                            "@discount," +
                                            "@autor," +
                                            "@its_deleted," +
                                            "@action_num_doc," +
                                            "@check_type," +
                                            "@have_action," +
                                            "@bonuses_it_is_written_off," +
                                            "@is_sent," +
                                            "@cash_money," +
                                            "@non_cash_money," +
                                            "@sertificate_money," +
                                            "@id_transaction," +
                                            //"@bonus_is_on," +
                                            "@its_print," +
                                            "@id_transaction_sale," +
                                            "@clientInfo_vatin," +
                                            "@clientInfo_name," +
                                            "@id_sale," +
                                            "@sent_to_processing_center," +
                                            "@requisite," +
                                            "@bonuses_it_is_counted," +
                                            //"@checkBox_viza_d,"+
                                            "@id_transaction_terminal," +
                                            "@system_taxation," +
                                            "@code_authorization_terminal," +
                                            "@cash_money1," +
                                            "@non_cash_money1," +
                                            "@sertificate_money1," +
                                            "@guid," +
                                            //"@guid1," +
                                            "@payment_by_sbp," +
                                            "@extra," +
                                            "@order_state," +          // ←
                                            "@order_id)", conn);

                // Заполнение параметров заголовка (оставить как было)
                command.Parameters.AddWithValue("document_number", numdoc);
                command.Parameters.AddWithValue("date_time_start",
                    Convert.ToDateTime(date_time_start.Text.Replace("Чек", "")));
                command.Parameters.AddWithValue("client", Client.Tag?.ToString() ?? string.Empty);
                command.Parameters.AddWithValue("cash_desk_number", Convert.ToInt16(num_cash.Tag.ToString()));
                string commentValue = string.Empty;
                if (!string.IsNullOrEmpty(Comment.Text))
                {
                    commentValue = Comment.Text.Trim().Replace("'", "");

                    if (commentValue.Length > 50)
                    {
                        commentValue = commentValue.Substring(0, 50);
                    }
                }

                command.Parameters.AddWithValue("comment", commentValue);
                //command.Parameters.AddWithValue("cash", Convert.ToDecimal(sum_doc.Replace(",", ".")));
                command.Parameters.AddWithValue("cash", sum_doc);
                command.Parameters.AddWithValue("remainder", Convert.ToDecimal(remainder.Replace(".", ",")));
                command.Parameters.AddWithValue("date_time_write", Convert.ToDateTime(date_time_write));
                command.Parameters.AddWithValue("discount", calculation_of_the_discount_of_the_document());
                command.Parameters.AddWithValue("autor", User.Tag.ToString());

                if (its_deleted == "0")
                {
                    command.Parameters.AddWithValue("its_deleted", (last_rewrite ? 0 : 2));
                }
                else
                {
                    command.Parameters.AddWithValue("its_deleted", Convert.ToDecimal(its_deleted));
                }

                command.Parameters.AddWithValue("action_num_doc", action_num_doc.ToArray());
                command.Parameters.AddWithValue("check_type", CheckType.SelectedIndex);
                command.Parameters.AddWithValue("have_action", have_action);
                command.Parameters.AddWithValue("bonuses_it_is_written_off",
                    (CheckType.SelectedIndex == 1
                        ? Convert.ToDecimal(return_bonus)
                        : Convert.ToDecimal(pay_bonus_many)));
                command.Parameters.AddWithValue("is_sent", 0);
                command.Parameters.AddWithValue("cash_money", Convert.ToDecimal(cash_money.Replace(".", ",")));
                command.Parameters.AddWithValue("non_cash_money", Convert.ToDecimal(non_cash_money.Replace(".", ",")));
                command.Parameters.AddWithValue("sertificate_money",
                    Convert.ToDecimal(sertificate_money.Replace(".", ",")));
                command.Parameters.AddWithValue("id_transaction", id_transaction);
                command.Parameters.AddWithValue("its_print", false);
                command.Parameters.AddWithValue("id_transaction_sale", id_transaction_sale);
                command.Parameters.AddWithValue("clientInfo_vatin", txtB_inn.Text?.Trim() ?? string.Empty);
                command.Parameters.AddWithValue("clientInfo_name", txtB_name.Text?.Trim() ?? string.Empty);
                command.Parameters.AddWithValue("id_sale", id_sale.ToString());
                command.Parameters.AddWithValue("requisite", 0);
                command.Parameters.AddWithValue("bonuses_it_is_counted", Convert.ToDecimal(bonuses_it_is_counted));
                command.Parameters.AddWithValue("id_transaction_terminal", this.id_transaction_terminal);
                command.Parameters.AddWithValue("system_taxation", MainStaticClass.SystemTaxation);
                command.Parameters.AddWithValue("code_authorization_terminal", code_authorization_terminal);
                command.Parameters.AddWithValue("cash_money1", Convert.ToDecimal(sum1[0]));
                command.Parameters.AddWithValue("non_cash_money1", Convert.ToDecimal(sum1[1]));
                command.Parameters.AddWithValue("sertificate_money1", Convert.ToDecimal(sum1[2]));
                command.Parameters.AddWithValue("guid", guid);
                //command.Parameters.AddWithValue("guid1", guid1);
                command.Parameters.AddWithValue("payment_by_sbp", payment_by_sbp);
                command.Parameters.AddWithValue("sent_to_processing_center", 0);
                command.Parameters.AddWithValue("extra", this.Extra);
                command.Parameters.AddWithValue("order_state", isOrderBeingPaid ? (short)OrderState.Done : (short)OrderState);
                command.Parameters.AddWithValue("order_id", OrderId == 0 ? (object)DBNull.Value : OrderId);//если ноль то писать NULL так нужно чтобы в бд не сломался индекс

                command.Transaction = tran;
                command.ExecuteNonQuery();

                // ЗАМЕНА 1: Записываем товары из _productsData
                int numstr = 0;
                foreach (var product in _productsData)
                {
                    command = new NpgsqlCommand("INSERT INTO checks_table(" +
                                                "document_number, tovar_code, quantity, price, " +
                                                "price_at_a_discount, sum, sum_at_a_discount, numstr, action_num_doc, " +
                                                "action_num_doc1, action_num_doc2, bonus_standard, bonus_promotion, " +
                                                "promotion_b_mover, item_marker, guid,is_added_to_order_on_cash) VALUES(" +
                                                "@document_number, @tovar_code, @quantity, @price, " +
                                                "@price_at_a_discount, @sum, @sum_at_a_discount, @numstr, @action_num_doc, " +
                                                "@action_num_doc1, @action_num_doc2, @bonus_standard, @bonus_promotion, " +
                                                "@promotion_b_mover, @item_marker, @guid,@is_added_to_order_on_cash)", conn);

                    command.Parameters.AddWithValue("document_number", numdoc);
                    command.Parameters.AddWithValue("tovar_code", product.Code);
                    command.Parameters.AddWithValue("quantity", product.Quantity);
                    command.Parameters.AddWithValue("price", product.Price);
                    command.Parameters.AddWithValue("price_at_a_discount", product.PriceAtDiscount);
                    command.Parameters.AddWithValue("sum", product.Sum);
                    command.Parameters.AddWithValue("sum_at_a_discount", product.SumAtDiscount);
                    command.Parameters.AddWithValue("numstr", numstr);
                    command.Parameters.AddWithValue("action_num_doc", product.Action);
                    command.Parameters.AddWithValue("action_num_doc1", product.Gift);
                    command.Parameters.AddWithValue("action_num_doc2", product.Action2);
                    command.Parameters.AddWithValue("bonus_standard", 0); // Нужно добавить поле в ProductItem
                    command.Parameters.AddWithValue("bonus_promotion", 0); // Нужно добавить поле в ProductItem
                    command.Parameters.AddWithValue("promotion_b_mover", 0); // Нужно добавить поле в ProductItem
                    command.Parameters.AddWithValue("item_marker", (product.Mark ?? "0").Replace("'", "vasya2021"));
                    command.Parameters.AddWithValue("guid", guid);
                    command.Parameters.AddWithValue("is_added_to_order_on_cash", product.IsAddedToOrderOnCash);

                    command.Transaction = tran;
                    command.ExecuteNonQuery();
                    numstr++;
                }

                // ЗАМЕНА 2: Записываем сертификаты из _certificatesData
                foreach (var certificate in _certificatesData)
                {
                    command = new NpgsqlCommand("INSERT INTO checks_table(" +
                                                "document_number, tovar_code, quantity, price, " +
                                                "price_at_a_discount, sum, sum_at_a_discount, numstr, action_num_doc, " +
                                                "action_num_doc1, action_num_doc2, item_marker, guid) VALUES(" +
                                                "@document_number, @tovar_code, @quantity, @price, " +
                                                "@price_at_a_discount, @sum, @sum_at_a_discount, @numstr, @action_num_doc, " +
                                                "@action_num_doc1, @action_num_doc2, @item_marker, @guid)", conn);

                    command.Parameters.AddWithValue("document_number", numdoc);
                    command.Parameters.AddWithValue("tovar_code", Convert.ToInt64(certificate.Code));
                    command.Parameters.AddWithValue("quantity", 1);
                    command.Parameters.AddWithValue("price", certificate.Nominal * -1);
                    command.Parameters.AddWithValue("price_at_a_discount", certificate.Nominal * -1);
                    command.Parameters.AddWithValue("sum", certificate.Nominal * -1);
                    command.Parameters.AddWithValue("sum_at_a_discount", certificate.Nominal * -1);
                    command.Parameters.AddWithValue("numstr", numstr);
                    command.Parameters.AddWithValue("action_num_doc", 0);
                    command.Parameters.AddWithValue("action_num_doc1", 0);
                    command.Parameters.AddWithValue("action_num_doc2", 0);
                    command.Parameters.AddWithValue("item_marker", certificate.Barcode);
                    command.Parameters.AddWithValue("guid", guid);
                    

                    command.Transaction = tran;
                    command.ExecuteNonQuery();
                    numstr++;

                    // Обновляем статус сертификата в локальной базе
                    command = new NpgsqlCommand("UPDATE sertificates SET is_active = 0 WHERE code_tovar = @tovar_code",
                        conn);
                    command.Parameters.AddWithValue("tovar_code", Convert.ToInt64(certificate.Code));
                    command.Transaction = tran;
                    command.ExecuteNonQuery();
                }

                tran.Commit();
                conn.Close();

                if (isOrderBeingPaid)
                {
                    OrderState = OrderState.Done;   // в памяти — только после успешной записи
                }

                if (sendToScreen)
                {
                    if (last_rewrite)
                    {
                        IsNewCheck = false;
                        if (this.check_type.SelectedIndex == 0)
                        {
                            SendDataToCustomerScreen(0, 0, 0);
                        }
                    }
                    else
                    {
                        IsNewCheck = true;
                        if (this.check_type.SelectedIndex == 0)
                        {
                            SendDataToCustomerScreen(1, 0, 1);
                        }
                    }

                    if (its_deleted == "1")
                    {
                        if (this.check_type.SelectedIndex == 0)
                        {
                            SendDataToCustomerScreen(0, 0, 0);
                        }
                    }
                }

                result = true;
            }
            catch (Exception ex)
            {
                if (tran != null)
                {
                    tran.Rollback();
                }

                MainStaticClass.WriteRecordErrorLog(ex, numdoc, MainStaticClass.CashDeskNumber, "write_new_document");
                await MessageBoxHelper.Show("Ошибка при записи документа " + ex.Message, "Запись документа",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
                result = false;
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            if (result)
            {
                MainStaticClass.Last_Write_Check = DateTime.Now;
                MainStaticClass.write_event_in_log("Финальная запись чека(Успех)", "write_new_document",
                    numdoc.ToString());
            }

            return result;
        }

        public class CustomerScreen
        {
            public List<CheckPosition> ListCheckPositions { get; set; }
            public int show_price { get; set; }
        }

        public class CheckPosition
        {
            public string NamePosition { get; set; }
            public string Quantity { get; set; }
            public string Price { get; set; }
        }

        /// <summary>
        /// Если mode == 0 то тогда товары не передаются чек закрыт
        /// mode == 1 Это отрисовка товаров 
        /// Если show_price == 0 тогда цены не отображаются
        /// отображаются номенклатура и количество
        /// Если show_price == 1 тогда цены отображаются, пока 
        /// этот режим будет доступен после перехода в окно оплаты
        /// </summary>
        /// <param name="mode"></param>
        public async void SendDataToCustomerScreen(int mode, int show_price, int calculate_actionc)
        {
            try
            {
                if (_productsData.Count == 0)
                {
                    return;
                }

                //if ((MainStaticClass.UseOldProcessiingActions) || (!itsnew))
                if ((mode == 1 && show_price == 1) || (mode == 0 && show_price == 0))
                {
                    CustomerScreen customerScreen = new CustomerScreen();
                    customerScreen.show_price = show_price;
                    customerScreen.ListCheckPositions = new List<CheckPosition>();
                    if (mode == 1)
                    {
                        foreach (var product in _productsData)
                        {
                            CheckPosition checkPosition = new CheckPosition();
                            checkPosition.NamePosition = product.Tovar; // Наименование товара
                            checkPosition.Quantity = product.Quantity.ToString(); // Количество
                            checkPosition.Price = product.PriceAtDiscount.ToString(); // Цена со скидкой
                            customerScreen.ListCheckPositions.Add(checkPosition);
                        }
                    }

                    string message = JsonConvert.SerializeObject(customerScreen, Formatting.Indented,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                    SendUDPMessage(message);
                }
                else
                {
                    CustomerScreen customerScreen = new CustomerScreen();
                    customerScreen.show_price = 1;
                    customerScreen.ListCheckPositions = new List<CheckPosition>();
                    DataTable dataTable = await to_define_the_action_dt(false);

                    foreach (var product in _productsData)
                    {
                        CheckPosition checkPosition = new CheckPosition();
                        checkPosition.NamePosition = product.Tovar; // Наименование товара
                        checkPosition.Quantity = product.Quantity.ToString(); // Количество
                        checkPosition.Price = product.PriceAtDiscount.ToString(); // Цена со скидкой
                        customerScreen.ListCheckPositions.Add(checkPosition);
                    }

                    this.txtB_total_sum.Text = calculation_of_the_sum_of_the_document().ToString() + " / " +
                                               Math.Round(
                                                       Convert.ToDouble(dataTable.Compute("Sum(sum_at_discount)",
                                                           (string)null)), 2)
                                                   .ToString(
                                                       "F2"); //calculation_of_the_sum_of_the_document().ToString() +" / "+Convert.ToDouble(dataTable.Compute("Sum(sum_at_discount)", (string)null)).ToString("F2");                        


                    string message = JsonConvert.SerializeObject(customerScreen, Formatting.Indented,
                        new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                    SendUDPMessage(message);
                }

            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("SendDataToCustomerScreen " + ex.Message, "SendDataToCustomerScreen ",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        /// <summary>
        /// Здесь происходит обработка по всем 
        /// регулярным акциям течто со штрихкодом
        /// и те что без штрихкода        
        /// </summary>
        /// <param name="show_messages"></param>
        /// <returns></returns>
        private async Task<DataTable> to_define_the_action_dt(bool show_messages)
        {
            DataTable? dataTable = null;
            if (!IsNewCheck)
            {
                return dataTable;
            }

            if (this.check_type.SelectedIndex > 0)
            {
                return dataTable;
            }

            ProcessingOfActions processingOfActions = new ProcessingOfActions();
            processingOfActions.cc = this;
            action_num_doc = new List<int>(); //При каждом пересчете список предварительно обнуляется
            Console.WriteLine($"✓ Создание дт ");
            processingOfActions.dt = processingOfActions.CreateDataTableFromProducts(_productsData);
            Console.WriteLine($"✓ Установка флага показа сообщений ");
            processingOfActions.show_messages = show_messages;

            MainStaticClass.write_event_in_log(" Попытка обработать акции по штрихкодам ", "Документ чек",
                numdoc.ToString());
            Console.WriteLine($"✓ Перед  Попытка обработать акции по штрихкодам");
            foreach (string barcode in action_barcode_list)
            {
                await processingOfActions.to_define_the_action_dt(barcode);
            }

            Console.WriteLine($"✓ После обработки акции по штрихкодам");
            Console.WriteLine($"✓ Перед  Попытка обработать акции по клиентам");
            if (client.Tag != null)
            {
                await processingOfActions.to_define_the_action_personal_dt(this.client.Tag.ToString());
            }

            Console.WriteLine($"✓ После обработки акции по клиентам и перед основной обработкой акций ");

            await processingOfActions.to_define_the_action_dt();

            dataTable = processingOfActions.dt;

            if (show_messages) //если с показом сообщений, то это уже боевой режим 
            {
                have_action = processingOfActions.have_action;
            }

            return dataTable;
        }

        //public List<ProductItem> CreateProductsFromDataTable(DataTable dt)
        //{
        //    var products = new List<ProductItem>();

        //    foreach (DataRow row in dt.Rows)
        //    {
        //        // Проверяем на null значения
        //        var product = new ProductItem
        //        {
        //            Code = row["tovar_code"] != DBNull.Value ? Convert.ToInt32(row["tovar_code"]) : 0,
        //            Tovar = row["tovar_name"] != DBNull.Value ? row["tovar_name"].ToString() : string.Empty,
        //            Quantity = row["quantity"] != DBNull.Value ? Convert.ToDecimal(row["quantity"]) : 0,
        //            Price = row["price"] != DBNull.Value ? Convert.ToDecimal(row["price"]) : 0,
        //            PriceAtDiscount = row["price_at_discount"] != DBNull.Value ? Convert.ToDecimal(row["price_at_discount"]) : 0,
        //            Sum = row["sum_full"] != DBNull.Value ? Convert.ToDecimal(row["sum_full"]) : 0,
        //            SumAtDiscount = row["sum_at_discount"] != DBNull.Value ? Convert.ToDecimal(row["sum_at_discount"]) : 0,
        //            Action = row["action"] != DBNull.Value ? Convert.ToInt32(row["action"]) : 0,
        //            Gift = row["gift"] != DBNull.Value ? Convert.ToInt32(row["gift"]) : 0,
        //            Action2 = row["action2"] != DBNull.Value ? Convert.ToInt32(row["action2"]) : 0,
        //            Mark = row["marking"] != DBNull.Value ? row["marking"].ToString() : "0"
        //        };

        //        products.Add(product);
        //    }

        //    return products;
        //}

        public List<ProductItem> CreateProductsFromDataTable(DataTable dt)
        {
            var products = new List<ProductItem>();

            foreach (DataRow row in dt.Rows)
            {
                int code = row["tovar_code"] != DBNull.Value ? Convert.ToInt32(row["tovar_code"]) : 0;
                string mark = row["marking"] != DBNull.Value ? row["marking"].ToString() : "0";

                // Восстанавливаем флаги из резервной копии (созданной в BackupProductsData)
                ProductItem backupItem = FindBackupItem(code, mark);

                var product = new ProductItem
                {
                    Code = code,
                    Tovar = row["tovar_name"] != DBNull.Value ? row["tovar_name"].ToString() : string.Empty,
                    Quantity = row["quantity"] != DBNull.Value ? Convert.ToDecimal(row["quantity"]) : 0,
                    Price = row["price"] != DBNull.Value ? Convert.ToDecimal(row["price"]) : 0,
                    PriceAtDiscount = row["price_at_discount"] != DBNull.Value
                        ? Convert.ToDecimal(row["price_at_discount"])
                        : 0,
                    Sum = row["sum_full"] != DBNull.Value ? Convert.ToDecimal(row["sum_full"]) : 0,
                    SumAtDiscount = row["sum_at_discount"] != DBNull.Value
                        ? Convert.ToDecimal(row["sum_at_discount"])
                        : 0,
                    Action = row["action"] != DBNull.Value ? Convert.ToInt32(row["action"]) : 0,
                    Gift = row["gift"] != DBNull.Value ? Convert.ToInt32(row["gift"]) : 0,
                    Action2 = row["action2"] != DBNull.Value ? Convert.ToInt32(row["action2"]) : 0,
                    Mark = mark,

                    // Восстанавливаем флаги, потеря которых ломает логику
                    IsSertificate = backupItem?.IsSertificate ?? false,
                    IsFractional = backupItem?.IsFractional ?? false,
                    IsMarked = backupItem?.IsMarked ?? false,

                    // Сохраняем MaxQuantity для корректной работы ограничения при возврате
                    MaxQuantity = backupItem?.MaxQuantity ?? 0
                };

                products.Add(product);
            }

            return products;
        }

        /// <summary>
        /// Ищет товар в резервной копии по коду и маркировке/штрихкоду.
        /// Для сертификатов и маркированных товаров — точное совпадение по коду И маркировке.
        /// Для обычных товаров — совпадение по коду.
        /// </summary>
        private ProductItem FindBackupItem(int code, string mark)
        {
            // 1. Для сертификатов (mark = штрихкод сертификата) и маркированных товаров
            //    ищем точное совпадение по коду И маркировке
            if (!string.IsNullOrEmpty(mark) && mark.Trim() != "0")
            {
                var item = _productsDataBackup.FirstOrDefault(p =>
                    p.Code == code && p.Mark == mark);
                if (item != null) return item;
            }

            // 2. Если не нашли по маркировке — ищем только по коду
            //    (для обычных товаров с mark = "0")
            return _productsDataBackup.FirstOrDefault(p => p.Code == code);
        }

        private async void SendUDPMessage(string message)
        {
            UdpClient sender = new UdpClient(); // создаем UdpClient для отправки сообщений
            try
            {
                byte[] data = Encoding.UTF8.GetBytes(message);
                sender.Send(data, data.Length, "127.0.0.1", 12345); // отправка
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("SendDataToCustomerScreen " + ex.Message, "SendUDPMessage",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                sender.Close();
                sender.Dispose();
            }
        }

        //private async void ClientBarcodeOrPhone_KeyDown(object? sender, KeyEventArgs e)
        //{
        //    if (e.Key == Key.Enter)
        //    {
        //        if (await IsPaymentLockedAsync()) return;
        //        MainStaticClass.write_event_in_log(" Перед началом поиска клиента ", "Документ чек", numdoc.ToString());
        //        ProcessClientDiscount(ClientBarcodeOrPhone.Text.Trim());
        //    }
        //    else
        //    {
        //        // Разрешаем только цифры и Backspace
        //        if (!IsDigitKey(e.Key) && e.Key != Key.Back && e.Key != Key.Delete)
        //        {
        //            e.Handled = true;
        //        }
        //    }
        //}

        // Метод для проверки, является ли клавиша цифрой
        private bool IsDigitKey(Key key)
        {
            // Проверяем цифры на основной клавиатуре
            if (key >= Key.D0 && key <= Key.D9)
                return true;

            // Проверяем цифры на NumPad
            if (key >= Key.NumPad0 && key <= Key.NumPad9)
                return true;

            return false;
        }

        /// <summary>
        /// Обработка ввода дисконтной карты клиента
        /// </summary>
        /// <param name="barcode"></param>
        private async void ProcessClientDiscount(string barcode)
        {
            try
            {
                Console.WriteLine("Начинаем поиск клиента " + barcode);

                Discount = 0;

                if ((barcode.Trim().Length == 10) || (barcode.Trim().Length == 13))
                {
                    Console.WriteLine("Прошли проверку 10-13 " + barcode);
                    MainStaticClass.write_event_in_log(" Код клиента имеет нормальную длину " + barcode, " Документ ",
                        numdoc.ToString());
                    //if (MainStaticClass.PassPromo == "")
                    //{
                    NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
                    conn.Open();
                    NpgsqlCommand command = new NpgsqlCommand();
                    command.Connection = conn;

                    if (barcode.Substring(0, 1) == "9")
                    {
                        Console.WriteLine("check_and_verify_phone_number " + barcode);
                        check_and_verify_phone_number(
                            barcode); //возможно что это новый клиент необходимо провести проверку 

                        command.CommandText = " SELECT 5.00,clients.code,clients.name,clients.phone AS clients_phone," +
                                              " temp_phone_clients.phone AS temp_phone_clients_phone,attribute,clients.its_work,COALESCE(clients.bonus_is_on,0) AS bonus_is_on  FROM clients " +
                                              " left join temp_phone_clients ON clients.code = temp_phone_clients.barcode " +
                                              " WHERE clients.phone='" + barcode + "' AND clients.its_work = 1 ";
                    }
                    else
                    {
                        Console.WriteLine("Текст по карте " + barcode);
                        command.CommandText = " SELECT 5.00,clients.code,clients.name,clients.phone AS clients_phone," +
                                              " temp_phone_clients.phone AS temp_phone_clients_phone,attribute,clients.its_work,COALESCE(clients.bonus_is_on,0) AS bonus_is_on  FROM clients " +
                                              " left join temp_phone_clients ON clients.code = temp_phone_clients.barcode " +
                                              " WHERE clients.code='" + barcode + "' AND clients.its_work = 1 ";
                    }

                    MainStaticClass.write_event_in_log("Старт поиска клиента", "Документ чек", numdoc.ToString());

                    NpgsqlDataReader reader = command.ExecuteReader();
                    //bool client_find = false;
                    Console.WriteLine("Перед началом поиска клиента, выборка из базы " + barcode);
                    while (reader.Read())
                    {
                        Console.WriteLine("Начинаем поиск клиента, выборка из базы " + barcode);
                        //bool client_find = true;

                        if (reader["its_work"].ToString() != "1")
                        {
                            //await MessageBoxHelper.Show(" Эта карточка клиента заблокирована !!!","Проверка ввода клиента",MessageBoxButton.OK,MessageBoxType.Error);
                            break;
                        }

                        client_barcode_scanned = 1;

                        Discount = Convert.ToDouble(reader.GetDecimal(0)) / 100;

                        if (reader["attribute"].ToString().Trim() == "1")
                        {
                            client.Background =
                                Brushes.LightGreen; // System.Drawing.ColorTranslator.FromHtml("#22FF99");
                        }

                        MainStaticClass.write_event_in_log(" Клиент найден ", "Документ чек", numdoc.ToString());
                        MainStaticClass.write_event_in_log(" Присвоение значения реквизиту на форме ", " Документ ",
                            numdoc.ToString());

                        this.client.Tag = reader["code"].ToString();
                        this.client.Text = reader["name"].ToString();
                    }

                    reader.Close();
                    conn.Close();


                    if (this.Client.Tag == null) //По каким то причинам клиент или не найден или не прошел проверки 
                    {
                        Console.WriteLine("this.Client.Tag == null " + barcode);
                        MainStaticClass.write_event_in_log(" Клиент не найден ", "Документ чек", numdoc.ToString());
                        await MessageBoxHelper.Show(
                            "Клиент не найден\r\n" + barcode + "\r\nКоличество символов" +
                            barcode.Trim().Length.ToString(), "Поиск клиента", MessageBoxButton.OK, MessageBoxType.Info,
                            this);
                        this.InputSearchProduct.Focus();
                        return;
                    }
                    else
                    {
                        Console.WriteLine("this.Client.Tag != null " + barcode);
                    }


                    if (CheckType.SelectedIndex == 1) //При возврате теперь можно использовать карту клиента 
                    {
                        Discount = 0;
                    }

                    //Discount = Discount / 100;

                    if (Discount != 0) //Пересчитать цены 
                    {
                        MainStaticClass.write_event_in_log(" Начало пересчета ТЧ " + barcode, " Документ ",
                            numdoc.ToString());
                        await RecalculateAllProducts();
                        MainStaticClass.write_event_in_log(" Окончание пересчета ТЧ " + barcode, " Документ ",
                            numdoc.ToString());
                    }
                }
                else
                {
                    await MessageBoxHelper.Show("Введено неверное количество символов");
                }

                SendDataToCustomerScreen(1, 0, 1);
                MainStaticClass.write_event_in_log(" Выход из процедуры поиска клиента " + barcode, " Документ ",
                    numdoc.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine("ProcessClientDiscount ОШИБКА !!!" + ex.Message + " " + ex.StackTrace.ToString());

                await MessageBoxHelper.Show(
                    "ProcessClientDiscount ОШИБКА !!!" + ex.Message + " " + ex.StackTrace.ToString(),
                    "ProcessClientDiscount",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        private async Task RecalculateAllProducts(bool write = true)
        {
            try
            {
                MainStaticClass.write_event_in_log(" Начало пересчета ТЧ ", "Документ", numdoc.ToString());
                Console.WriteLine($"=== Начало пересчета всех товаров (кол-во: {_productsData.Count}) ===");
                Console.WriteLine($"Скидка клиента: {Discount * 100}%");

                // Перебираем все товары в коллекции
                for (int i = 0; i < _productsData.Count; i++)
                {
                    var product = _productsData[i];

                    // Запоминаем исходную цену со скидкой перед пересчетом
                    decimal originalDiscountedPrice = product.PriceAtDiscount;

                    RecalculateProductSums(product);

                    // Обновляем только одну строку в Grid
                    UpdateProductRowInGrid(i);

                    // Логируем изменения
                    if (originalDiscountedPrice != product.PriceAtDiscount)
                    {
                        Console.WriteLine($"Цена изменена: {originalDiscountedPrice} -> {product.PriceAtDiscount}");
                    }
                }

                UpdateTotalSum();

                Console.WriteLine($"=== Конец пересчета всех товаров ===");
                MainStaticClass.write_event_in_log(" Окончание пересчета ТЧ ", "Документ", numdoc.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при пересчете всех товаров: {ex.Message}");

                await MessageBoxHelper.Show($"✗ Ошибка при пересчете всех товаров: {ex.Message}",
                    "Пересчет всех товаров",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        /// <summary>
        /// При вводе номера телефона
        /// сначала происходит проверка 
        /// наличия клиента с таким номером телефона
        /// если клиент не найден он создается и работа 
        /// происходит с новой виртуальной картой 
        /// равной номеру телефона, если клиент 
        /// найден тогда действия с ним
        /// 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void check_and_verify_phone_number(string phone_number)
        {
            MainStaticClass.write_event_in_log(" Проверка наличия телефона старт ", " Документ ", numdoc.ToString());
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                conn.Open();
                string query = "SELECT code,name FROM clients where phone='" + phone_number + "'";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                bool client_exist = false;
                while (reader.Read())
                {
                    client_exist = true;
                    MainStaticClass.write_event_in_log(" Присвоение значения реквизиту на форме ", " Документ ",
                        numdoc.ToString());
                    client.Tag = reader["code"].ToString();
                    client.Text = reader["name"].ToString();
                    Discount = Convert.ToDouble(0.05);
                }

                reader.Close();

                if (!client_exist)
                {
                    MainStaticClass.write_event_in_log(" Проверка наличия телефона это новый телефон  ", " Документ ",
                        numdoc.ToString());
                    query = "DELETE FROM temp_phone_clients WHERE phone='" + phone_number + "'";
                    command = new NpgsqlCommand(query, conn);
                    command.ExecuteNonQuery();
                    query = "INSERT INTO temp_phone_clients(barcode, phone)VALUES ('" + phone_number + "','" +
                            phone_number + "')";
                    command = new NpgsqlCommand(query, conn);
                    command.ExecuteNonQuery();
                    conn.Close();
                    if (client.Tag == null)
                    {
                        MainStaticClass.write_event_in_log(" Присвоение значения реквизиту на форме ", " Документ ",
                            numdoc.ToString());
                        client.Tag = phone_number;
                        client.Text = phone_number;
                        Discount = Convert.ToDouble(0.05);
                    }
                }

                //Пересчет ТЧ в любом случае
                MainStaticClass.write_event_in_log(" Начало пересчета ТЧ " + phone_number, " Документ ",
                    numdoc.ToString());
                await RecalculateAllProducts();
                MainStaticClass.write_event_in_log(" Окончание пересчета ТЧ " + phone_number, " Документ ",
                    numdoc.ToString());
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show(" Ошибки при записи номера телефона " + ex.Message,
                    "Запись номера телефона", MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }
        }

        private async void InputSearchProduct_KeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Enter:
                    // ✅ Единая проверка
                    if (await IsPaymentLockedAsync())
                    {
                        e.Handled = true;
                        return;
                    }

                    Console.WriteLine("Enter нажат в поле поиска товара");
                    e.Handled = true;
                    FindProduct();

                    break;
            }
        }

        private async void FindProduct()
        {
            try
            {
                string search_param = InputSearchProduct.Text?.Trim();

                // 1. Проверка типа чека (Возврат)
                if (CheckType.SelectedIndex == 1)
                {
                    await MessageBoxHelper.Show(
                        "В чек возврата нельзя добавлять новые товары.\nВы можете только изменить количество уже добавленных товаров.",
                        "Информация",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning,
                        this);

                    InputSearchProduct.Text = string.Empty;
                    return;
                }

                // 2. Проверка на пустой ввод
                if (string.IsNullOrEmpty(search_param))
                {
                    return;
                }

                // Очищаем поле ввода сразу после получения данных
                InputSearchProduct.Text = string.Empty;

                // 3. Основная логика
                int length = search_param.Length;

                if (length > 14) // Это может быть код маркировки
                {
                    // Очищаем код от служебных символов сканера
                    search_param = CleanQrCodeString(search_param);

                    // Обновляем длину после очистки (важно!)
                    length = search_param.Length;

                    // Валидация кода маркировки
                    if (!await ValidateQrCodeAsync(search_param))
                    {
                        return;
                    }

                    // Извлечение GTIN
                    string gtin = string.Empty;

                    if (length > 18)
                    {
                        // Стандартный формат DataMatrix: 01<GTIN>21<SERIAL>
                        // ✅ Убрали дублирующую проверку длины
                        if (search_param.StartsWith("01") &&
                            search_param.Length >= 18 &&
                            search_param.Substring(16, 2) == "21")
                        {
                            gtin = search_param.Substring(3, 13);
                            await FindBarcodeOrCodeInTovarNewAsync(gtin, search_param);
                        }
                        else
                        {
                            // Нестандартный формат — пробуем извлечь GTIN со 2-го символа
                            if (search_param.Length >= 14)
                            {
                                gtin = search_param.Substring(1, 13);
                                await FindBarcodeOrCodeInTovarNewAsync(gtin, search_param);
                            }
                            else
                            {
                                // Код слишком короткий — ищем как есть
                                await FindBarcodeOrCodeInTovarNewAsync(search_param, "");
                            }
                        }
                    }
                    else
                    {
                        // Длина > 13 но <= 18 (промежуточные варианты)
                        await FindBarcodeOrCodeInTovarNewAsync(search_param, "");
                    }
                }
                else // Length <= 13 (Обычный штрих-код EAN13 или короткий код)
                {
                    await FindBarcodeOrCodeInTovarNewAsync(search_param, "");
                }
            }
            catch (Exception ex)
            {
                // ✅ Логируем ошибку для техподдержки
                Console.WriteLine($"Критическая ошибка в find_product: {ex.Message}");
                MainStaticClass.WriteRecordErrorLog(
                    ex,
                    0,
                    MainStaticClass.CashDeskNumber,
                    "Ошибка в find_product");

                // ✅ Проверяем, не закрыто ли окно, перед показом UI
                if (!_isDisposed)
                {
                    await MessageBoxHelper.Show(
                        $"Произошла ошибка при поиске товара:\n{ex.Message}",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                }
            }
        }

        /// <summary>
        /// Показ окна "Товар не найден" с правильным управлением фокусом
        /// </summary>
        private async Task ShowTovarNotFoundWindow(Window owner)
        {
            // ВАЖНО: Останавливаем таймер фокуса ПЕРЕД открытием модального окна
            StopFocusKeeper();

            try
            {
                await ModalWindowHelper.ShowModalWindow<TovarNotFound>(owner, InputSearchProduct);
            }
            finally
            {
                // ВАЖНО: Перезапускаем таймер ПОСЛЕ закрытия модального окна
                // Но только если это новый чек продажи
                if (IsNewCheck && CheckType?.SelectedIndex == 0)
                {
                    StartFocusKeeper();
                }
            }
        }

        public async Task FindBarcodeOrCodeInTovarNewAsync(string barcode, string marking_code)
        {
            try
            {
                // ✅ ЗАЩИТА: Блокировка после попытки оплаты
                if (await IsPaymentLockedAsync()) return;

                // ✅ Повторная проверка: если документ не новый — выходим
                if (!IsNewCheck)
                {
                    return;
                }

                // ✅ Проверка типа чека
                if (this.check_type.SelectedIndex > 0)
                {
                    if (barcode.Trim().Length > 6)
                    {
                        await MessageBoxHelper.Show(
                            "Поиск товара прерван! Длина кода превышает 6 символов",
                            "Поиск товара",
                            MessageBoxButton.OK,
                            MessageBoxType.Error,
                            this);
                        return;
                    }
                }
                else if (this.check_type.SelectedIndex < 0)
                {
                    await MessageBoxHelper.Show(
                        "Произошла ошибка при получении типа чека. Чек будет закрыт, попробуйте создать его заново.",
                        "Проверки при получении типа чека",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                    MainStaticClass.WriteRecordErrorLog(
                        "Произошла ошибка при получении типа чека",
                        "find_barcode_or_code_in_tovar_new",
                        numdoc,
                        MainStaticClass.CashDeskNumber,
                        "Произошла ошибка при получении типа чека, чек будет закрыт попробуйте создать его заново");

                    var window = this.FindAncestorOfType<Window>();
                    window?.Close();
                    return;
                }

                MainStaticClass.write_event_in_log(
                    "Попытка добавить новый товар в чек " + barcode,
                    "Документ чек",
                    numdoc.ToString());

                // ✅ Проверка весового товара со шкалы
                bool ProductFromScales = false;
                double WeightFromScales = 0;
                if (barcode.Length == 13 && barcode.Substring(0, 2) == "23")
                {
                    WeightFromScales = Math.Round(
                        double.Parse(barcode.Substring(8, 4)) / 1000,
                        3,
                        MidpointRounding.AwayFromZero);
                    barcode = Convert.ToInt32(barcode.Substring(2, 6)).ToString();
                    ProductFromScales = true;
                }

                // ✅ Поиск товара
                ProductData productData = await InventoryManager.FindProductAsync(barcode, this);

                if (productData.IsEmpty())
                {
                    LastTovar.Text = barcode;
                    await ShowTovarNotFoundWindow(this);
                    return;
                }

                // ✅ Проверка маркированного товара
                if (!await MainStaticClass.GetOfflineAsync())
                {
                    if (productData.IsMarked())
                    {
                        bool error = false;

                        if (string.IsNullOrEmpty(marking_code))
                        {
                            var dialog = new InputActionBarcode
                            {
                                call_type = 6,
                                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                                CanResize = false,
                                SystemDecorations = SystemDecorations.None
                            };

                            bool? result = await dialog.ShowModalBlocking(this as Window);
                            await ActivateWindow(this);

                            if (result == true && !string.IsNullOrEmpty(dialog.EnteredBarcode))
                            {
                                marking_code = CleanQrCodeString(dialog.EnteredBarcode);

                                if (!qr_code_lenght.Contains(marking_code.Length))
                                {
                                    await MessageBoxHelper.Show(
                                        $"{marking_code}\r\nВаш код маркировки имеет длину {marking_code.Length} символов, " +
                                        "при этом он не входит в допустимый диапазон.",
                                        "Проверка qr-кода",
                                        MessageBoxButton.OK,
                                        MessageBoxType.Error,
                                        this);
                                    error = true;
                                }
                                else if (string.IsNullOrEmpty(marking_code))
                                {
                                    if (!productData.IsRefusalMarking())
                                    {
                                        error = true;
                                    }
                                }
                            }
                            else
                            {
                                if (!productData.IsRefusalMarking())
                                {
                                    error = true;
                                }
                            }
                        }

                        if (error)
                        {
                            LastTovar.Text = barcode;
                            await ShowTovarNotFoundWindow(this);
                            this.Focus();
                            return;
                        }

                        //if (!MainStaticClass.Offline)
                        //{
                        if (marking_code.Trim() !=
                            "") //Может быть пустой если стоит признак пропускать маркировку и отказались от ввода кода 
                        {
                            marking_code = add_gs1(marking_code);

                            if (!string.IsNullOrEmpty(marking_code))
                            {
                                if (CheckMarkingExists(marking_code))
                                {
                                    await MessageBoxHelper.Show(
                                        "Маркировка этого товара уже добавлена в чек. Нельзя добавить одну и ту же маркировку дважды.",
                                        "Проверка маркировки",
                                        MessageBoxButton.OK,
                                        MessageBoxType.Error,
                                        this);
                                    return;
                                }
                            }

                            if (productData.IsCDNCheck())
                            {
                                bool cdnOk = MainStaticClass.IncludedPiot
                                    ? await MainStaticClass.piot_cdn_check(productData, marking_code, this)
                                    : await MainStaticClass.cdn_check(productData, marking_code, this);

                                if (!cdnOk)
                                {
                                    if (!productData.IsRefusalMarking())
                                    {
                                        await ShowTovarNotFoundWindow(this);
                                        this.Focus();
                                        await ActivateWindow(this);
                                    }

                                    return;
                                }

                                await ActivateWindow(this);
                            }

                            var printingUsingLibraries = new PrintingUsingLibraries();
                            if (!await printingUsingLibraries.check_marking_code(
                                    marking_code,
                                    this.numdoc.ToString(),
                                    this.cdn_markers_result_check,
                                    this.check_type.SelectedIndex))
                            {
                                LastTovar.Text = barcode;
                                await ShowTovarNotFoundWindow(this);
                                this.Focus();
                                return;
                            }
                        }
                        else
                        {
                            if (!productData.IsRefusalMarking())
                            {
                                LastTovar.Text = barcode;
                                await ShowTovarNotFoundWindow(this);
                                this.Focus();
                                return;
                            }
                        }
                        //}
                    }
                }

                // ✅ Проверка лимита строк в чеке
                if (this._productsTableGrid.RowDefinitions.Count - 1 > 70)
                {
                    await MessageBoxHelper.Show(
                        "В одном чеке может быть максимум 70 строк.\r\nЕсли у покупателя еще есть товары — продавайте их в другом чеке.",
                        "Проверка количества строк",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                    LastTovar.Text = barcode;
                    await ShowTovarNotFoundWindow(this);
                    this.Focus();
                    return;
                }

                // ✅ Проверка сертификата на дубликат
                if (productData.isCertificate() && CheckCertificateExists(barcode))
                {
                    await MessageBoxHelper.Show(
                        "Этот сертификат уже добавлен в чек",
                        "Проверка сертификата",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                    this.Focus();
                    return;
                }

                // ✅ Проверка: весовой товар + вес со шкалы
                if (!productData.IsFractional() && WeightFromScales != 0)
                {
                    await MessageBoxHelper.Show(
                        $"Товар с кодом/штрихкодом {barcode} не является весовым и в чек добавлен не будет",
                        "Проверка ввода товара",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                    this.Focus();
                    return;
                }

                //// ✅ Проверка сертификата через сервер
                //if (productData.isCertificate())
                //{
                //    if (!await check_sertificate_for_sales(barcode))
                //    {
                //        return;
                //    }

                //    DS ds = MainStaticClass.get_ds();
                //    ds.Timeout = 60000;

                //    string nick_shop = MainStaticClass.Nick_Shop.Trim();
                //    string code_shop = MainStaticClass.Code_Shop.Trim();
                //    if (string.IsNullOrEmpty(nick_shop) || string.IsNullOrEmpty(code_shop))
                //    {
                //        await MessageBoxHelper.Show(
                //            string.IsNullOrEmpty(nick_shop) ? "Не удалось получить название магазина" : "Не удалось получить код магазина",
                //            "Ошибка",
                //            MessageBoxButton.OK,
                //            MessageBoxType.Error,
                //            this);
                //        return;
                //    }

                //    string count_day = CryptorEngine.get_count_day();
                //    string key = nick_shop + count_day + code_shop;
                //    string encrypt_data = CryptorEngine.Encrypt(barcode, true, key);

                //    string status;
                //    try
                //    {
                //        status = ds.GetStatusSertificat(
                //            MainStaticClass.Nick_Shop,
                //            encrypt_data,
                //            MainStaticClass.GetWorkSchema.ToString());
                //    }
                //    catch (Exception ex)
                //    {
                //        await MessageBoxHelper.Show(
                //            ex.Message + "\r\nОтсутствует доступ в интернет с кассы или сервера сертификатов.",
                //            "Проверка сертификата",
                //            MessageBoxButton.OK,
                //            MessageBoxType.Error,
                //            this);
                //        MainStaticClass.WriteRecordErrorLog(
                //            ex,
                //            numdoc,
                //            MainStaticClass.CashDeskNumber,
                //            "Проверка активации сертификата при продаже");
                //        return;
                //    }

                //    if (status == "-1")
                //    {
                //        await MessageBoxHelper.Show(
                //            "Произошли ошибки на сервере при работе с сертификатами",
                //            "Проверка сертификата",
                //            MessageBoxButton.OK,
                //            MessageBoxType.Error,
                //            this);
                //        MainStaticClass.WriteRecordErrorLog(
                //            "Произошли ошибки на сервере при работе с сертификатами",
                //            "find_barcode_or_code_in_tovar_new",
                //            numdoc,
                //            MainStaticClass.CashDeskNumber,
                //            "Проверка активации сертификата при продаже");
                //        return;
                //    }

                //    string decrypt_data = CryptorEngine.Decrypt(status, true, key);
                //    if (decrypt_data == "1")
                //    {
                //        await MessageBoxHelper.Show(
                //            "Сертификат уже активирован",
                //            "Проверка сертификата",
                //            MessageBoxButton.OK,
                //            MessageBoxType.Error,
                //            this);
                //        return;
                //    }
                //}

                // ✅ Проверка сертификата через сервер
                if (productData.isCertificate())
                {
                    // 1. Локальная проверка (не продавали ли мы его сегодня на этой кассе)
                    if (!await check_sertificate_for_sales(barcode))
                    {
                        return;
                    }

                    // 2. Серверная проверка
                    bool? isActive = await MainStaticClass.CheckCertificateStatusAsync(barcode, false, this, numdoc);

                    if (isActive == true)
                    {
                        // Сервер ответил, что сертификат УЖЕ АКТИВЕН. Продавать нельзя!
                        await MessageBoxHelper.Show(
                            "Сертификат уже активирован "+barcode,
                            "Проверка сертификата",
                            MessageBoxButton.OK,
                            MessageBoxType.Error,
                            this);
                        return;
                    }

                    if (isActive == null)
                    {
                        // Произошла ошибка связи/сервера. Метод уже показал MessageBox, просто прерываем продажу.
                        return;
                    }

                    // Если isActive == false, значит сертификат не активен. Это нормально, продолжаем продажу!
                }

                // ✅ Проверка: товар уже в чеке (для немаркированных, не-сертификатов, не-весовых)
                ProductItem existingProduct = null;
                if (!productData.IsMarked() && !productData.isCertificate() && !productData.IsFractional())
                {
                    existingProduct = _productsData.FirstOrDefault(p => p.Code == productData.Code);
                }

                if (existingProduct != null)
                {
                    existingProduct.Quantity++;
                    RecalculateProductSums(existingProduct);
                    int productIndex = _productsData.IndexOf(existingProduct);
                    UpdateProductRowInGrid(productIndex);
                    UpdateTotalSum();
                    ShowQuantityEffect(productIndex, true);
                    SelectProductRow(productIndex);
                    //_productsScrollViewer?.Focus();
                    await RestoreFocusToSearchBoxAsync();
                    return;
                }

                // ✅ ИСПРАВЛЕНИЕ: Формируем Mark до создания объекта
                string finalMark = "0";
                if (productData.isCertificate())
                {
                    // Штрихкод сертификата сохраняем ВСЕГДА, независимо от онлайна/офлайна
                    finalMark = barcode;
                }
                else if (!await MainStaticClass.GetOfflineAsync() && productData.IsMarked() &&
                         !string.IsNullOrEmpty(marking_code))
                {
                    // Код маркировки сохраняем ТОЛЬКО если мы НЕ в офлайне и код был введен
                    finalMark = marking_code;
                }

                var productItem = new ProductItem
                {
                    Code = (int)productData.Code,
                    Tovar = productData.GetName(),
                    Quantity = 1,
                    Price = productData.Price,
                    PriceAtDiscount = productData.Price,
                    Sum = 0,
                    SumAtDiscount = 0,
                    Action = 0,
                    Gift = 0,
                    Action2 = 0,
                    Mark = finalMark, // <--- Используем вычисленное значение
                    IsSertificate = productData.isCertificate(),
                    IsFractional = productData.IsFractional(),
                    IsMarked = !await MainStaticClass.GetOfflineAsync() && productData.IsMarked()
                };


                // ✅ Диалог количества для весового товара
                if (productItem.IsFractional)
                {
                    // ✅ ИСПРАВЛЕНИЕ: Если вес уже был получен из штрихкода (23...), используем его!
                    if (ProductFromScales && WeightFromScales > 0)
                    {
                        productItem.Quantity = Convert.ToDecimal(WeightFromScales);
                        Console.WriteLine($"✓ Вес получен из штрихкода: {WeightFromScales}");
                    }
                    else
                    {
                        // Стандартная логика, если штрихкод был обычным (не весовым)
                        double initialQuantity = 0.001; // Значение по умолчанию

                        // === НОВАЯ ЛОГИКА ВЕСОВ ===
                        try
                        {
                            if (await MainStaticClass.GetWeightAutomaticallyAsync() == 1)
                            {
                                var dialogResult = await MessageBoxHelper.Show(
                                    "Ввод веса будет из весов?",
                                    "Источник веса",
                                    MessageBoxButton.YesNo,
                                    MessageBoxType.Question,
                                    this);

                                if (dialogResult == MessageBoxResult.Yes)
                                {
                                    double weightFromScales = await MainStaticClass.GetWeight();

                                    if (weightFromScales > 0)
                                    {
                                        initialQuantity = weightFromScales;
                                        Console.WriteLine($"✓ Получен вес с весов: {initialQuantity}");
                                    }
                                    else
                                    {
                                        await MessageBoxHelper.Show(
                                            "Не удалось получить стабильный вес с весов (вес = 0). Введите вручную.",
                                            "Внимание",
                                            MessageBoxButton.OK,
                                            MessageBoxType.Warning,
                                            this);
                                    }
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"✗ Ошибка при опросе весов: {ex.Message}");
                        }
                        // ==========================

                        double? result = await ShowQuantityDialog(
                            productItem.Tovar,
                            initialQuantity,
                            productItem.IsFractional,
                            0);

                        if (result != null)
                        {
                            productItem.Quantity = Convert.ToDecimal(result);
                        }
                        else
                        {
                            await ShowTovarNotFoundWindow(this);
                            return;
                        }
                    }
                }

                RecalculateProductSums(productItem);
                LastTovar.Text = productData.GetName();
                _productsData.Add(productItem);
                await AddSingleProductToGrid(productItem);
                UpdateTotalSum();
                // ЛОГ 3: Состояние при добавлении нового товара
                LogProductsState($"3. При добавлении товара {barcode}");
                await write_new_document(0, calculation_of_the_sum_of_the_document(), "0", "0", false, "0", "0", "0",
                    "0");
                SelectProductRow(_productsData.Count - 1);
                //await RestoreFocusLinux_productsScrollViewerAsync();
                await RestoreFocusToSearchBoxAsync();
            }
            catch (Exception ex)
            {
                // ✅ Локальный перехват ошибок для async void
                Console.WriteLine($"[find_barcode...] Ошибка: {ex.Message}");
                MainStaticClass.WriteRecordErrorLog(
                    ex,
                    numdoc,
                    MainStaticClass.CashDeskNumber,
                    "Ошибка в find_barcode_or_code_in_tovar_new");

                if (!_isDisposed)
                {
                    await MessageBoxHelper.Show(
                        $"Ошибка добавления товара: {ex.Message}",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxType.Error,
                        this);
                }
            }
        }

        /// <summary>
        /// Надёжно возвращает фокус в поле ввода штрихкода ПОСЛЕ добавления товара.
        /// Ждет, пока Avalonia отрисует новую строку в таблице, и только потом забирает фокус.
        /// </summary>
        //private async Task RestoreFocusToSearchBoxAsync()
        //{
        //    // 1. Пауза, чтобы Avalonia успела создать визуальные элементы новой строки
        //    await Task.Delay(100);

        //    await Dispatcher.UIThread.InvokeAsync(() =>
        //    {
        //        if (_isDisposed || !this.IsVisible || InputSearchProduct == null || PaymentAttempted) return;

        //        try
        //        {
        //            // 2. "Ядерный трюк" для Linux (если он вам нужен был раньше, оставляем)
        //            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        //            {
        //                this.Topmost = true;
        //                Dispatcher.UIThread.Post(() =>
        //                {
        //                    try { this.Topmost = false; }
        //                    catch { }
        //                }, DispatcherPriority.ApplicationIdle);
        //            }

        //            // 3. ЦЕЛЕВОЙ ФОКУС: Возвращаем фокус в поле ввода
        //            InputSearchProduct.Focus();

        //            // 4. КРИТИЧЕСКИ ВАЖНО: Ставим каретку в конец, чтобы следующий штрихкод печатался нормально
        //            InputSearchProduct.CaretIndex = InputSearchProduct.Text?.Length ?? 0;

        //            Console.WriteLine("[Focus] Фокус принудительно возвращен в поле ввода товара");
        //        }
        //        catch (Exception ex)
        //        {
        //            Console.WriteLine($"[Focus] Предупреждение: не удалось вернуть фокус: {ex.Message}");
        //            StopFocusKeeper();
        //        }
        //    }, DispatcherPriority.Render); // Render гарантирует, что это сработает ПОСЛЕ отрисовки таблицы
        //}

        private async Task RestoreFocusToSearchBoxAsync()
        {
            // ✅ Ждем не по таймеру, а пока UI-поток реально освободится и отрисует таблицу
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (_isDisposed || !this.IsVisible || InputSearchProduct == null || PaymentAttempted) return;

                try
                {
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    {
                        this.Topmost = true;
                        Dispatcher.UIThread.Post(() =>
                        {
                            try
                            {
                                this.Topmost = false;
                            }
                            catch
                            {
                            }
                        }, DispatcherPriority.ApplicationIdle);
                    }

                    // Снимаем фокус с таблицы принудительно перед тем как отдать полю
                    this.FocusManager?.ClearFocus();

                    InputSearchProduct.Focus();
                    InputSearchProduct.CaretIndex = InputSearchProduct.Text?.Length ?? 0;

                    Console.WriteLine("[Focus] Фокус возвращен в поле ввода");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Focus] Ошибка: {ex.Message}");
                    StopFocusKeeper();
                }
            }, DispatcherPriority.Render);
        }


        /// <summary>
        /// Надёжно восстанавливает фокус на таблицу товаров (Grid).
        /// Вызывается после добавления товара, чтобы работали +/-.
        /// </summary>
        private async Task RestoreFocusLinux_productsScrollViewerAsync()
        {
            // 1. Пауза, чтобы Linux WM "отпустил" предыдущее окно/диалог
            await Task.Delay(50);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                // Базовая проверка, что окно вообще живо
                if (_isDisposed || !this.IsVisible) return;

                try
                {
                    // 2. Принудительно делаем окно активным
                    this.Activate();
                    this.Focus();

                    // 3. "Ядерный трюк" для Linux
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    {
                        this.Topmost = true;
                        Dispatcher.UIThread.Post(() =>
                            {
                                try
                                {
                                    this.Topmost = false;
                                }
                                catch
                                {
                                    /* Тихо игнорируем, если окно уже умерло */
                                }
                            },
                            DispatcherPriority.ApplicationIdle);
                    }

                    // 4. Устанавливаем фокус ИМЕННО НА ТАБЛИЦУ (ScrollViewer), чтобы работали +/- 
                    if (_productsScrollViewer != null)
                    {
                        _productsScrollViewer.Focus();
                        Console.WriteLine("[Focus] Фокус установлен на таблицу товаров (ScrollViewer)");
                    }
                    else
                    {
                        // Фолбэк, если таблицы нет
                        InputSearchProduct?.Focus();
                    }
                }
                catch (Exception ex)
                {
                    // Тихо перехватываем ошибки X11/D-Bus (Window is destroyed, etc.)
                    // Это нормально при закрытии формы, не нужно крашить или пугать пользователя
                    Console.WriteLine(
                        $"[Focus] Предупреждение: не удалось восстановить фокус (окно закрывается?): {ex.Message}");

                    // На всякий случай останавливаем таймер фокуса, если он пытается дернуть разрушенное окно
                    StopFocusKeeper();
                }
            }, DispatcherPriority.Render);
        }

        private async Task ActivateWindow(Window window)
        {
            if (window == null) return;

            try
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (!window.IsVisible) return;

                    try
                    {
                        // Попытка активировать окно
                        window.Activate();
                        window.Focus();
                    }
                    catch (InvalidOperationException)
                    {
                        // Окно еще не загрузилось или уже разрушается - это штатная ситуация, логировать не обязательно
                        Console.WriteLine(
                            "[Focus] Окно еще не загрузилось или уже разрушается (InvalidOperationException)");
                    }
                    catch (Exception ex)
                    {
                        // Ловим синхронные ошибки X11/DBus при Activate/Focus
                        Console.WriteLine($"[Focus] Ошибка Activate/Focus: {ex.Message}");
                        MainStaticClass.WriteRecordErrorLog(ex, numdoc, MainStaticClass.CashDeskNumber,
                            "ActivateWindow_ActivateError");
                    }

                    // Для Linux - трюк с Topmost
                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    {
                        try
                        {
                            window.Topmost = true;

                            // Сбрасываем Topmost в_idle, чтобы WM успел отработать
                            Dispatcher.UIThread.Post(() =>
                            {
                                try
                                {
                                    window.Topmost = false;
                                }
                                catch (Exception postEx)
                                {
                                    // Игнорируем ошибки сброса, но логируем на всякий случай
                                    Console.WriteLine($"[Focus] Ошибка сброса Topmost: {postEx.Message}");
                                    MainStaticClass.WriteRecordErrorLog(postEx, numdoc, MainStaticClass.CashDeskNumber,
                                        "ActivateWindow_ResetTopmostError");
                                }
                            }, DispatcherPriority.ApplicationIdle);
                        }
                        catch (Exception ex)
                        {
                            // Ловим синхронные ошибки X11/DBus при установке Topmost = true
                            Console.WriteLine($"[Focus] Ошибка установки Topmost: {ex.Message}");
                            MainStaticClass.WriteRecordErrorLog(ex, numdoc, MainStaticClass.CashDeskNumber,
                                "ActivateWindow_SetTopmostError");
                        }
                    }
                }, DispatcherPriority.Render);

                // Дайте оконному менеджеру время отреагировать
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    await Task.Delay(100);
                }
                else
                {
                    await Task.Delay(10);
                }
            }
            catch (Exception ex)
            {
                // Перехватываем фатальные ошибки (например, ObjectDisposedException, если окно убили во время работы метода)
                Console.WriteLine($"[Focus] Критическая ошибка при активации окна: {ex.Message}");
                MainStaticClass.WriteRecordErrorLog(ex, numdoc, MainStaticClass.CashDeskNumber,
                    "ActivateWindow_CriticalError");
            }
        }


        ///// <summary>
        ///// Добавить разделитель групп
        ///// </summary>
        ///// <param name="mark_str"></param>
        ///// <returns></returns>
        private string add_gs1(string mark_str)
        {
            string GS1 = Char.ConvertFromUtf32(29);
            int length = mark_str.Length;

            if (mark_str.Contains(GS1))
            {
                return mark_str;
            }

            switch (length)
            {
                case 30:
                    mark_str = mark_str.Insert(24, GS1);
                    break;

                case 31:
                    mark_str = mark_str.Insert(25, GS1);
                    break;

                case 32:
                    mark_str = mark_str.Insert(26, GS1);
                    break;

                //case 36:
                //    mark_str = mark_str.Insert(30, GS1);
                //    break;

                case 37 when mark_str.Substring(16, 2) == "21":
                    mark_str = mark_str.Insert(31, GS1);
                    break;

                case 40:
                    mark_str = mark_str.Insert(24, GS1);
                    mark_str = mark_str.Insert(31, GS1);
                    break;

                case 41:
                    mark_str = mark_str.Insert(25, GS1);
                    mark_str = mark_str.Insert(36, GS1);
                    break;

                case 76:
                    mark_str = mark_str.Insert(24, GS1);
                    mark_str = mark_str.Insert(31, GS1);
                    break;

                case 83:
                case 115:
                case 127:
                    mark_str = mark_str.Insert(31, GS1);
                    mark_str = mark_str.Insert(38, GS1);
                    break;
            }

            return mark_str;
        }

        // Метод проверки наличия маркировки в чеке
        private bool CheckMarkingExists(string markingCode)
        {
            try
            {
                // Ищем в данных товаров по полю Mark
                return _productsData.Any(p => p.Mark == markingCode);

                // Или более строгая проверка:
                // return _productsData.Any(p => 
                //     !string.IsNullOrEmpty(p.Mark) && 
                //     p.Mark.Trim() == markingCode.Trim());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при проверке маркировки: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"Ошибка при проверке маркировки: {ex.Message}", "Проверка маркировки",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });

                return false;
            }
        }


        private bool CheckCertificateExists(string barcode)
        {
            try
            {
                // Ищем в данных товаров
                var existingCertificate = _productsData.FirstOrDefault(p =>
                    p.Mark == barcode || p.Mark.Contains(barcode));

                if (existingCertificate != null)
                {
                    return true;
                }

                // Также проверяем в Grid (на всякий случай)
                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is TextBlock textBlock &&
                        Grid.GetColumn(textBlock) == 10) // Колонка "Марк" (индекс 10)
                    {
                        if (textBlock.Text == barcode || textBlock.Text.Contains(barcode))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при проверке сертификата: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"Ошибка при проверке сертификата: {ex.Message}",
                        "Проверка сертификата",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
                return false;
            }
        }

        //private void ScrollToProductRow(int gridRowIndex)
        //{
        //    try
        //    {
        //        if (_productsScrollViewer == null)
        //            return;

        //        // Проверяем, это последняя строка?
        //        bool isLastRow = (gridRowIndex == _productsCurrentRow - 1);

        //        if (isLastRow)
        //        {
        //            // Для последней строки - прокрутка до конца
        //            double maxScroll = _productsScrollViewer.Extent.Height - _productsScrollViewer.Viewport.Height;
        //            if (maxScroll > 0)
        //            {
        //                _productsScrollViewer.Offset = new Vector(0, maxScroll);
        //            }
        //        }
        //        else
        //        {
        //            // Для остальных строк - обычный расчет
        //            double rowHeight = 40;
        //            double targetPosition = (gridRowIndex - 1) * rowHeight;
        //            _productsScrollViewer.Offset = new Vector(0, targetPosition);
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Ошибка при прокрутке: {ex.Message}");
        //        Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"Ошибка при прокрутке: {ex.Message}", "Прокрутка",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //    }
        //}

        private void ScrollToProductRow(int gridRowIndex)
        {
            try
            {
                if (_productsScrollViewer == null)
                    return;

                const double rowHeight = 40;

                // Рассчитываем целевую позицию: индекс * высоту строки
                // Для строки 0 = 0px, для строки 1 = 40px и т.д.
                double targetPosition = gridRowIndex * rowHeight;

                // Получаем текущую максимальную прокрутку
                double maxScroll = _productsScrollViewer.Extent.Height - _productsScrollViewer.Viewport.Height;

                // Защита от отрицательных значений и выхода за границы
                if (targetPosition < 0)
                    targetPosition = 0;

                if (targetPosition > maxScroll)
                    targetPosition = maxScroll;

                _productsScrollViewer.Offset = new Vector(0, targetPosition);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при прокрутке: {ex.Message}");

                _ = Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"Ошибка при прокрутке: {ex.Message}",
                        "Прокрутка", MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private async Task AddSingleProductToGrid(ProductItem productItem)
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                try
                {
                    int gridRowIndex = _productsCurrentRow;

                    // ✅ ИСПРАВЛЕНО: Используем Auto вместо фиксированной высоты 40px
                    var rowDef = new RowDefinition(GridLength.Auto);
                    rowDef.MinHeight = 40; // Минимальная высота
                    _productsTableGrid.RowDefinitions.Add(rowDef);

                    var rowElements = CreateRowElements(gridRowIndex, productItem, _productsData.Count - 1);
                    _productsTableGrid.Children.AddRange(rowElements);
                    _productsCurrentRow++;

                    UpdateTotalSum();

                    _ = ScheduleScrollAndFocusAsync(gridRowIndex);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при добавлении строки: {ex.Message}");

                    _ = Dispatcher.UIThread.InvokeAsync(async () =>
                    {
                        await MessageBoxHelper.Show($"Ошибка: {ex.Message}", "Ошибка",
                            MessageBoxButton.OK, MessageBoxType.Error, this);
                    });
                }
            }, DispatcherPriority.Background);
        }

        // Вспомогательный метод для прокрутки и фокуса
        private async Task ScheduleScrollAndFocusAsync(int gridRowIndex)
        {
            try
            {
                // Даем время на Layout Pass (10-50ms достаточно)
                await Task.Delay(10);

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ScrollToProductRow(gridRowIndex);
                    _productsScrollViewer?.Focus();
                }, DispatcherPriority.Render);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при прокрутке/фокусе: {ex.Message}");
            }
        }

        //// Замените ваш AddSingleProductToGrid на этот:
        //private async Task AddSingleProductToGrid(ProductItem productItem)
        //{
        //    await Dispatcher.UIThread.InvokeAsync(() =>
        //    {
        //        int gridRowIndex = _productsCurrentRow;
        //        _productsTableGrid.RowDefinitions.Add(new RowDefinition(40, GridUnitType.Pixel));

        //        var elements = new List<Control>();
        //        var bg = (gridRowIndex % 2 == 0) ? Brushes.White : Brushes.AliceBlue;

        //        // Border
        //        var border = new Border
        //        {
        //            Background = bg,
        //            BorderBrush = Brushes.LightGray,
        //            BorderThickness = new Thickness(0, 0, 0, 1),
        //            Tag = _productsData.Count - 1
        //        };
        //        border.PointerPressed += OnProductRowPointerPressed;
        //        Grid.SetRow(border, gridRowIndex);
        //        Grid.SetColumnSpan(border, 11);
        //        elements.Add(border);

        //        // Ячейки (код, наименование, кол-во, цены, суммы)
        //        var cols = new[] {
        //    (0, productItem.Code.ToString(), HorizontalAlignment.Right, false),
        //    (1, productItem.Tovar, HorizontalAlignment.Left, true),
        //    (2, productItem.Quantity.ToString(), HorizontalAlignment.Right, false),
        //    (3, productItem.Price.ToString("N2"), HorizontalAlignment.Right, false),
        //    (4, productItem.PriceAtDiscount.ToString("N2"), HorizontalAlignment.Right, false),
        //    (5, productItem.Sum.ToString("N2"), HorizontalAlignment.Right, false),
        //    (6, productItem.SumAtDiscount.ToString("N2"), HorizontalAlignment.Right, false),
        //    (7, productItem.Action.ToString(), HorizontalAlignment.Right, false),
        //    (8, productItem.Gift.ToString(), HorizontalAlignment.Right, false),
        //    (9, productItem.Action2.ToString(), HorizontalAlignment.Right, false),
        //    (10, productItem.Mark, HorizontalAlignment.Center, false)
        //};

        //        foreach (var (col, text, align, wrap) in cols)
        //        {
        //            var tb = new TextBlock
        //            {
        //                Text = text,
        //                FontSize = PRODUCT_FONT_SIZE,
        //                Margin = new Thickness(5, 0),
        //                IsHitTestVisible = false,
        //                VerticalAlignment = VerticalAlignment.Center,
        //                HorizontalAlignment = align
        //            };
        //            if (wrap) { tb.TextWrapping = TextWrapping.Wrap; tb.MaxHeight = 50; }
        //            Grid.SetRow(tb, gridRowIndex);
        //            Grid.SetColumn(tb, col);
        //            elements.Add(tb);
        //        }

        //        _productsTableGrid.Children.AddRange(elements);
        //        _productsCurrentRow++;
        //        ScrollToProductRow(gridRowIndex);

        //    }, DispatcherPriority.Background);
        //}



        /// <summary>
        /// Проверка по продаваемому сертификату на 
        /// то что он только сегодня поступил в магазин 
        /// в качестве оплаты 
        /// </summary>
        /// <param name="tovar_code"></param>
        /// <returns></returns>
        private async Task<bool> check_sertificate_for_sales(string barcode)
        {

            bool result = true;
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            NpgsqlParameter parameter = null;
            try
            {
                conn.Open();
                string query = " SELECT checks_header.guid,checks_table.item_marker " +
                               " FROM public.checks_header " +
                               " LEFT JOIN public.checks_table ON checks_header.guid = checks_table.guid " +
                               " WHERE checks_table.item_marker = @barcode AND sum_at_a_discount< 0  " +
                               " AND date_time_start between @date_start AND @date_finish;";

                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                //parameter = new NpgsqlParameter("@date_start", DateTime.Now.Date.ToString("yyyy-MM-dd"));
                parameter = new NpgsqlParameter("@date_start", DateTime.Now.Date);
                command.Parameters.Add(parameter);
                //parameter = new NpgsqlParameter("@date_finish", DateTime.Now.Date.AddDays(1).ToString("yyyy-MM-dd"));
                parameter = new NpgsqlParameter("@date_finish", DateTime.Now.Date.AddDays(1));
                command.Parameters.Add(parameter);
                parameter = new NpgsqlParameter("@barcode", barcode);
                command.Parameters.Add(parameter);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    await MessageBoxHelper.Show(
                        " Вы пытаетесь продать сертификат который был сегодня получен в качестве оплаты на этой кассе. ",
                        " Проверка сертификатов ", MessageBoxButton.OK, MessageBoxType.Error, this);
                    MainStaticClass.write_event_in_log(
                        " Вы пытаетесь продать сертификат который был сегодня получен в качестве оплаты на этой кассе. ",
                        "Документ", numdoc.ToString());
                    result = false;
                }

                conn.Close();
                command.Dispose();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибка при проверке сертификата" + ex.Message, " Проверка сертификатов ",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
                result = false;
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;
        }

        private async Task<bool> ValidateQrCodeAsync(string cleanedCode)
        {
            // ✅ Проверка HTTP в очищенной строке (используем StartsWith)
            if (cleanedCode.Length >= 4 &&
                cleanedCode.StartsWith("HTTP", StringComparison.OrdinalIgnoreCase))
            {
                await MessageBoxHelper.Show("Содержит HTTP", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                return false;
            }

            // ✅ Проверка длины очищенной строки
            if (!qr_code_lenght.Contains(cleanedCode.Length))
            {
                await MessageBoxHelper.Show($"Длина {cleanedCode.Length} недопустима \r\n {cleanedCode}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                return false;
            }

            // ✅ Проверка на кириллицу
            if (System.Text.RegularExpressions.Regex.IsMatch(cleanedCode, "[а-яА-ЯёЁ]"))
            {
                await MessageBoxHelper.Show(
                    "Обнаружены кириллические символы. ПЕРЕКЛЮЧИТЕ ЯЗЫК ВВОДА НА АНГЛИЙСКИЙ И ПОВТОРИТЕ ВВОД КОДА МАРКИРОВКИ ЕЩЕ РАЗ",
                    "Проверка ввода кода маркировки",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);
                return false;
            }

            return true;
        }

        //private string CleanQrCodeString(string input)
        //{
        //    try
        //    {
        //        if (string.IsNullOrEmpty(input))
        //            return input;

        //        string result = input;
        //        int numPos = result.IndexOf("\\");

        //        // Пока находим \u001d - удаляем
        //        while (numPos > 0 && result.Length > numPos + 5)
        //        {
        //            if (result.Substring(numPos + 1, 5) == "u001d")
        //            {
        //                // Удаляем \u001d
        //                result = result.Substring(0, numPos) + result.Substring(numPos + 6);
        //                numPos = result.IndexOf("\\");
        //            }
        //            else
        //            {
        //                break;
        //            }
        //        }

        //        Console.WriteLine($"Очистка QR-кода: '{input}' -> '{result}'");
        //        return result;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Ошибка при очистке QR-кода: {ex.Message}");
        //        Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"Ошибка при очистке QR-кода: {ex.Message}", "CleanQrCodeString",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //        return input; // Возвращаем оригинал при ошибке
        //    }
        //}

        private string CleanQrCodeString(string input)
        {
            try
            {
                if (string.IsNullOrEmpty(input))
                    return input;

                string result = input;

                // 1. Удаляем РЕАЛЬНЫЙ (невидимый) символ GS1 (ASCII код 29 / 0x1D)
                // Именно его присылают некоторые сканеры напрямую из штрихкода
                string gs1Char = char.ConvertFromUtf32(29);
                result = result.Replace(gs1Char, "");

                // 2. Удаляем текстовую строку "\u001d" (на случай других сканеров или терминалов)
                result = result.Replace("\\u001d", "");

                // 3. Удаляем текстовую строку "\x1D" (тоже иногда встречается в логах)
                result = result.Replace("\\x1D", "");

                Console.WriteLine($"Очистка QR-кода: длина {input.Length} -> {result.Length}");

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при очистке QR-кода: {ex.Message}");
                // Возвращаем как есть, чтобы не сломать процесс, но логируем
                return input;
            }
        }

        private void CheckType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                Console.WriteLine($"CheckType_SelectionChanged: SelectedIndex={CheckType.SelectedIndex}");

                if (CheckType == null || NumSales == null)
                {
                    Console.WriteLine("⚠ CheckType или NumSales не инициализированы");
                    return;
                }

                // Если индекс больше 0 (не "Продажа")
                if (CheckType.SelectedIndex > 0)
                {
                    // Делаем CheckType недоступным
                    CheckType.IsEnabled = false;
                    Console.WriteLine("✓ CheckType отключен (IsEnabled = false)");

                    // === ДОБАВИТЬ ЭТО: ОСТАНАВЛИВАЕМ ТАЙМЕР ФОКУСА ===
                    StopFocusKeeper();
                    Console.WriteLine("✓ Таймер фокуса остановлен (режим возврата/коррекции)");

                    if (IsNewCheck)
                    {
                        // Делаем NumSales видимым
                        NumSales.IsVisible = true;
                        Console.WriteLine("✓ NumSales включен (IsVisible = true)");

                        btn_fill_on_sales.IsVisible = true;
                        Console.WriteLine("✓ btn_fill_on_sales включен (IsVisible = true)");
                    }
                }
                else
                {
                    // Если индекс 0 ("Продажа") - возвращаем исходное состояние
                    CheckType.IsEnabled = true;
                    NumSales.IsVisible = false;
                    Console.WriteLine("✓ CheckType включен, NumSales скрыт");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в CheckType_SelectionChanged: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка в CheckType_SelectionChanged: {ex.Message}",
                        "CheckType_SelectionChanged",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        public void OpenCheck(string dateTimeWrite)
        {
            this.date_time_write = dateTimeWrite;
            Console.WriteLine($"Открытие чека: {dateTimeWrite}");

            // Если форма уже создана, загружаем данные из БД
            if (!string.IsNullOrEmpty(dateTimeWrite))
            {
                Dispatcher.UIThread.Post(() =>
                {
                    try
                    {
                        ToOpenTheWrittenDownDocument();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"✗ Ошибка при загрузке данных чека: {ex.Message}");
                        Dispatcher.UIThread.InvokeAsync(async () =>
                        {
                            await MessageBoxHelper.Show($"✗ Ошибка при загрузке данных чека: {ex.Message}", "OpenCheck",
                                MessageBoxButton.OK, MessageBoxType.Error, this);
                        });
                    }
                });
            }
        }

        private void CreateAllGridsProgrammatically()
        {
            try
            {
                Console.WriteLine("=== Создание всех Grid программно ===");

                // 1. Создаем Grid для товаров
                CreateProductsGrid();

                // 2. Создаем Grid для сертификатов
                CreateCertificatesGrid();

                Console.WriteLine("✓ Все Grid созданы программно");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании Grid: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при создании Grid: {ex.Message}",
                        "CreateAllGridsProgrammatically",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        #region Grid товаров

        private void CreateProductsGrid()
        {
            try
            {
                Console.WriteLine("Создание Grid для товаров...");

                // 1. Главный контейнер (2 строки: шапка + данные)
                var mainContainer = new Grid();
                mainContainer.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); // Шапка
                mainContainer.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star))); // Данные

                // 2. Сетка шапки
                _headerGrid = new Grid
                {
                    Background = Brushes.LightBlue,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Top
                };

                // ✅ ЯВНО ДОБАВЛЯЕМ СТРОКУ С ФИКСИРОВАННОЙ ВЫСОТОЙ 35px
                _headerGrid.RowDefinitions.Add(new RowDefinition(35, GridUnitType.Pixel));

                // 3. Сетка данных
                _productsTableGrid = new Grid
                {
                    Background = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                _productsTableGrid.PointerPressed += OnProductsTableGridPointerPressed;

                // 4. Настройка колонок (адаптивная логика по разрешению монитора)
                GridLength[] columnLengths;
                ScrollBarVisibility horizontalScrollMode = ScrollBarVisibility.Disabled;

                // Определяем реальное разрешение текущего монитора
                int monitorWidth = 1920; // Значение по умолчанию
                try
                {
                    var currentScreen = this.Screens.ScreenFromVisual(this);
                    if (currentScreen != null)
                    {
                        monitorWidth = currentScreen.Bounds.Width;
                    }
                }
                catch
                {
                    /* Если не удалось получить, оставляем 1920 */
                }

                // Если ширина монитора 1024 или меньше (охватывает 800x600 и 1024x768) 
                if (monitorWidth < 1024)
                {
                    // Режим для маленьких мониторов: жесткие пиксели + прокрутка
                    columnLengths = new[]
                    {
                        new GridLength(60, GridUnitType.Pixel), // Код
                        new GridLength(200, GridUnitType.Pixel), // Наименование
                        new GridLength(55, GridUnitType.Pixel), // Кол-во
                        new GridLength(90, GridUnitType.Pixel), // Цена
                        new GridLength(90, GridUnitType.Pixel), // Цена со ск.
                        new GridLength(110, GridUnitType.Pixel), // Сумма
                        new GridLength(110, GridUnitType.Pixel), // Сумма со ск.
                        new GridLength(50, GridUnitType.Pixel), // Акция
                        new GridLength(50, GridUnitType.Pixel), // Подарок
                        new GridLength(50, GridUnitType.Pixel), // Акция2
                        new GridLength(70, GridUnitType.Pixel) // Марк
                    };
                    horizontalScrollMode = ScrollBarVisibility.Auto; // Включаем ползунок
                }
                else
                {
                    // Режим для обычных и широких мониторов: растягиваем пропорционально (Star)
                    columnLengths = new[]
                    {
                        new GridLength(1, GridUnitType.Star),
                        new GridLength(4, GridUnitType.Star),
                        new GridLength(1, GridUnitType.Star),
                        new GridLength(1.2, GridUnitType.Star),
                        new GridLength(1.2, GridUnitType.Star),
                        new GridLength(1.2, GridUnitType.Star),
                        new GridLength(1.2, GridUnitType.Star),
                        new GridLength(0.9, GridUnitType.Star),
                        new GridLength(0.9, GridUnitType.Star),
                        new GridLength(0.9, GridUnitType.Star),
                        new GridLength(70, GridUnitType.Pixel)
                    };
                }

                foreach (var length in columnLengths)
                {
                    _headerGrid.ColumnDefinitions.Add(new ColumnDefinition(length));
                    _productsTableGrid.ColumnDefinitions.Add(new ColumnDefinition(length));
                }

                // 5. Создаем заголовки
                var columnHeaders = new[]
                {
                    "Код", "Наименование", "Кол-во", "Цена", "Цена ск.", "Сумма", "Сумма ск.", "Акция", "Подарок",
                    "Акция2", "Марк"
                };

                for (int i = 0; i < columnHeaders.Length; i++)
                {
                    var headerBorder = new Border
                    {
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(0, 0, 1, 2),
                        Background = Brushes.LightBlue,
                        Padding = new Thickness(5, 5, 5, 5),
                        Child = new TextBlock
                        {
                            Text = columnHeaders[i],
                            FontWeight = FontWeight.Bold,
                            FontSize = 12,
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Foreground = Brushes.DarkBlue,
                            TextWrapping = TextWrapping.NoWrap, // Заголовки не переносим
                            TextTrimming = TextTrimming.CharacterEllipsis // Если места мало - троеточие
                        }
                    };

                    Grid.SetColumn(headerBorder, i);
                    Grid.SetRow(headerBorder, 0);
                    _headerGrid.Children.Add(headerBorder);
                }

                Console.WriteLine($"✓ Заголовки созданы: {columnHeaders.Length} колонок");

                // 6. Строка загрузки
                _productsCurrentRow = 0;

                // 7. ScrollViewer
                _productsScrollViewer = new ScrollViewer
                {
                    //HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, // ✅ ИСПРАВЛЕНО: Disabled заставляет Grid сжиматься до ширины окна, включая перенос текста
                    //HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = horizontalScrollMode,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Background = Brushes.White,
                    Focusable = true,
                    IsTabStop = true, // ✅ Для Linux важно
                    Content = _productsTableGrid
                };
                _productsScrollViewer.PointerPressed += OnProductsScrollViewerPointerPressed;

                // 8. Синхронизация прокрутки (для горизонтали больше не нужна, но оставим для вертикали или общего использования)
                _productsScrollViewer.ScrollChanged += OnProductsScrollChanged;

                // 9. Компоновка
                Grid.SetRow(_headerGrid, 0);
                mainContainer.Children.Add(_headerGrid);

                Grid.SetRow(_productsScrollViewer, 1);
                mainContainer.Children.Add(_productsScrollViewer);

                _tabProducts.Content = mainContainer;

                Console.WriteLine(
                    $"✓ Grid для товаров создан (горизонтальная прокрутка отключена для корректного переноса текста)");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании Grid товаров: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при создании Grid товаров: {ex.Message}",
                        "CreateProductsGrid",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });

                // Создаем заглушку при ошибке
                try
                {
                    var errorPanel = new StackPanel
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = "Ошибка загрузки таблицы товаров",
                                Foreground = Brushes.Red,
                                FontWeight = FontWeight.Bold,
                                FontSize = 16,
                                Margin = new Thickness(10)
                            },
                            new TextBlock
                            {
                                Text = ex.Message,
                                Foreground = Brushes.DarkRed,
                                TextWrapping = TextWrapping.Wrap,
                                Margin = new Thickness(10),
                                MaxWidth = 500
                            }
                        }
                    };
                    _tabProducts.Content = errorPanel;
                }
                catch
                {
                    _tabProducts.Content = new Panel();
                }
            }
        }

        private void OnProductsScrollChanged(object? sender, ScrollChangedEventArgs e)
        {
            try
            {
                if (_headerGrid != null && _productsScrollViewer != null)
                {
                    _headerGrid.Margin = new Thickness(-_productsScrollViewer.Offset.X, 0, 0, 0);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при синхронизации прокрутки: {ex.Message}");
            }
        }

        #endregion

        #region Grid сертификатов

        private void CreateCertificatesGrid()
        {
            try
            {
                Console.WriteLine("Создание Grid для сертификатов...");

                // Создаем ScrollViewer
                _certificatesScrollViewer = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Background = Brushes.White,
                    Focusable = true
                };

                // Создаем Grid для таблицы
                _certificatesTableGrid = new Grid
                {
                    Background = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };

                // Определяем колонки Grid (4 колонки)
                var columnWidths = new[] { 100, 400, 100, 100 };
                var columnHeaders = new[] { "Код", "Сертификат", "Номинал", "Штрихкод" };

                foreach (var width in columnWidths)
                {
                    _certificatesTableGrid.ColumnDefinitions.Add(new ColumnDefinition(width, GridUnitType.Pixel));
                }

                // Создаем строку заголовков (строка 0)
                _certificatesTableGrid.RowDefinitions.Add(new RowDefinition(35, GridUnitType.Pixel));
                CreateHeaderRow(_certificatesTableGrid, columnHeaders, Brushes.LightBlue);

                // Добавляем тестовые данные
                AddCertificatesGridRows(_certificatesTableGrid, ref _certificatesCurrentRow, _certificatesData);

                // Добавляем Grid в ScrollViewer
                _certificatesScrollViewer.Content = _certificatesTableGrid;

                // Устанавливаем ScrollViewer как содержимое TabItem
                _tabCertificates.Content = _certificatesScrollViewer;

                Console.WriteLine($"✓ Grid для сертификатов создан. Записей: {_certificatesData.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании Grid сертификатов: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при создании Grid сертификатов: {ex.Message}",
                        "CreateCertificatesGrid",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        #endregion

        #region Общие методы для всех Grid

        // Универсальный метод для создания заголовков
        private void CreateHeaderRow(Grid grid, string[] headers, IBrush headerBackground)
        {
            try
            {
                for (int i = 0; i < headers.Length; i++)
                {
                    var headerBorder = new Border
                    {
                        BorderBrush = Brushes.Gray,
                        BorderThickness = new Thickness(0, 0, 1, 2),
                        Background = headerBackground,
                        Child = new TextBlock
                        {
                            Text = headers[i],
                            FontWeight = FontWeight.Bold,
                            FontSize = 16,
                            Margin = new Thickness(5, 0),
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Foreground = Brushes.DarkBlue
                        }
                    };

                    Grid.SetColumn(headerBorder, i);
                    Grid.SetRow(headerBorder, 0);
                    grid.Children.Add(headerBorder);
                }

                Console.WriteLine($"✓ Заголовки созданы: {headers.Length} колонок");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при создании заголовков: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при создании заголовков: {ex.Message}", "CreateHeaderRow",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        //private void AddProductsGridRows(Grid grid, ref int currentRow, List<ProductItem> data)
        //{
        //    try
        //    {
        //        Console.WriteLine($"Добавление данных в Grid товаров: {data.Count} записей");

        //        for (int rowIndex = 0; rowIndex < data.Count; rowIndex++)
        //        {
        //            var product = data[rowIndex];
        //            var gridRowIndex = currentRow;

        //            // Увеличиваем высоту строки для переноса текста, но не слишком много
        //            int rowHeight = 40;
        //            grid.RowDefinitions.Add(new RowDefinition(rowHeight, GridUnitType.Pixel));

        //            var rowBackground = (currentRow % 2 == 0) ? Brushes.White : Brushes.AliceBlue;

        //            var rowBorder = new Border
        //            {
        //                BorderBrush = Brushes.LightGray,
        //                BorderThickness = new Thickness(0, 0, 0, 1),
        //                Background = rowBackground,
        //                Tag = rowIndex // Сохраняем индекс данных для выделения
        //            };

        //            // Подписываемся на события клика
        //            rowBorder.PointerPressed += OnProductRowPointerPressed;

        //            // ИЗМЕНЕНИЕ: Устанавливаем Span на 11 колонок вместо 10
        //            Grid.SetColumnSpan(rowBorder, 11);
        //            Grid.SetRow(rowBorder, gridRowIndex);
        //            grid.Children.Add(rowBorder);

        //            // Добавляем ячейки с данными
        //            AddCell(grid, 0, gridRowIndex, product.Code.ToString(), HorizontalAlignment.Right);

        //            // Колонка с наименованием товара - с переносом
        //            AddCellWithWrap(grid, 1, gridRowIndex, product.Tovar, HorizontalAlignment.Left);

        //            // Остальные колонки без переноса
        //            AddCell(grid, 2, gridRowIndex, product.Quantity.ToString(), HorizontalAlignment.Right);
        //            AddCell(grid, 3, gridRowIndex, product.Price.ToString("N2"), HorizontalAlignment.Right);
        //            AddCell(grid, 4, gridRowIndex, product.PriceAtDiscount.ToString("N2"), HorizontalAlignment.Right);
        //            AddCell(grid, 5, gridRowIndex, product.Sum.ToString("N2"), HorizontalAlignment.Right);
        //            AddCell(grid, 6, gridRowIndex, product.SumAtDiscount.ToString("N2"), HorizontalAlignment.Right);
        //            AddCell(grid, 7, gridRowIndex, product.Action.ToString(), HorizontalAlignment.Right);
        //            AddCell(grid, 8, gridRowIndex, product.Gift.ToString(), HorizontalAlignment.Right);
        //            AddCell(grid, 9, gridRowIndex, product.Action2.ToString(), HorizontalAlignment.Right);                    
        //            AddCell(grid, 10, gridRowIndex, product.Mark, HorizontalAlignment.Center); // Пока пустая строка

        //            currentRow++;
        //        }

        //        Console.WriteLine($"✓ Добавлено {data.Count} записей в Grid товаров");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"✗ Ошибка при добавлении данных в Grid товаров: {ex.Message}");
        //        Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"✗ Ошибка при добавлении данных в Grid товаров: {ex.Message}", "AddProductsGridRows",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //    }
        //}

        private void AddProductsGridRows(Grid grid, ref int currentRow, List<ProductItem> data)
        {
            try
            {
                Console.WriteLine($"Добавление данных в Grid товаров: {data.Count} записей (пакетный режим)");

                // Создаем список для ВСЕХ элементов сразу
                var allElements = new List<Control>();

                for (int rowIndex = 0; rowIndex < data.Count; rowIndex++)
                {
                    var product = data[rowIndex];
                    int gridRowIndex = currentRow + rowIndex;

                    // Добавляем RowDefinition
                    //grid.RowDefinitions.Add(new RowDefinition(40, GridUnitType.Pixel));

                    // ✅ ИСПРАВЛЕНО: Высота строки Auto, чтобы перенос текста увеличивал строку, а не обрезал её
                    var rowDef = new RowDefinition(GridLength.Auto);
                    rowDef.MinHeight = 40; // Минимальная высота строки
                    grid.RowDefinitions.Add(rowDef);

                    // СОЗДАЕМ ВСЕ ЭЛЕМЕНТЫ СТРОКИ И ДОБАВЛЯЕМ В ОБЩИЙ СПИСОК
                    allElements.AddRange(CreateRowElements(gridRowIndex, product, rowIndex));
                }

                // Добавляем ВСЕ элементы одной операцией
                grid.Children.AddRange(allElements);

                // Обновляем текущий счетчик строк
                currentRow += data.Count;

                Console.WriteLine($"✓ Добавлено {data.Count} записей пакетным методом");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении данных в Grid товаров: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при добавлении данных в Grid товаров: {ex.Message}",
                        "AddProductsGridRows", MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Новый метод для создания всех элементов одной строки
        private List<Control> CreateRowElements(int gridRowIndex, ProductItem product, int dataIndex)
        {
            var rowElements = new List<Control>();

            // 1. Строка-контейнер (Border)
            var rowBorder = new Border
            {
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Background = (gridRowIndex % 2 == 0) ? Brushes.White : Brushes.AliceBlue,
                Tag = dataIndex // Индекс данных для выделения
            };
            rowBorder.PointerPressed += OnProductRowPointerPressed;
            Grid.SetColumnSpan(rowBorder, 11);
            Grid.SetRow(rowBorder, gridRowIndex);
            rowElements.Add(rowBorder);

            // 2. Ячейки с данными
            rowElements.Add(CreateCell(0, gridRowIndex, product.Code.ToString(), HorizontalAlignment.Right));
            rowElements.Add(CreateCellWithWrap(1, gridRowIndex, product.Tovar, HorizontalAlignment.Left));
            //rowElements.Add(CreateCell(2, gridRowIndex, product.Quantity.ToString(), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(2, gridRowIndex,
                product.IsFractional ? product.Quantity.ToString("F3") : product.Quantity.ToString(),
                HorizontalAlignment.Right));
            rowElements.Add(CreateCell(3, gridRowIndex, product.Price.ToString("N2"), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(4, gridRowIndex, product.PriceAtDiscount.ToString("N2"),
                HorizontalAlignment.Right));
            rowElements.Add(CreateCell(5, gridRowIndex, product.Sum.ToString("N2"), HorizontalAlignment.Right));
            rowElements.Add(
                CreateCell(6, gridRowIndex, product.SumAtDiscount.ToString("N2"), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(7, gridRowIndex, product.Action.ToString(), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(8, gridRowIndex, product.Gift.ToString(), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(9, gridRowIndex, product.Action2.ToString(), HorizontalAlignment.Right));
            rowElements.Add(CreateCell(10, gridRowIndex, product.Mark, HorizontalAlignment.Center));

            return rowElements;
        }

        // Вспомогательные методы создания ячеек (оставляем как есть)
        private Control CreateCell(int column, int row, string text, HorizontalAlignment alignment)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                Margin = new Thickness(5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = alignment,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = PRODUCT_FONT_SIZE,
                IsHitTestVisible = false
            };

            Grid.SetColumn(textBlock, column);
            Grid.SetRow(textBlock, row);
            return textBlock;
        }

        private Control CreateCellWithWrap(int column, int row, string text, HorizontalAlignment alignment)
        {
            var textBlock = new TextBlock
            {
                Text = text?.Trim() ?? string.Empty,
                Margin = new Thickness(5, 2, 5, 2),
                VerticalAlignment = VerticalAlignment.Top, // ✅ Выравнивание по верху, так как высота строки может расти
                HorizontalAlignment = alignment,
                TextWrapping = TextWrapping.Wrap, // Перенос включен
                FontSize = PRODUCT_FONT_SIZE,
                // MaxHeight = 50, // ✅ УБИРАЕМ обрезку
                IsHitTestVisible = false
            };

            Grid.SetColumn(textBlock, column);
            Grid.SetRow(textBlock, row);
            return textBlock;
        }

        // Универсальный метод для добавления ячейки (с гарантиями стиля)
        private void AddCell(Grid grid, int column, int row, string text,
            HorizontalAlignment alignment = HorizontalAlignment.Left)
        {
            var textBlock = new TextBlock
            {
                Text = text,
                Margin = new Thickness(5, 0),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = alignment,
                TextWrapping = TextWrapping.NoWrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = PRODUCT_FONT_SIZE,
                FontWeight = FontWeight.Normal, // Явно указываем обычный вес
                Foreground = Brushes.Black, // Явно указываем цвет
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            };

            Grid.SetColumn(textBlock, column);
            Grid.SetRow(textBlock, row);
            grid.Children.Add(textBlock);
        }

        // Отдельный метод для ячеек с переносом текста (с гарантиями стиля)
        private void AddCellWithWrap(Grid grid, int column, int row, string text,
            HorizontalAlignment alignment = HorizontalAlignment.Left)
        {
            string cleanText = text?.Trim() ?? string.Empty;

            var textBlock = new TextBlock
            {
                Text = cleanText,
                Margin = new Thickness(5, 2, 5, 2),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = alignment,
                TextWrapping = TextWrapping.Wrap,
                FontSize = PRODUCT_FONT_SIZE,
                FontWeight = FontWeight.Normal, // Явно указываем обычный вес
                Foreground = Brushes.Black, // Явно указываем цвет
                Background = Brushes.Transparent,
                MaxHeight = 50,
                IsHitTestVisible = false
            };

            Grid.SetColumn(textBlock, column);
            Grid.SetRow(textBlock, row);
            grid.Children.Add(textBlock);
        }

        // Метод для добавления строк в Grid сертификатов
        private void AddCertificatesGridRows(Grid grid, ref int currentRow, List<CertificateItem> data)
        {
            try
            {
                Console.WriteLine($"Добавление данных в Grid сертификатов: {data.Count} записей");

                foreach (var item in data)
                {
                    grid.RowDefinitions.Add(new RowDefinition(30, GridUnitType.Pixel));

                    var rowBackground = (currentRow % 2 == 0) ? Brushes.White : Brushes.Honeydew;

                    var rowBorder = new Border
                    {
                        BorderBrush = Brushes.LightGray,
                        BorderThickness = new Thickness(0, 0, 0, 1),
                        Background = rowBackground
                    };

                    Grid.SetColumnSpan(rowBorder, 4);
                    Grid.SetRow(rowBorder, currentRow);
                    grid.Children.Add(rowBorder);

                    // Добавляем ячейки с данными
                    AddCell(grid, 0, currentRow, item.Code, HorizontalAlignment.Left);
                    AddCell(grid, 1, currentRow, item.Certificate, HorizontalAlignment.Left);
                    AddCell(grid, 2, currentRow, item.Nominal.ToString("N2"), HorizontalAlignment.Right);
                    AddCell(grid, 3, currentRow, item.Barcode, HorizontalAlignment.Left);

                    currentRow++;
                }

                Console.WriteLine($"✓ Добавлено {data.Count} записей в Grid сертификатов");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при добавлении данных в Grid сертификатов: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при добавлении данных в Grid сертификатов: {ex.Message}",
                        "AddCertificatesGridRows",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        #endregion

        #region Обработчики событий и выделение для Grid товаров

        // Метод для выделения строки в Grid товаров
        //private void SelectProductRow(int rowIndex)
        //{
        //    try
        //    {
        //        if (rowIndex < 0 || rowIndex >= _productsData.Count)
        //        {
        //            ClearProductSelection();
        //            return;
        //        }

        //        // Снимаем предыдущее выделение
        //        ClearProductSelection();

        //        // Устанавливаем новое выделение
        //        _selectedProductRowIndex = rowIndex;

        //        // Находим Border строки (Grid.Row = rowIndex + 1, так как строка 0 - заголовки)
        //        int gridRowIndex = rowIndex + 1;

        //        foreach (Control child in _productsTableGrid.Children)
        //        {
        //            if (child is Border border && Grid.GetRow(border) == gridRowIndex)
        //            {
        //                // Меняем стиль выделенной строки
        //                border.Background = PRODUCT_SELECTED_BACKGROUND;
        //                border.BorderBrush = PRODUCT_SELECTED_BORDER;
        //                border.BorderThickness = new Thickness(2);

        //                _selectedProductRowBorder = border;
        //                break;
        //            }
        //        }

        //        Console.WriteLine($"✓ Выделена строка товаров {rowIndex}");
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"✗ Ошибка при выделении строки товаров: {ex.Message}");
        //    }
        //}

        private void SelectProductRow(int dataIndex)
        {
            try
            {
                if (dataIndex < 0 || dataIndex >= _productsData.Count)
                {
                    ClearProductSelection();
                    return;
                }

                // Снимаем предыдущее выделение
                ClearProductSelection();

                // Устанавливаем новое выделение
                _selectedProductRowIndex = dataIndex;

                // Находим Border строки (Grid.Row = dataIndex + 1, так как строка 0 - заголовки)
                int gridRowIndex = dataIndex;

                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is Border border && Grid.GetRow(border) == gridRowIndex)
                    {
                        // Меняем стиль выделенной строки
                        border.Background = PRODUCT_SELECTED_BACKGROUND;
                        border.BorderBrush = PRODUCT_SELECTED_BORDER;
                        border.BorderThickness = new Thickness(2);

                        _selectedProductRowBorder = border;
                        break;
                    }
                }

                // ПРОКРУЧИВАЕМ К ВЫДЕЛЕННОЙ СТРОКЕ
                ScrollToSelectedRow(gridRowIndex);

                // УСТАНАВЛИВАЕМ ФОКУС НА SCROLLVIEWER
                Dispatcher.UIThread.InvokeAsync(() => { _productsScrollViewer?.Focus(); },
                    DispatcherPriority.Background);

                Console.WriteLine($"✓ Выделена строка товаров {dataIndex}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при выделении строки товаров: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при выделении строки товаров: {ex.Message}",
                        "SelectProductRow",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private void ScrollToSelectedRow(int gridRowIndex)
        {
            try
            {
                if (_productsScrollViewer == null) return;

                const double rowHeight = 40;

                // Рассчитываем позицию: индекс * высоту (0-я строка теперь вверху)
                double targetPosition = gridRowIndex * rowHeight;

                double maxScroll = Math.Max(0,
                    _productsScrollViewer.Extent.Height - _productsScrollViewer.Viewport.Height);

                if (targetPosition > maxScroll) targetPosition = maxScroll;
                if (targetPosition < 0) targetPosition = 0;

                // Логика видимости (упрощенная)
                double viewportTop = _productsScrollViewer.Offset.Y;
                double viewportBottom = viewportTop + _productsScrollViewer.Viewport.Height;
                bool isVisible = (targetPosition >= viewportTop) && (targetPosition + rowHeight <= viewportBottom);

                if (!isVisible)
                {
                    _productsScrollViewer.Offset = new Vector(0, targetPosition);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при прокрутке: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при прокрутке: {ex.Message}", "ScrollToSelectedRow",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для снятия выделения
        private void ClearProductSelection()
        {
            try
            {
                if (_selectedProductRowBorder != null)
                {
                    // Восстанавливаем оригинальный стиль строки
                    int dataRowIndex = _selectedProductRowIndex;
                    var originalBackground = (dataRowIndex % 2 == 0) ? Brushes.White : Brushes.AliceBlue;

                    _selectedProductRowBorder.Background = originalBackground;
                    _selectedProductRowBorder.BorderBrush = Brushes.LightGray;
                    _selectedProductRowBorder.BorderThickness = new Thickness(0, 0, 0, 1);

                    _selectedProductRowBorder = null;
                }

                _selectedProductRowIndex = -1;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при снятии выделения товаров: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при снятии выделения товаров: {ex.Message}",
                        "ClearProductSelection",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Обработчик клика по строке товаров
        private void OnProductRowPointerPressed(object sender, PointerPressedEventArgs e)
        {
            try
            {
                if (sender is Border border && border.Tag is int dataRowIndex)
                {
                    SelectProductRow(dataRowIndex);
                    e.Handled = true;

                    // Устанавливаем фокус на ScrollViewer для обработки клавиатуры
                    _productsScrollViewer?.Focus();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка в обработчике клика строки товаров: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка в обработчике клика строки товаров: {ex.Message}",
                        "OnProductRowPointerPressed",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Обработчик клика по таблице товаров
        private void OnProductsTableGridPointerPressed(object sender, PointerPressedEventArgs e)
        {
            // Если кликнули не по строке, НЕ снимаем выделение
            var source = e.Source as Control;
            if (source is Border border && border.Tag is int)
            {
                // Это строка, обработка будет в OnProductRowPointerPressed
                return;
            }

            e.Handled = true;
        }

        // Обработчик клика по ScrollViewer товаров
        private void OnProductsScrollViewerPointerPressed(object sender, PointerPressedEventArgs e)
        {
            // Устанавливаем фокус на ScrollViewer
            _productsScrollViewer?.Focus();
        }

        // Проверка, имеет ли дочерний элемент фокус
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

        #region Обработка клавиатуры и управление количеством товаров

        //// Глобальная обработка клавиатуры для товаров
        //private void OnGlobalKeyDownForProducts(object sender, KeyEventArgs e)
        //{
        //    // Проверяем, есть ли фокус в таблице товаров
        //    bool isProductsTableFocused = _productsScrollViewer?.IsFocused == true ||
        //                                 _productsTableGrid?.IsFocused == true ||
        //                                 IsChildFocused(_productsScrollViewer);

        //    if (!isProductsTableFocused) return;

        //    // Проверяем режим документа
        //    bool isReadOnlyMode = !IsNewCheck; // Документ не новый = режим чтения

        //    switch (e.Key)
        //    {
        //        // ВСЕ КЛАВИШИ НАВИГАЦИИ - РАБОТАЮТ В ЛЮБОМ РЕЖИМЕ
        //        case Key.Up:
        //            MoveProductSelectionUp();
        //            e.Handled = true;
        //            break;

        //        case Key.Down:
        //            MoveProductSelectionDown();
        //            e.Handled = true;
        //            break;

        //        case Key.Home:
        //            if (_productsData.Count > 0)
        //            {
        //                MoveProductSelectionHome();
        //                e.Handled = true;
        //            }
        //            break;

        //        case Key.End:
        //            if (_productsData.Count > 0)
        //            {
        //                MoveProductSelectionEnd();
        //                e.Handled = true;
        //            }
        //            break;

        //        // КЛАВИШИ РЕДАКТИРОВАНИЯ - РАБОТАЮТ ТОЛЬКО В РЕЖИМЕ РЕДАКТИРОВАНИЯ
        //        case Key.Add:
        //        case Key.OemPlus:
        //        case Key.Subtract:
        //        case Key.OemMinus:
        //        case Key.Delete:
        //        case Key.Enter:
        //            if (isReadOnlyMode)
        //            {
        //                // В режиме чтения показываем сообщение
        //                Console.WriteLine("⚠ Режим просмотра: редактирование запрещено");
        //                e.Handled = true;

        //                // Можно добавить звуковой сигнал или визуальную подсказку
        //                if (_selectedProductRowBorder != null)
        //                {
        //                    FlashBorderTemporarily(_selectedProductRowBorder, Colors.OrangeRed);
        //                }
        //            }
        //            // Если не режим чтения, то обработка продолжится ниже
        //            // (у вас уже есть обработчики для этих клавиш)
        //            break;
        //    }
        //}
        // В методе OnGlobalKeyDownForProducts добавьте:
        private async void OnGlobalKeyDownForProducts(object sender, KeyEventArgs e)
        {
            // Проверяем, есть ли фокус в таблице товаров
            bool isProductsTableFocused = _productsScrollViewer?.IsFocused == true ||
                                          _productsTableGrid?.IsFocused == true ||
                                          IsChildFocused(_productsScrollViewer);

            if (!isProductsTableFocused) return;

            // Проверяем режим документа
            bool isReadOnlyMode = !IsNewCheck; // Документ не новый = режим чтения

            switch (e.Key)
            {
                // КЛАВИШИ НАВИГАЦИИ
                case Key.Up:
                    MoveProductSelectionUp();
                    e.Handled = true;
                    break;

                case Key.Down:
                    MoveProductSelectionDown();
                    e.Handled = true;
                    break;

                // ДОБАВЬТЕ ЭТИ КЛАВИШИ:
                case Key.Add:
                case Key.OemPlus:
                    if (IsNewCheck)
                        if (!isReadOnlyMode && _selectedProductRowIndex >= 0)
                        {
                            // ✅ ЗАЩИТА: Блокировка после попытки оплаты
                            if (await IsPaymentLockedAsync())
                            {
                                e.Handled = true;
                                break;
                            }

                            IncreaseProductQuantity(_selectedProductRowIndex);
                            e.Handled = true;
                        }

                    break;

                case Key.Subtract:
                case Key.OemMinus:
                    if (!isReadOnlyMode && _selectedProductRowIndex >= 0)
                    {
                        // ✅ ЗАЩИТА: Блокировка после попытки оплаты
                        if (await IsPaymentLockedAsync())
                        {
                            e.Handled = true;
                            break;
                        }

                        DecreaseProductQuantity(_selectedProductRowIndex);
                        e.Handled = true;
                    }

                    break;

                case Key.Delete:
                    if (!isReadOnlyMode && _selectedProductRowIndex >= 0)
                    {
                        // ✅ ЗАЩИТА: Блокировка после попытки оплаты
                        if (await IsPaymentLockedAsync())
                        {
                            e.Handled = true;
                            break;
                        }

                        DeleteSelectedProduct();
                        e.Handled = true;
                    }

                    break;

                case Key.Enter:
                    // 1. Защита от двойного нажатия (если уже открыт диалог, игнорируем Enter)
                    if (IsShowingModal)
                    {
                        e.Handled = true;
                        break;
                    }

                    // ✅ ЗАЩИТА: Блокировка после попытки оплаты
                    if (await IsPaymentLockedAsync())
                    {
                        e.Handled = true;
                        break;
                    }

                    if (!isReadOnlyMode && _selectedProductRowIndex >= 0)
                    {
                        IsShowingModal = true; // Блокируем повторный вход
                        bool needToWriteDoc = false; // Флаг: нужно ли перезаписывать документ
                        bool cancelEdit = false; // Флаг: отменил ли пользователь действие

                        try
                        {
                            if (CheckType.SelectedIndex == 0) // Продажа
                            {
                                var product = _productsData[_selectedProductRowIndex];

                                if (product.IsMarked)
                                {
                                    await MessageBoxHelper.Show(
                                        "Нельзя изменить количество маркированного товара.\nКаждая единица маркировки должна быть продана отдельной строкой.",
                                        "Проверка ввода",
                                        MessageBoxButton.OK,
                                        MessageBoxType.Warning,
                                        this);
                                }
                                else
                                {
                                    // Останавливаем фокус-кипер перед показом любого диалога
                                    StopFocusKeeper();

                                    // 1. Показываем диалог ввода количества
                                    double? result = await ShowQuantityDialog(product.Tovar,
                                        Convert.ToDouble(product.Quantity), product.IsFractional,
                                        _selectedProductRowIndex);

                                    if (result.HasValue)
                                    {
                                        double newQuantity = result.Value;
                                        double oldQuantity = Convert.ToDouble(product.Quantity);

                                        // ★★★ ЗАЩИТА: Количество всегда должно быть > 0 ★★★
                                        if (newQuantity <= 0)
                                        {
                                            await MessageBoxHelper.Show(
                                                "Количество товара не может быть равно нулю или быть отрицательным!",
                                                "Проверка ввода",
                                                MessageBoxButton.OK,
                                                MessageBoxType.Error,
                                                this);
                                            cancelEdit = true;
                                        }
                                        else if (product.IsFractional && newQuantity < 0.001)
                                        {
                                            await MessageBoxHelper.Show(
                                                "Вес товара не может быть меньше 0.001 кг!",
                                                "Проверка ввода",
                                                MessageBoxButton.OK,
                                                MessageBoxType.Error,
                                                this);
                                            cancelEdit = true;
                                        }

                                        // ═══════════════════════════════════════════════════
                                        // 2. Проверяем: ввели ли число МЕНЬШЕ текущего?
                                        // ═══════════════════════════════════════════════════
                                        if (!cancelEdit && newQuantity < oldQuantity)
                                        {
                                            if (product.IsFractional)
                                            {
                                                await MessageBox.Show("В весовом товаре нельзя уменьшать количество",
                                                    "Проверка ввода", MessageBoxButton.OK, MessageBoxType.Error, this);
                                                cancelEdit = true;
                                            }
                                            else
                                            {
                                                // ★★★ ДОБАВЛЕНА АВТОРИЗАЦИЯ ПРИ УМЕНЬШЕНИИ ★★★
                                                if (MainStaticClass.Code_right_of_user != 1)
                                                {
                                                    // Сбрасываем перед диалогом
                                                    enable_delete = false;

                                                    var interfaceSwitching = new Interface_switching();
                                                    interfaceSwitching.caller_type = 3;
                                                    interfaceSwitching.cc = this;
                                                    interfaceSwitching.not_change_Cash_Operator = true;

                                                    await interfaceSwitching.ShowDialog<bool?>(this);

                                                    if (!enable_delete)
                                                    {
                                                        Console.WriteLine(
                                                            "⚠ Уменьшение через Enter: авторизация отклонена");
                                                        await MessageBoxHelper.Show(
                                                            "Вам запрещено уменьшать количество",
                                                            "Права доступа",
                                                            MessageBoxButton.OK,
                                                            MessageBoxType.Warning, this);
                                                        cancelEdit = true;
                                                    }
                                                    else
                                                    {
                                                        Console.WriteLine(
                                                            "✓ Уменьшение через Enter: пароль подтверждён");
                                                    }
                                                }

                                                // Если авторизация пройдена (или пользователь админ) — запрашиваем причину
                                                if (!cancelEdit)
                                                {
                                                    var reasonsDialog = new ReasonsDeletionCheck();
                                                    reasonsDialog.Title = "Уменьшение количества";

                                                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                                                    {
                                                        await Task.Delay(50);
                                                    }

                                                    var dialogResult = await reasonsDialog.ShowDialog<bool?>(this);

                                                    if (dialogResult != true ||
                                                        string.IsNullOrEmpty(reasonsDialog.Reason))
                                                    {
                                                        Console.WriteLine(
                                                            "⚠ Уменьшение количества отменено пользователем (не указана причина)");
                                                        cancelEdit = true;
                                                    }
                                                    else
                                                    {
                                                        double delta = oldQuantity - newQuantity;
                                                        await InsertIncidentRecordAsync(
                                                            product.Code.ToString(),
                                                            delta.ToString("F2"),
                                                            "1",
                                                            reasonsDialog.Reason
                                                        );
                                                    }
                                                }
                                            }
                                        }

                                        // 3. Если все ок (или количество увеличилось) — применяем изменения
                                        if (!cancelEdit)
                                        {
                                            product.Quantity = Convert.ToDecimal(newQuantity);
                                            RecalculateProductSums(product);
                                            UpdateProductRowInGrid(_selectedProductRowIndex);
                                            UpdateTotalSum();
                                            needToWriteDoc = true;
                                        }
                                    }
                                }
                            }
                            // else if (CheckType.SelectedIndex != 0)
                            // {
                            //     await MessageBoxHelper.Show("Диалог ввода количества доступен только при продаже", "Проверки ввода", this);
                            // }
                            // ✅ ИСПРАВЛЕНИЕ: Разрешить Enter для возвратов (для немаркированных товаров)
                            else if (CheckType.SelectedIndex == 1) // Возврат
                            {
                                var product = _productsData[_selectedProductRowIndex];

                                if (product.IsMarked)
                                {
                                    await MessageBoxHelper.Show(
                                        "Нельзя изменить количество маркированного товара.\nКаждая единица маркировки должна быть возвращена отдельной строкой.",
                                        "Проверка ввода",
                                        MessageBoxButton.OK,
                                        MessageBoxType.Warning,
                                        this);
                                }
                                else
                                {
                                    StopFocusKeeper();

                                    double? result = await ShowQuantityDialog(
                                        product.Tovar,
                                        Convert.ToDouble(product.Quantity),
                                        product.IsFractional,
                                        _selectedProductRowIndex);

                                    if (result.HasValue)
                                    {
                                        // Округляем с учётом типа товара: 3 знака для весового, 0 для штучного
                                        int decimals = product.IsFractional ? 3 : 0;
                                        decimal newQuantityDecimal = Math.Round(
                                            Convert.ToDecimal(result.Value),
                                            decimals,
                                            MidpointRounding.AwayFromZero);

                                        decimal minimum = product.IsFractional ? 0.001m : 1m;
                                        if (newQuantityDecimal < minimum)
                                        {
                                            string unit = product.IsFractional ? "кг" : "шт.";
                                            await MessageBoxHelper.Show(
                                                $"Количество не может быть меньше {minimum} {unit}",
                                                "Проверка ввода",
                                                MessageBoxButton.OK,
                                                MessageBoxType.Error,
                                                this);
                                        }
                                        else if (product.MaxQuantity > 0 && newQuantityDecimal > product.MaxQuantity)
                                        {
                                            string format = product.IsFractional ? "F3" : "F0";
                                            string unit = product.IsFractional ? "кг" : "шт.";
                                            await MessageBoxHelper.Show(
                                                $"Нельзя вернуть больше {product.MaxQuantity.ToString(format)} {unit}",
                                                "Проверка ввода",
                                                MessageBoxButton.OK,
                                                MessageBoxType.Error,
                                                this);
                                        }
                                        else
                                        {
                                            product.Quantity =
                                                newQuantityDecimal; // ← Теперь decimal с правильным округлением
                                            RecalculateProductSums(product);
                                            UpdateProductRowInGrid(_selectedProductRowIndex);
                                            UpdateTotalSum();

                                            try
                                            {
                                                await write_new_document(0,
                                                    calculation_of_the_sum_of_the_document(),
                                                    "0", "0", false, "0", "0", "0", "0");
                                            }
                                            catch (Exception ex)
                                            {
                                                Console.Error.WriteLine($"Ошибка записи документа: {ex.Message}");
                                            }
                                        }
                                    }
                                }
                            }

                            // 4. Выносим запись в БД из глубокой вложенности
                            if (needToWriteDoc)
                            {
                                try
                                {
                                    await write_new_document(0, calculation_of_the_sum_of_the_document(), "0", "0",
                                        false, "0", "0", "0", "0");
                                }
                                catch (Exception ex)
                                {
                                    Console.Error.WriteLine($"Ошибка записи документа: {ex.Message}");
                                    await MessageBoxHelper.Show($"Ошибка при сохранении документа:\n{ex.Message}",
                                        "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error, this);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber,
                                "EnterKey_QuantityEdit");
                        }
                        finally
                        {
                            // 5. ГАРАНТИРОВАННОЕ восстановление состояния
                            if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0 && closing)
                            {
                                StartFocusKeeper();
                            }

                            IsShowingModal = false;
                        }

                        e.Handled = true;
                    }

                    break;

                case Key.Home:
                    if (_productsData.Count > 0)
                    {
                        MoveProductSelectionHome();
                        e.Handled = true;
                    }

                    break;

                case Key.End:
                    if (_productsData.Count > 0)
                    {
                        MoveProductSelectionEnd();
                        e.Handled = true;
                    }

                    break;
            }
        }

        public class Suggestion
        {
            public string value { get; set; }
            public string unrestricted_value { get; set; }
        }

        public class Answer
        {
            public List<Suggestion> suggestions { get; set; }
        }

        private async void btn_get_name_Click(object sender, EventArgs e)
        {

            if (string.IsNullOrWhiteSpace(txtB_inn?.Text))
            {
                await MessageBoxHelper.Show("Для получения наименования покупателя необходимо заполнить его ИНН");
                return;
            }

            try
            {
                if (await IsPaymentLockedAsync()) return;
                System.Net.WebRequest req =
                    System.Net.WebRequest.Create("https://suggestions.dadata.ru/suggestions/api/4_1/rs/findById/party");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Headers.Add("Authorization", "Token 9d101a5cde3d28f5bade72ea5613f8f536a4d219");
                req.Timeout = 20000;
                //{ "query": "7707083893" }
                string inn = "{\"query\": \"" + txtB_inn.Text + "\" }";
                byte[] sentData = Encoding.UTF8.GetBytes(inn);
                req.ContentLength = sentData.Length;
                System.IO.Stream sendStream = req.GetRequestStream();
                sendStream.Write(sentData, 0, sentData.Length);
                sendStream.Close();
                System.Net.WebResponse res = req.GetResponse();
                System.IO.Stream ReceiveStream = res.GetResponseStream();
                System.IO.StreamReader sr = new System.IO.StreamReader(ReceiveStream, Encoding.UTF8);
                //Кодировка указывается в зависимости от кодировки ответа сервера
                //sr.ReadToEnd();
                Char[] read = new Char[512];
                int count = sr.Read(read, 0, 512);
                string Out = string.Empty;
                while (count > 0)
                {
                    string str = new string(read, 0, count);
                    Out += str;
                    count = sr.Read(read, 0, 512);
                }

                //MessageBoxHelper.Show(Out);
                Answer suggestion = JsonConvert.DeserializeObject<Answer>(Out);
                if (suggestion.suggestions.Count > 0)
                {
                    txtB_name.Text = suggestion.suggestions[0].value;
                }
                else
                {
                    await MessageBoxHelper.Show("По данному ИНН ничего не найдено");
                }
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("При поиске по ИНН произошли ошибки " + ex.Message);

                await MessageBoxHelper.Show("При поиске по ИНН произошли ошибки " + ex.Message, "btn_get_name_Click",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        private void MoveProductSelectionUp()
        {
            if (_productsData.Count == 0) return;

            int newIndex = _selectedProductRowIndex - 1;
            if (newIndex < 0) newIndex = 0;

            SelectProductRow(newIndex);
        }

        private void MoveProductSelectionDown()
        {
            if (_productsData.Count == 0) return;

            int newIndex = _selectedProductRowIndex + 1;
            if (newIndex >= _productsData.Count) newIndex = _productsData.Count - 1;

            SelectProductRow(newIndex);
        }

        private void MoveProductSelectionHome()
        {
            if (_productsData.Count > 0) SelectProductRow(0);
        }

        private void MoveProductSelectionEnd()
        {
            if (_productsData.Count > 0) SelectProductRow(_productsData.Count - 1);
        }

        // Метод для увеличения количества (минимальное изменение)
        private async void IncreaseProductQuantity(int dataIndex)
        {
            try
            {

                // ✅ Единая проверка
                if (await IsPaymentLockedAsync()) return;

                if (dataIndex >= 0 && dataIndex < _productsData.Count)
                {
                    var product = _productsData[dataIndex];

                    // Проверяем, что это чек возврата и есть ограничение по количеству
                    if (CheckType.SelectedIndex == 1 && product.MaxQuantity > 0)
                    {
                        if (product.Quantity >= product.MaxQuantity)
                        {
                            // Показываем предупреждение
                            ShowQuantityLimitWarning(dataIndex, product.MaxQuantity);
                            Console.WriteLine($"⚠ Нельзя увеличить количество больше {product.MaxQuantity}");
                            return;
                        }
                    }

                    // ПРОВЕРКА: нельзя увеличивать количество для весового, маркированного товара или сертификата
                    if (!CanIncreaseQuantity(product))
                    {
                        return;
                    }

                    product.Quantity++;

                    RecalculateProductSums(product);
                    UpdateProductRowInGrid(dataIndex);
                    UpdateTotalSum();

                    ShowQuantityEffect(dataIndex, true);
                    await write_new_document(0, calculation_of_the_sum_of_the_document(),
                        "0", "0", false, "0", "0", "0", "0");

                    SelectProductRow(dataIndex);
                    _productsScrollViewer?.Focus();

                    Console.WriteLine(
                        $"✓ Увеличено количество товара '{product.Tovar}' до {product.Quantity} (макс: {product.MaxQuantity})");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при увеличении количества: {ex.Message}");

                await MessageBoxHelper.Show($"✗ Ошибка при увеличении количества: {ex.Message}",
                    "IncreaseProductQuantity",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        /// <summary>
        /// Отображение предупреждения о превышении максимального количества для возврата
        /// </summary>
        // private void ShowQuantityLimitWarning(int dataIndex, int maxQuantity)
        // {
        //     try
        //     {
        //         int gridRowIndex = dataIndex;
        //
        //         // Ищем ячейку количества (колонка 2)
        //         foreach (Control child in _productsTableGrid.Children)
        //         {
        //             if (child is TextBlock textBlock &&
        //                 Grid.GetRow(textBlock) == gridRowIndex &&
        //                 Grid.GetColumn(textBlock) == 2)
        //             {
        //                 // Сохраняем оригинальные значения
        //                 var originalForeground = textBlock.Foreground;
        //                 var originalBackground = textBlock.Background;
        //                 var originalText = textBlock.Text;
        //
        //                 // Устанавливаем эффект предупреждения
        //                 textBlock.Foreground = Brushes.Red;
        //                 textBlock.Background = Brushes.LightYellow;
        //                 textBlock.FontWeight = FontWeight.Bold;
        //                 //textBlock.Text = $"{_productsData[dataIndex].Quantity} (макс: {maxQuantity})";
        //                 string format = _productsData[dataIndex].IsFractional ? "F3" : "F0";
        //                 textBlock.Text = $"{_productsData[dataIndex].Quantity.ToString(format)} (макс: {maxQuantity.ToString(format)})";
        //
        //                 // Возвращаем оригинальный вид через 2 секунды
        //                 DispatcherTimer timer = new DispatcherTimer
        //                 {
        //                     Interval = TimeSpan.FromMilliseconds(2000)
        //                 };
        //
        //                 _activeTimers.Add(timer);
        //
        //                 timer.Tick += (s, e) =>
        //                 {
        //                     textBlock.Foreground = originalForeground;
        //                     textBlock.Background = originalBackground;
        //                     textBlock.FontWeight = FontWeight.Normal;
        //                     textBlock.Text = _productsData[dataIndex].Quantity.ToString();
        //                     timer.Stop();
        //                     _activeTimers.Remove(timer);
        //                 };
        //
        //                 timer.Start();
        //                 break;
        //             }
        //         }
        //
        //         // Показываем всплывающее сообщение
        //         ShowTooltip($"Нельзя вернуть больше {maxQuantity} шт.!", dataIndex);
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"⚠ Ошибка в ShowQuantityLimitWarning: {ex.Message}");
        //         Dispatcher.UIThread.InvokeAsync(async () =>
        //         {
        //             await MessageBoxHelper.Show($"⚠ Ошибка в ShowQuantityLimitWarning: {ex.Message}", "ShowQuantityLimitWarning",
        //                 MessageBoxButton.OK, MessageBoxType.Error, this);
        //         });
        //     }
        // }

        private void ShowQuantityLimitWarning(int dataIndex, decimal maxQuantity)
        {
            try
            {
                int gridRowIndex = dataIndex;

                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is TextBlock textBlock &&
                        Grid.GetRow(textBlock) == gridRowIndex &&
                        Grid.GetColumn(textBlock) == 2)
                    {
                        var originalForeground = textBlock.Foreground;
                        var originalBackground = textBlock.Background;

                        textBlock.Foreground = Brushes.Red;
                        textBlock.Background = Brushes.LightYellow;
                        textBlock.FontWeight = FontWeight.Bold;

                        // Форматируем в зависимости от типа товара
                        string format = _productsData[dataIndex].IsFractional ? "F3" : "F0";
                        string unit = _productsData[dataIndex].IsFractional ? "кг" : "шт.";
                        textBlock.Text =
                            $"{_productsData[dataIndex].Quantity.ToString(format)} (макс: {maxQuantity.ToString(format)})";

                        DispatcherTimer timer = new DispatcherTimer
                        {
                            Interval = TimeSpan.FromMilliseconds(2000)
                        };
                        _activeTimers.Add(timer);

                        timer.Tick += (s, e) =>
                        {
                            textBlock.Foreground = originalForeground;
                            textBlock.Background = originalBackground;
                            textBlock.FontWeight = FontWeight.Normal;
                            textBlock.Text = _productsData[dataIndex].Quantity.ToString(format);
                            timer.Stop();
                            _activeTimers.Remove(timer);
                        };
                        timer.Start();
                        break;
                    }
                }

                string unit2 = _productsData[dataIndex].IsFractional ? "кг" : "шт.";
                string format2 = _productsData[dataIndex].IsFractional ? "F3" : "F0";
                ShowTooltip($"Нельзя вернуть больше {maxQuantity.ToString(format2)} {unit2}!", dataIndex);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Ошибка в ShowQuantityLimitWarning: {ex.Message}");
            }
        }

        /// <summary>
        /// Показ всплывающей подсказки для строки товара
        /// </summary>
        private void ShowTooltip(string message, int dataIndex)
        {
            try
            {
                int gridRowIndex = dataIndex;

                // Находим Border строки
                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is Border border && Grid.GetRow(border) == gridRowIndex &&
                        Grid.GetColumnSpan(border) == 11)
                    {
                        // Устанавливаем всплывающую подсказку
                        ToolTip.SetTip(border, message);
                        ToolTip.SetShowDelay(border, 0);
                        ToolTip.SetPlacement(border, Avalonia.Controls.PlacementMode.Top);

                        // Скрываем через 2 секунды
                        DispatcherTimer timer = new DispatcherTimer
                        {
                            Interval = TimeSpan.FromMilliseconds(2000)
                        };

                        _activeTimers.Add(timer);

                        timer.Tick += (s, e) =>
                        {
                            ToolTip.SetTip(border, null);
                            timer.Stop();
                            _activeTimers.Remove(timer);
                        };

                        timer.Start();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Ошибка в ShowTooltip: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"⚠ Ошибка в ShowTooltip: {ex.Message}", "ShowTooltip",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        /// <summary>
        /// Проверка, можно ли увеличивать количество для данного товара
        /// Возвращает false для весовых, маркированных товаров и сертификатов
        /// </summary>
        //private bool CanIncreaseQuantity(ProductItem product)
        //{
        //    try
        //    {
        //        // Получаем данные товара из БД для проверки флагов
        //        using (var conn = MainStaticClass.NpgsqlConn())
        //        {
        //            conn.Open();
        //            string query = "SELECT its_certificate, its_marked, fractional FROM tovar WHERE code = @code";

        //            using (var cmd = new NpgsqlCommand(query, conn))
        //            {
        //                cmd.Parameters.AddWithValue("@code", product.Code);

        //                using (var reader = cmd.ExecuteReader())
        //                {
        //                    if (reader.Read())
        //                    {
        //                        bool isCertificate = Convert.ToBoolean(reader["its_certificate"]);
        //                        bool isMarked = Convert.ToBoolean(reader["its_marked"]);
        //                        bool isFractional = Convert.ToBoolean(reader["fractional"]);

        //                        // Проверяем все ограничения:
        //                        // 1. Сертификат - нельзя увеличивать количество
        //                        // 2. Маркированный товар - нельзя увеличивать количество
        //                        // 3. Весовой товар (fractional) - нельзя увеличивать количество

        //                        if (isCertificate)
        //                        {
        //                            Console.WriteLine($"⚠ Товар {product.Tovar} - сертификат, увеличение количества запрещено");
        //                            return false;
        //                        }

        //                        if (isMarked)
        //                        {
        //                            Console.WriteLine($"⚠ Товар {product.Tovar} - маркированный, увеличение количества запрещено");
        //                            return false;
        //                        }

        //                        if (isFractional)
        //                        {
        //                            Console.WriteLine($"⚠ Товар {product.Tovar} - весовой, увеличение количества запрещено");
        //                            return false;
        //                        }

        //                        // Все проверки пройдены - можно увеличивать
        //                        return true;
        //                    }
        //                    else
        //                    {
        //                        // Товар не найден в БД - разрешаем увеличение по умолчанию
        //                        Console.WriteLine($"⚠ Товар {product.Code} не найден в БД, разрешаем увеличение");
        //                        return true;
        //                    }
        //                }
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"✗ Ошибка при проверке возможности увеличения количества: {ex.Message}");
        //        Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"✗ Ошибка при проверке возможности увеличения количества: {ex.Message}", "CanIncreaseQuantity",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //        // В случае ошибки разрешаем увеличение, чтобы не блокировать пользователя
        //        return true;
        //    }
        //}

        private bool CanIncreaseQuantity(ProductItem product)
        {
            // Используем уже загруженные данные
            // 1. Сертификат - нельзя увеличивать количество
            if (product.IsSertificate) return false;

            // 2. Маркированный товар - нельзя увеличивать количество
            if (product.IsMarked) return false;

            // 3. Весовой товар (fractional) - нельзя увеличивать количество
            if (product.IsFractional) return false;

            return true;
        }

        // Улучшенный метод для эффекта изменения количества (бордеры ячеек)
        private void ShowQuantityEffect(int dataIndex, bool isIncrease, bool isMinimum = false)
        {
            try
            {
                int gridRowIndex = dataIndex;

                if (isMinimum)
                {
                    // Эффект для минимального количества (красный, только количество)
                    FlashCellBorder(gridRowIndex, 2, QUANTITY_MINIMUM_COLOR, 3); // колонка 2 - количество
                    return;
                }

                // Определяем цвет в зависимости от типа изменения
                var effectColor = isIncrease ? QUANTITY_INCREASE_COLOR : QUANTITY_DECREASE_COLOR;

                // 1. Мигаем бордером ячейки количества (колонка 2)
                FlashCellBorder(gridRowIndex, 2, effectColor, 1);

                // 2. Мигаем бордером ячейки суммы (колонка 5)
                FlashCellBorder(gridRowIndex, 5, effectColor, 1);

                // 3. Мигаем бордером ячейки суммы со скидкой (колонка 6)
                FlashCellBorder(gridRowIndex, 6, effectColor, 1);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Ошибка в эффекте: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"⚠ Ошибка в эффекте: {ex.Message}", "ShowQuantityEffect",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для мигания бордера конкретной ячейки
        private void FlashCellBorder(int gridRow, int column, IBrush color, int flashCount)
        {
            try
            {
                // Создаем временный Border для ячейки
                var cellBorder = new Border
                {
                    BorderBrush = color,
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(3),
                    IsHitTestVisible = false,
                    Opacity = 0.8
                };

                Grid.SetColumn(cellBorder, column);
                Grid.SetRow(cellBorder, gridRow);
                _productsTableGrid.Children.Add(cellBorder);

                int flashCounter = 0;
                DispatcherTimer flashTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(200)
                };

                _activeTimers.Add(flashTimer);

                flashTimer.Tick += (s, e) =>
                {
                    if (flashCounter % 2 == 0)
                    {
                        // Включение эффекта
                        cellBorder.Opacity = 0.8;
                    }
                    else
                    {
                        // Выключение эффекта
                        cellBorder.Opacity = 0.3;
                    }

                    flashCounter++;

                    if (flashCounter >= flashCount * 2) // 2 такта на каждую вспышку
                    {
                        flashTimer.Stop();
                        // Удаляем временный Border
                        _productsTableGrid.Children.Remove(cellBorder);
                        _activeTimers.Remove(flashTimer);
                    }
                };

                flashTimer.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠ Ошибка при мигании бордера ячейки: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"⚠ Ошибка при мигании бордера ячейки: {ex.Message}", "FlashCellBorder",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }


        // // Метод для уменьшения количества        
        // private async void DecreaseProductQuantity(int dataIndex)
        // {
        //     // 1. Защита от двойного вызова
        //     if (IsShowingModal) return;
        //     IsShowingModal = true;
        //
        //     bool cancelEdit = false; // Флаг отмены операции
        //
        //     try
        //     {
        //         if (dataIndex >= 0 && dataIndex < _productsData.Count)
        //         {
        //             var product = _productsData[dataIndex];
        //
        //             if (product.Quantity > 1)
        //             {
        //                 // Останавливаем фокус-кипер перед показом ЛЮБЫХ диалогов
        //                 StopFocusKeeper();
        //
        //                 if (MainStaticClass.Code_right_of_user != 1)
        //                 {
        //                     enable_delete = false;
        //                     var interfaceSwitching = new Interface_switching();
        //                     interfaceSwitching.caller_type = 3;
        //                     interfaceSwitching.cc = this;
        //                     interfaceSwitching.not_change_Cash_Operator = true;
        //
        //                     var result = await interfaceSwitching.ShowDialog<bool?>(this);
        //
        //                     if (!enable_delete)
        //                     {
        //                         await MessageBoxHelper.Show("Вам запрещено уменьшать количество",
        //                                              "Права доступа",
        //                                              MessageBoxButton.OK,
        //                                              MessageBoxType.Warning, this);
        //                         cancelEdit = true; // Вместо return
        //                     }
        //                 }
        //
        //                 if (!cancelEdit && CheckType.SelectedIndex == 0) // Только продажа
        //                 {
        //                     var reasonsDialog = new ReasonsDeletionCheck();
        //                     reasonsDialog.Title = "Уменьшение количества";
        //
        //                     if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        //                     {
        //                         await Task.Delay(50);
        //                     }
        //
        //                     var dialogResult = await reasonsDialog.ShowDialog<bool?>(this);
        //
        //                     if (dialogResult != true || string.IsNullOrEmpty(reasonsDialog.Reason))
        //                     {
        //                         Console.WriteLine("⚠ Уменьшение количества отменено пользователем");
        //                         cancelEdit = true; // Вместо return
        //                     }
        //                     else
        //                     {
        //                         // Записываем в лог только если причину выбрали
        //                         await InsertIncidentRecordAsync(
        //                             product.Code.ToString(),
        //                             product.Quantity.ToString("F2"),
        //                             "1",
        //                             reasonsDialog.Reason
        //                         );
        //                     }
        //                 }
        //
        //                 // Если нигде не отменили — применяем изменения
        //                 if (!cancelEdit)
        //                 {
        //                     product.Quantity--;
        //
        //                     RecalculateProductSums(product);
        //                     UpdateProductRowInGrid(dataIndex);
        //                     UpdateTotalSum();
        //
        //                     ShowQuantityEffect(dataIndex, false);
        //
        //                     // 2. Безопасная запись в БД
        //                     try
        //                     {
        //                         await write_new_document("0", calculation_of_the_sum_of_the_document().ToString(),
        //                                       "0", "0", false, "0", "0", "0", "0");
        //                         Console.WriteLine($"✓ Уменьшено количество товара '{product.Tovar}' до {product.Quantity}");
        //                     }
        //                     catch (Exception dbEx)
        //                     {
        //                         Console.WriteLine($"✗ Ошибка БД при уменьшении количества: {dbEx.Message}");
        //                         await MessageBoxHelper.Show($"Ошибка при сохранении документа:\n{dbEx.Message}", "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error, this);
        //                     }
        //                 }
        //             }
        //             else
        //             {
        //                 Console.WriteLine("⚠ Невозможно уменьшить количество меньше 1");
        //                 ShowQuantityEffect(dataIndex, false, true);
        //             }
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         Console.WriteLine($"✗ Ошибка при уменьшении количества: {ex.Message}");
        //         await MessageBoxHelper.Show($"✗ Ошибка при уменьшении количества: {ex.Message}", "DecreaseProductQuantity",
        //             MessageBoxButton.OK, MessageBoxType.Error, this);
        //     }
        //     finally
        //     {
        //         // 3. ГАРАНТИРОВАННОЕ восстановление состояния
        //         // Восстанавливаем фокус только если окно НЕ закрывается
        //         if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0 && closing)
        //         {
        //             StartFocusKeeper();
        //         }
        //
        //         // Обязательно сбрасываем флаг блокировки!
        //         IsShowingModal = false;
        //     }
        // }
        //}

        // Метод для уменьшения количества        
        // Метод для уменьшения количества        
        private async void DecreaseProductQuantity(int dataIndex)
        {
            // ═══════════════════════════════════════════════════
            // Защита от двойного вызова
            // ═══════════════════════════════════════════════════
            if (IsShowingModal) return;
            IsShowingModal = true;

            try
            {

                // ✅ Единая проверка
                if (await IsPaymentLockedAsync()) return;

                if (dataIndex < 0 || dataIndex >= _productsData.Count)
                    return;

                var product = _productsData[dataIndex];

                if (product.IsFractional)
                {
                    Console.WriteLine("⚠ Весовой товар: уменьшение только через Enter");
                    ShowTooltip("Для весового товара нажмите Enter и введите вес", dataIndex);
                    return;
                }

                // Нельзя уменьшить количество меньше 1
                if (product.Quantity <= 1)
                {
                    Console.WriteLine("⚠ Невозможно уменьшить количество меньше 1");
                    ShowQuantityEffect(dataIndex, false, true);
                    return;
                }

                // Останавливаем фокус-кипер перед показом любых диалогов
                StopFocusKeeper();

                // ═══════════════════════════════════════════════════
                // ПРОДАЖА (CheckType.SelectedIndex == 0):
                // Обязательно: Авторизация + Причина
                // ═══════════════════════════════════════════════════
                if (CheckType.SelectedIndex == 0)
                {
                    // 1. Проверка прав (только для не-администраторов)
                    if (MainStaticClass.Code_right_of_user != 1)
                    {
                        // ВАЖНО: Сбрасываем ПЕРЕД показом диалога, чтобы исключить утечку true от другого метода
                        enable_delete = false;

                        var interfaceSwitching = new Interface_switching();
                        interfaceSwitching.caller_type = 3;
                        interfaceSwitching.cc = this;
                        interfaceSwitching.not_change_Cash_Operator = true;

                        // Показываем окно ввода пароля
                        await interfaceSwitching.ShowDialog<bool?>(this);

                        // Если после закрытия окна флаг НЕ стал true, значит пароль не введён или неверный
                        if (!enable_delete)
                        {
                            Console.WriteLine("⚠ Уменьшение количества: авторизация отклонена (enable_delete = false)");
                            await MessageBoxHelper.Show("Вам запрещено уменьшать количество",
                                "Права доступа",
                                MessageBoxButton.OK,
                                MessageBoxType.Warning, this);
                            return; // ← Выход: пароль не введён
                        }

                        Console.WriteLine("✓ Уменьшение количества: пароль подтверждён");
                    }

                    // 2. Причина уменьшения (обязательно для продажи)
                    var reasonsDialog = new ReasonsDeletionCheck();
                    reasonsDialog.Title = "Уменьшение количества";

                    if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                    {
                        await Task.Delay(50);
                    }

                    var dialogResult = await reasonsDialog.ShowDialog<bool?>(this);

                    if (dialogResult != true || string.IsNullOrEmpty(reasonsDialog.Reason))
                    {
                        Console.WriteLine("⚠ Уменьшение количества отменено пользователем (не указана причина)");
                        return; // ← Выход: причина не указана
                    }

                    // Записываем причину в лог
                    await InsertIncidentRecordAsync(
                        product.Code.ToString(),
                        product.Quantity.ToString("F2"),
                        "1",
                        reasonsDialog.Reason
                    );
                }
                // ═══════════════════════════════════════════════════
                // ВОЗВРАТ (CheckType.SelectedIndex == 1):
                // Уменьшение разрешено без запросов — просто пропускаем
                // ═══════════════════════════════════════════════════

                // ═══════════════════════════════════════════════════
                // Применяем изменение количества
                // ═══════════════════════════════════════════════════
                product.Quantity--;

                RecalculateProductSums(product);
                UpdateProductRowInGrid(dataIndex);
                UpdateTotalSum();

                ShowQuantityEffect(dataIndex, false);

                // Безопасная запись в БД
                try
                {
                    await write_new_document(0, calculation_of_the_sum_of_the_document(),
                        "0", "0", false, "0", "0", "0", "0");
                    Console.WriteLine($"✓ Уменьшено количество товара '{product.Tovar}' до {product.Quantity}");
                }
                catch (Exception dbEx)
                {
                    Console.WriteLine($"✗ Ошибка БД при уменьшении количества: {dbEx.Message}");
                    await MessageBoxHelper.Show($"Ошибка при сохранении документа:\n{dbEx.Message}",
                        "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error, this);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при уменьшении количества: {ex.Message}");
                await MessageBoxHelper.Show($"✗ Ошибка при уменьшении количества: {ex.Message}",
                    "DecreaseProductQuantity",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                // Восстанавливаем фокус только если окно НЕ закрывается
                if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0 && closing)
                {
                    StartFocusKeeper();
                }

                // Обязательно сбрасываем флаг блокировки
                IsShowingModal = false;
            }
        }

        // Метод для удаления выбранного товара
        private void DeleteSelectedProduct()
        {
            try
            {
                if (_selectedProductRowIndex >= 0 && _selectedProductRowIndex < _productsData.Count)
                {
                    var product = _productsData[_selectedProductRowIndex];

                    // Простое подтверждение удаления без MessageBox
                    // Вместо MessageBox будем использовать простой механизм
                    DeleteProductWithConfirmation(product);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при удалении товара: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при удалении товара: {ex.Message}", "DeleteSelectedProduct",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        private async void DeleteProductWithConfirmation(ProductItem product)
        {
            try
            {
                // ✅ Единая проверка
                if (await IsPaymentLockedAsync()) return;

                if (this.IsShowingModal)
                {
                    Console.WriteLine("⚠ DeleteProductWithConfirmation уже выполняется, пропуск.");
                    return;
                }

                IsShowingModal = true;

                // 1. Проверяем права пользователя (аналог WinForms кода)
                if (!IsNewCheck)
                {
                    await MessageBoxHelper.Show("Нельзя удалять строки в уже созданном чеке",
                        "Удаление",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning, this);
                    return;
                }

                // 2. Проверяем количество строк (как в WinForms)
                if (_productsData.Count == 1)
                {
                    await MessageBoxHelper.Show(
                        "Единственную строку удалить нельзя, можно только удалить документ целиком",
                        "Удаление",
                        MessageBoxButton.OK,
                        MessageBoxType.Warning, this);
                    return;
                }

                // ✅ ВАЖНО: Для возвратов - удаляем без диалога причины
                if (CheckType.SelectedIndex == 1)
                {
                    // Просто удаляем товар из данных
                    _productsData.RemoveAt(_selectedProductRowIndex);

                    // Обновляем Grid
                    RefreshProductsGrid();

                    // Обновляем общую сумму
                    UpdateTotalSum();

                    // Записываем изменения в БД
                    await write_new_document(0, calculation_of_the_sum_of_the_document(),
                        "0", "0", false, "0", "0", "0", "0");

                    Console.WriteLine($"✓ Товар '{product.Tovar}' удален из чека возврата");

                    // Выделяем следующую строку или снимаем выделение
                    if (_productsData.Count > 0)
                    {
                        if (_selectedProductRowIndex >= _productsData.Count)
                            _selectedProductRowIndex = _productsData.Count - 1;
                        SelectProductRow(_selectedProductRowIndex);
                    }
                    else
                    {
                        ClearProductSelection();
                    }

                    return;
                }

                // 3. Для продажи - проверяем права пользователя (код 1 - администратор)
                if (CheckType.SelectedIndex == 0)
                {
                    if (MainStaticClass.Code_right_of_user != 1)
                    {
                        // Для обычных пользователей показываем диалог подтверждения
                        enable_delete = false;
                        var interfaceSwitching = new Interface_switching();
                        interfaceSwitching.caller_type = 3;
                        interfaceSwitching.cc = this;
                        interfaceSwitching.not_change_Cash_Operator = true;

                        var result = await interfaceSwitching.ShowDialog<bool?>(this);

                        if (!enable_delete)
                        {
                            await MessageBoxHelper.Show("Вам запрещено удалять строки",
                                "Права доступа",
                                MessageBoxButton.OK,
                                MessageBoxType.Warning, this);
                            return;
                        }
                    }

                    // 4. Показываем диалог указания причины удаления (только для продажи)
                    var reasonsDialog = new ReasonsDeletionCheck();
                    reasonsDialog.Title = "Удаление строки";

                    StopFocusKeeper();
                    var dialogResult = await reasonsDialog.ShowDialog<bool?>(this);

                    // После блока if/else (в конце метода):
                    if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0)
                    {
                        StartFocusKeeper();
                    }

                    if (dialogResult == true && !string.IsNullOrEmpty(reasonsDialog.Reason))
                    {
                        // 5. Записываем в лог
                        await InsertIncidentRecordAsync(
                            product.Code.ToString(),
                            product.Quantity.ToString("F2"),
                            "0",
                            reasonsDialog.Reason
                        );

                        // 6. Удаляем товар из данных
                        bool reloadKM = false;
                        if (!string.IsNullOrEmpty(product.Mark) && product.Mark.Trim().Length > 14)
                        {
                            reloadKM = true;
                        }

                        _productsData.RemoveAt(_selectedProductRowIndex);

                        // 7. Обновляем Grid
                        RefreshProductsGrid();

                        // 8. Обновляем общую сумму
                        UpdateTotalSum();

                        // 9. Записываем изменения в БД
                        await write_new_document(0, calculation_of_the_sum_of_the_document(),
                            "0", "0", false, "0", "0", "0", "0");

                        // 10. Устанавливаем флаг reopened (как в WinForms)
                        reopened = true;

                        Console.WriteLine($"✓ Товар '{product.Tovar}' удален с причиной: {reasonsDialog.Reason}");

                        // 11. Выделяем следующую строку или снимаем выделение
                        if (_productsData.Count > 0)
                        {
                            if (_selectedProductRowIndex >= _productsData.Count)
                                _selectedProductRowIndex = _productsData.Count - 1;
                            SelectProductRow(_selectedProductRowIndex);
                        }
                        else
                        {
                            ClearProductSelection();
                        }
                    }
                    else
                    {
                        Console.WriteLine("✓ Удаление отменено пользователем");
                        return;
                    }

                    await RestoreFocusLinux_productsScrollViewerAsync();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при удалении товара: {ex.Message}");
                await MessageBoxHelper.Show($"Ошибка при удалении товара: {ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxType.Error,
                    this);
            }
            finally
            {
                // Гарантированно сбрасываем флаг при ЛЮБОМ исходе метода
                IsShowingModal = false;
            }
        }

        private void RecalculateProductSums(ProductItem product)
        {
            try
            {
                Console.WriteLine($"=== Пересчет товара {product.Code}: {product.Tovar} ===");
                Console.WriteLine($"Исходная цена: {product.Price}");
                Console.WriteLine($"Текущая цена со скидкой: {product.PriceAtDiscount}");
                Console.WriteLine($"Скидка клиента: {Discount * 100}%");
                Console.WriteLine($"Акция: {product.Action}, Подарок: {product.Gift}, Акция2: {product.Action2}");

                // ═══════════════════════════════════════════════════
                // ✅ ИСПРАВЛЕНИЕ: Если это чек возврата, цены не пересчитываем!
                // Берем цены из исходного чека продажи и только умножаем на количество.
                // ═══════════════════════════════════════════════════
                if (CheckType?.SelectedIndex == 1) // 1 — это Возврат
                {
                    Console.WriteLine($"Товар {product.Code} в чеке ВОЗВРАТА. Цены берутся из исходного чека.");

                    // Подстраховка на случай, если цена со скидкой не загрузилась из БД
                    if (product.PriceAtDiscount == 0)
                    {
                        product.PriceAtDiscount = product.Price;
                    }

                    // Считаем суммы на основе текущих цен и нового количества
                    product.Sum = Math.Round(product.Quantity * product.Price, 2, MidpointRounding.AwayFromZero);
                    product.SumAtDiscount = Math.Round(product.Quantity * product.PriceAtDiscount, 2,
                        MidpointRounding.AwayFromZero);

                    Console.WriteLine(
                        $"Итог (Возврат): Цена={product.Price}, Цена со скидкой={product.PriceAtDiscount}, Сумма={product.Sum}, Сумма со скидкой={product.SumAtDiscount}");
                    Console.WriteLine($"=== Конец пересчета товара {product.Code} ===\n");
                    return; // Завершаем метод, не трогая логику скидок для продаж
                }

                // ═══════════════════════════════════════════════════
                // ДАЛЕЕ ИДЕТ СТАНДАРТНАЯ ЛОГИКА ТОЛЬКО ДЛЯ ПРОДАЖИ
                // ═══════════════════════════════════════════════════

                // 1. Сертификаты — скидки не применяются, цена фиксируется
                if (product.IsSertificate)
                {
                    Console.WriteLine($"Товар {product.Code} - сертификат. Скидки нет.");
                    product.PriceAtDiscount = Math.Round(product.Price, 2, MidpointRounding.AwayFromZero);
                }
                // 2. Акции (Action) и Подарки (Gift)
                else if (product.Action != 0 || product.Gift != 0)
                {
                    Console.WriteLine(
                        $"Товар {product.Code} участвует в акции/подарок. Скидка клиента НЕ применяется.");

                    if (product.Gift != 0 && Math.Abs((double)product.Price - 0.01) < 0.001)
                    {
                        product.PriceAtDiscount = product.Price;
                        Console.WriteLine($"Подарок по цене 0.01: цена = {product.PriceAtDiscount}");
                    }
                    else
                    {
                        Console.WriteLine($"Сохраняем акционную цену: {product.PriceAtDiscount}");
                        // На всякий случай, если акционная цена пришла без округления, округляем её здесь
                        product.PriceAtDiscount = Math.Round(product.PriceAtDiscount, 2, MidpointRounding.AwayFromZero);
                    }
                }
                // 3. Обычные товары (Action == 0, Gift == 0), включая Action2
                else
                {
                    Console.WriteLine(
                        $"Товар {product.Code} - обычный (или Action2). Пробуем применить скидку клиента.");

                    if (Discount > 0 && CheckType?.SelectedIndex == 0)
                    {
                        decimal discountedPrice = product.Price - product.Price * (decimal)Discount;
                        product.PriceAtDiscount = Math.Round(discountedPrice, 2, MidpointRounding.AwayFromZero);
                        Console.WriteLine($"Применена скидка клиента: {product.Price} -> {product.PriceAtDiscount}");
                    }
                    else
                    {
                        product.PriceAtDiscount = product.Price;
                        Console.WriteLine($"Скидка клиента отсутствует. Цена: {product.PriceAtDiscount}");
                    }
                }

                // Расчет итоговых сумм С ОБЯЗАТЕЛЬНЫМ ОКРУГЛЕНИЕМ В СТРОКЕ
                product.Sum = Math.Round(product.Quantity * product.Price, 2, MidpointRounding.AwayFromZero);
                product.SumAtDiscount = Math.Round(product.Quantity * product.PriceAtDiscount, 2,
                    MidpointRounding.AwayFromZero);

                Console.WriteLine(
                    $"Итог: Цена={product.Price}, Цена со скидкой={product.PriceAtDiscount}, Сумма={product.SumAtDiscount}");
                Console.WriteLine($"=== Конец пересчета товара {product.Code} ===\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при пересчете товара {product.Code}: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при пересчете товара {product.Code}: {ex.Message}",
                        "Пересчет товара",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });

                product.PriceAtDiscount = product.Price;

                // Округляем суммы и в блоке catch
                product.Sum = Math.Round(product.Quantity * product.Price, 2, MidpointRounding.AwayFromZero);
                product.SumAtDiscount = Math.Round(product.Quantity * product.PriceAtDiscount, 2,
                    MidpointRounding.AwayFromZero);
            }
        }

        // Метод для обновления всей строки товара в Grid (обновление текста без пересоздания)
        private void UpdateProductRowInGrid(int dataIndex)
        {
            try
            {
                if (dataIndex < 0 || dataIndex >= _productsData.Count)
                    return;

                var product = _productsData[dataIndex];
                int gridRowIndex = dataIndex;

                Console.WriteLine($"Обновление строки {gridRowIndex} в Grid (данные: {dataIndex})...");

                // Находим все TextBlock'и в строке и обновляем их текст
                var textBlocksByColumn = new Dictionary<int, TextBlock>();

                foreach (Control child in _productsTableGrid.Children)
                {
                    if (child is TextBlock textBlock && Grid.GetRow(textBlock) == gridRowIndex)
                    {
                        int column = Grid.GetColumn(textBlock);
                        textBlocksByColumn[column] = textBlock;
                    }
                }

                // Обновляем текст в существующих TextBlock'ах
                UpdateTextBlockText(textBlocksByColumn, 0, product.Code.ToString());
                UpdateTextBlockText(textBlocksByColumn, 1, product.Tovar);
                //UpdateTextBlockText(textBlocksByColumn, 2, product.Quantity.ToString());
                UpdateTextBlockText(textBlocksByColumn, 2,
                    product.IsFractional
                        ? product.Quantity.ToString("F3") // 0.500 для весовых
                        : product.Quantity.ToString()); // 5 для штучных
                UpdateTextBlockText(textBlocksByColumn, 3, product.Price.ToString("N2"));
                UpdateTextBlockText(textBlocksByColumn, 4, product.PriceAtDiscount.ToString("N2"));
                UpdateTextBlockText(textBlocksByColumn, 5, product.Sum.ToString("N2"));
                UpdateTextBlockText(textBlocksByColumn, 6, product.SumAtDiscount.ToString("N2"));
                UpdateTextBlockText(textBlocksByColumn, 7, product.Action.ToString());
                UpdateTextBlockText(textBlocksByColumn, 8, product.Gift.ToString());
                UpdateTextBlockText(textBlocksByColumn, 9, product.Action2.ToString());
                UpdateTextBlockText(textBlocksByColumn, 10, product.Mark.ToString());

                // Если TextBlock'и не найдены (странная ситуация), создаем новые
                if (textBlocksByColumn.Count == 0)
                {
                    Console.WriteLine("⚠ TextBlock'и не найдены, создаем новые...");
                    CreateNewCellsForRow(gridRowIndex, product);
                }

                Console.WriteLine($"✓ Строка {gridRowIndex} обновлена");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении строки в Grid: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при обновлении строки в Grid: {ex.Message}",
                        "Обновление строки в Grid",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для обновления текста в TextBlock
        private void UpdateTextBlockText(Dictionary<int, TextBlock> textBlocksByColumn, int column, string text)
        {
            if (textBlocksByColumn.TryGetValue(column, out var textBlock))
            {
                // Сбрасываем стиль перед обновлением текста
                textBlock.FontWeight = FontWeight.Normal;
                textBlock.Foreground = Brushes.Black;
                textBlock.FontSize = PRODUCT_FONT_SIZE;
                textBlock.Text = text;
            }
        }

        // Метод для создания новых ячеек, если их нет
        private void CreateNewCellsForRow(int gridRowIndex, ProductItem product)
        {
            AddCell(_productsTableGrid, 0, gridRowIndex, product.Code.ToString(), HorizontalAlignment.Right);
            AddCellWithWrap(_productsTableGrid, 1, gridRowIndex, product.Tovar, HorizontalAlignment.Left);
            AddCell(_productsTableGrid, 2, gridRowIndex, product.Quantity.ToString(), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 3, gridRowIndex, product.Price.ToString("N2"), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 4, gridRowIndex, product.PriceAtDiscount.ToString("N2"),
                HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 5, gridRowIndex, product.Sum.ToString("N2"), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 6, gridRowIndex, product.SumAtDiscount.ToString("N2"),
                HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 7, gridRowIndex, product.Action.ToString(), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 8, gridRowIndex, product.Gift.ToString(), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 9, gridRowIndex, product.Action2.ToString(), HorizontalAlignment.Right);
            AddCell(_productsTableGrid, 10, gridRowIndex, product.Mark.ToString(), HorizontalAlignment.Right);
        }

        // Метод для обновления всего Grid (после удаления товара)
        private void RefreshProductsGrid()
        {
            try
            {
                Console.WriteLine("Обновление всего Grid товаров...");

                // Полностью очищаем сетку данных (заголовок трогать не надо, он отдельно)
                _productsTableGrid.Children.Clear();
                _productsTableGrid.RowDefinitions.Clear();

                // Сбрасываем счетчик строк
                _productsCurrentRow = 0;

                // Добавляем обновленные данные
                AddProductsGridRows(_productsTableGrid, ref _productsCurrentRow, _productsData);

                Console.WriteLine($"✓ Grid товаров обновлен. Записей: {_productsData.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении Grid: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при обновлении Grid: {ex.Message}", "Обновление Grid",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        //// Метод для показа диалога редактирования количества (по нажатию Enter)
        //// Альтернативный метод для показа диалога редактирования количества
        //private async void ShowQuantityEditDialog(int dataIndex)
        //{
        //    if (dataIndex >= 0 && dataIndex < _productsData.Count)
        //    {
        //        var product = _productsData[dataIndex];

        //        // Создаем окно с увеличенными размерами
        //        var dialog = new Window
        //        {
        //            Title = "Изменение количества",
        //            Width = 400,
        //            Height = 280,
        //            WindowStartupLocation = WindowStartupLocation.Manual,
        //            CanResize = false,
        //            ShowInTaskbar = false,
        //            SystemDecorations = SystemDecorations.BorderOnly
        //        };

        //        // Внешний Border с выраженной рамкой
        //        var outerBorder = new Border
        //        {
        //            BorderBrush = Brushes.DarkSlateGray,
        //            BorderThickness = new Thickness(3),
        //            Background = Brushes.WhiteSmoke,
        //            Child = new Border
        //            {
        //                BorderBrush = Brushes.LightGray,
        //                BorderThickness = new Thickness(1),
        //                Background = Brushes.White,
        //                Padding = new Thickness(20, 15, 20, 15), // УМЕНЬШИЛИ ОТСТУП СНИЗУ С 20 ДО 15
        //                Child = CreateDialogContent(product, dataIndex, dialog)
        //            }
        //        };

        //        dialog.Content = outerBorder;

        //        // Позиционируем окно
        //        dialog.Loaded += (s, e) =>
        //        {
        //            PositionDialogCorrectly(dialog);
        //        };

        //        // Автовыделение текста при загрузке окна
        //        dialog.Opened += (s, e) =>
        //        {
        //            Dispatcher.UIThread.InvokeAsync(() =>
        //            {
        //                // Находим TextBox в содержимом
        //                if (outerBorder.Child is Border innerBorder &&
        //                    innerBorder.Child is StackPanel stackPanel)
        //                {
        //                    foreach (var child in stackPanel.Children)
        //                    {
        //                        if (child is Border textBoxBorder &&
        //                            textBoxBorder.Child is TextBox textBox)
        //                        {
        //                            textBox.Focus();
        //                            textBox.SelectAll();
        //                            break;
        //                        }
        //                    }
        //                }
        //            }, DispatcherPriority.Background);
        //        };

        //        // Показываем окно
        //        // Показываем окно
        //        var parentWindow = this is Window window ? window : this.FindAncestorOfType<Window>();
        //        await dialog.ShowDialog(parentWindow);
        //    }
        //}

        ///// <summary>
        ///// Создает содержимое диалога
        ///// </summary>
        //private StackPanel CreateDialogContent(ProductItem product, int dataIndex, Window dialog)
        //{
        //    var stackPanel = new StackPanel
        //    {
        //        Spacing = 20 // УМЕНЬШИЛИ С 25 ДО 20
        //    };

        //    // Информация о товаре
        //    var productTextBlock = new TextBlock
        //    {
        //        Text = $"Товар: {product.Tovar}",
        //        TextWrapping = TextWrapping.Wrap,
        //        MaxWidth = 340,
        //        MaxHeight = 40,
        //        TextTrimming = TextTrimming.CharacterEllipsis,
        //        FontWeight = FontWeight.SemiBold,
        //        FontSize = 13,
        //        Margin = new Thickness(0, 0, 0, 5),
        //        HorizontalAlignment = HorizontalAlignment.Center
        //    };

        //    stackPanel.Children.Add(productTextBlock);

        //    // TextBox с БОЛЬШИМ ШРИФТОМ
        //    var textBox = new TextBox
        //    {
        //        Text = product.Quantity.ToString(),
        //        HorizontalAlignment = HorizontalAlignment.Center,
        //        Width = 160,
        //        MaxLength = 5,
        //        FontSize = 22,
        //        FontWeight = FontWeight.Bold,
        //        Name = "quantityTextBox",
        //        TextAlignment = TextAlignment.Center,
        //        CaretBrush = Brushes.Blue,
        //        SelectionBrush = Brushes.LightBlue,
        //        Foreground = Brushes.Black
        //    };

        //    var textBoxBorder = new Border
        //    {
        //        BorderBrush = Brushes.SteelBlue,
        //        BorderThickness = new Thickness(3),
        //        CornerRadius = new CornerRadius(8),
        //        Padding = new Thickness(18, 15, 18, 15),
        //        HorizontalAlignment = HorizontalAlignment.Center,
        //        Background = Brushes.AliceBlue,
        //        Width = 200,
        //        Height = 75,
        //        Margin = new Thickness(0, 10, 0, 15), // УМЕНЬШИЛИ ОТСТУП СНИЗУ С 20 ДО 15
        //        Child = textBox
        //    };

        //    stackPanel.Children.Add(textBoxBorder);

        //    // КОНТЕЙНЕР ДЛЯ КНОПОК - ПОДНИМАЕМ ВЫШЕ
        //    var buttonContainer = new Border
        //    {
        //        Height = 55, // НЕМНОГО УМЕНЬШИЛИ ВЫСОТУ
        //        VerticalAlignment = VerticalAlignment.Bottom,
        //        Margin = new Thickness(0, 10, 0, 0), // УМЕНЬШИЛИ ОТСТУП СВЕРХУ С 25 ДО 10
        //        Child = CreateButtonPanel(product, textBox, dataIndex, dialog)
        //    };

        //    stackPanel.Children.Add(buttonContainer);

        //    return stackPanel;
        //}

        /// <summary>
        /// Универсальный диалог ввода в старом стиле.
        /// </summary>
        // Добавили параметр int rowIndex
        private async Task<double?> ShowQuantityDialog(string productName, double currentQuantity, bool isFractional,
            int rowIndex)
        {
            StopFocusKeeper();

            int decimals = isFractional ? 3 : 0;
            string title = isFractional ? "Введите вес (кг)" : "Введите количество";
            string format = isFractional ? "0.000" : "0";
            string watermark = isFractional ? "0.000" : "1";
            decimal increment = isFractional ? 0.001m : 1m;
            decimal minimum = isFractional ? 0.001m : 1m;

            var dialog = new Window
            {
                Title = title,
                Width = 400,
                Height = 280,
                WindowStartupLocation = WindowStartupLocation.Manual,
                CanResize = false,
                ShowInTaskbar = false,
                SystemDecorations = SystemDecorations.BorderOnly
            };

            var content = CreateDialogContentStyled(
                productName,
                Convert.ToDecimal(currentQuantity),
                dialog,
                decimals,
                format,
                watermark,
                increment,
                minimum,
                isFractional
            );

            var outerBorder = new Border
            {
                BorderBrush = Brushes.DarkSlateGray,
                BorderThickness = new Thickness(3),
                Background = Brushes.WhiteSmoke,
                Child = new Border
                {
                    BorderBrush = Brushes.LightGray,
                    BorderThickness = new Thickness(1),
                    Background = Brushes.White,
                    Padding = new Thickness(20, 15, 20, 15),
                    Child = content
                }
            };

            dialog.Content = outerBorder;
            dialog.Loaded += (s, e) => PositionDialogByRow(dialog, rowIndex);

            dialog.Opened += (s, e) =>
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (outerBorder.Child is Border innerBorder && innerBorder.Child is StackPanel stackPanel)
                    {
                        foreach (var child in stackPanel.Children)
                        {
                            if (child is Border inputBorder && inputBorder.Child is NumericUpDown numericUpDown)
                            {
                                numericUpDown.Focus();
                                var textBox = numericUpDown.GetTemplateChildren()
                                    .OfType<TextBox>()
                                    .FirstOrDefault(t => t.Name == "PART_TextBox");
                                if (textBox != null)
                                {
                                    textBox.SelectAll();
                                }

                                break;
                            }
                        }
                    }
                }, DispatcherPriority.Background);
            };

            //var parentWindow = this is Window window ? window : this.FindAncestorOfType<Window>();
            //return await dialog.ShowDialog<double?>(parentWindow);

            var parentWindow = this is Window window ? window : this.FindAncestorOfType<Window>();

            // Оборачиваем только ShowDialog
            try
            {
                return await dialog.ShowDialog<double?>(parentWindow);
            }
            finally
            {
                if (IsNewCheck && (CheckType?.SelectedIndex ?? 0) == 0)
                {
                    StartFocusKeeper();
                }
            }
        }

        private void PositionDialogByRow(Window dialog, int rowIndex)
        {
            try
            {
                var grid = _productsTableGrid;
                if (grid == null) return;

                // 1. Вычисляем X координату (правый край колонки "Количество")
                var gridTopLeft = grid.PointToScreen(new Point(0, 0));

                // Индекс колонки "Количество" (0=Код, 1=Товар, 2=Цена... проверьте ваш порядок)
                // Судя по CreateProductsGrid, Кол-во - это индекс 2.
                int quantityColumnIndex = 2;

                double totalWidth = 0;
                if (grid.ColumnDefinitions.Count > quantityColumnIndex)
                {
                    for (int i = 0; i <= quantityColumnIndex; i++)
                    {
                        totalWidth += grid.ColumnDefinitions[i].ActualWidth;
                    }
                }

                // X позиция диалога: левый край = левый край грида + ширина колонок
                double newX = gridTopLeft.X + totalWidth;

                // 2. Вычисляем Y координату (центр редактируемой строки)
                // В вашем Grid строка 0 - это заголовки. Данные начинаются с 1.
                // rowIndex - это индекс в списке данных (_productsData).
                // Значит, строка в Grid имеет индекс rowIndex + 1.
                int gridRowIndex = rowIndex + 1;

                double rowCenterY = 0;
                bool rowFound = false;

                // Проверяем, что такая строка есть в гриде
                if (grid.RowDefinitions.Count > gridRowIndex)
                {
                    // Считаем позицию верха нужной строки (сумма высот всех предыдущих строк)
                    double rowTopY = 0;
                    for (int i = 0; i < gridRowIndex; i++)
                    {
                        rowTopY += grid.RowDefinitions[i].ActualHeight;
                    }

                    // Высота текущей строки
                    double rowHeight = grid.RowDefinitions[gridRowIndex].ActualHeight;

                    // Центр строки
                    rowCenterY = rowTopY + (rowHeight / 2);
                    rowFound = true;
                }

                // Если строка найдена (не вышла за пределы Grid)
                if (rowFound)
                {
                    // 3. Преобразуем координаты в экранные
                    // PointToScreen автоматически учитывает прокрутку (ScrollViewer)
                    var rowCenterScreenPoint = grid.PointToScreen(new Point(0, rowCenterY));

                    // 4. Рассчитываем положение окна диалога
                    // Нам нужно, чтобы поле ввода в диалоге было напротив центра строки.
                    // Смещение от верха окна диалога до центра поля ввода.
                    // Расчет: Padding(20+15) + TextBlock(~25) + Spacing(20) + Border Margin Top(10) + Border Height/2(37.5) ≈ 107.5
                    double inputControlOffset = 115;

                    double newY = rowCenterScreenPoint.Y - inputControlOffset;

                    // 5. Проверка границ экрана
                    var screen = TopLevel.GetTopLevel(this)?.Screens.ScreenFromVisual(this);
                    if (screen != null)
                    {
                        var bounds = screen.Bounds;

                        // Если диалог уходит вправо
                        if (newX + dialog.Width > bounds.X + bounds.Width)
                            newX = (bounds.X + bounds.Width) - dialog.Width - 10;

                        // Если уходит вверх
                        if (newY < bounds.Y)
                            newY = bounds.Y + 5;

                        // Если уходит вниз
                        if (newY + dialog.Height > bounds.Y + bounds.Height)
                            newY = (bounds.Y + bounds.Height) - dialog.Height - 5;
                    }

                    dialog.Position = new PixelPoint((int)newX, (int)newY);
                }
                else
                {
                    // Если строка не найдена (например, удалена или индекс неверен), центрируем по владельцу
                    dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
            }
            catch (Exception)
            {
                // На случай ошибки просто центрируем
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
        }


        /// <summary>
        /// Создание UI в старом стиле с валидацией
        /// </summary>
        private Control CreateDialogContentStyled(
            string productName,
            decimal currentVal,
            Window dialog,
            int decimalPlaces,
            string formatString,
            string watermark,
            decimal increment,
            decimal minimum,
            bool isFractional)
        {
            var stackPanel = new StackPanel { Spacing = 20 };

            // Заголовок
            var productTextBlock = new TextBlock
            {
                Text = $"Товар: {productName}",
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 340,
                MaxHeight = 40,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontWeight = FontWeight.SemiBold,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 5),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            stackPanel.Children.Add(productTextBlock);

            // Поле ввода NumericUpDown
            var numericUpDown = new NumericUpDown
            {
                Value = currentVal,
                Minimum = minimum,
                Maximum = 9999,
                Increment = increment,
                FormatString = formatString,
                Watermark = watermark,
                FontSize = 22,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Width = 160,
                Background = Brushes.AliceBlue,
                BorderThickness = new Thickness(0),
                TextAlignment = TextAlignment.Center,

                // ✅ ВОТ ЭТО ДОБАВЬТЕ - и кнопки исчезнут:
                ShowButtonSpinner = false

            };

            // Обёртка
            var inputBorder = new Border
            {
                BorderBrush = Brushes.SteelBlue,
                BorderThickness = new Thickness(3),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(18, 15, 18, 15),
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = Brushes.AliceBlue,
                Width = 200,
                Height = 75,
                Margin = new Thickness(0, 10, 0, 15),
                Child = numericUpDown
            };
            stackPanel.Children.Add(inputBorder);

            // Панель кнопок
            var buttonContainer = new Border
            {
                Height = 55,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 10, 0, 0),
                Child = CreateButtonPanelStyled(numericUpDown, inputBorder, dialog, isFractional)
            };
            stackPanel.Children.Add(buttonContainer);

            return stackPanel;
        }


        // Добавьте эти поля в класс Cash_check (в начало класса)
        private TextBox? _currentInnerTextBox;
        private bool _isProcessingTextChange = false;
        private decimal _currentMinValue;
        private bool _currentIsFractional;

        private StackPanel CreateButtonPanelStyled(
            NumericUpDown numericUpDown,
            Border inputBorder,
            Window dialog,
            bool isFractional)
        {
            Console.WriteLine($"=== CreateButtonPanelStyled: isFractional={isFractional} ===");

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Spacing = 25
            };

            var okButton = new Button
            {
                Content = "OK",
                Width = 105,
                Height = 40,
                IsDefault = true,
                Background = Brushes.LightGreen,
                BorderBrush = Brushes.Green,
                BorderThickness = new Thickness(2),
                Padding = new Thickness(15, 8),
                FontWeight = FontWeight.Bold,
                FontSize = 14,
                CornerRadius = new CornerRadius(5)
            };

            var cancelButton = new Button
            {
                Content = "Отмена",
                Width = 105,
                Height = 40,
                IsCancel = true,
                Background = Brushes.LightCoral,
                BorderBrush = Brushes.DarkRed,
                BorderThickness = new Thickness(2),
                Padding = new Thickness(15, 8),
                FontWeight = FontWeight.Bold,
                FontSize = 14,
                CornerRadius = new CornerRadius(5)
            };

            _currentMinValue = numericUpDown.Minimum;
            _currentIsFractional = isFractional;

            okButton.IsEnabled = (numericUpDown.Value ?? 0) >= _currentMinValue;

            //numericUpDown.TemplateApplied += OnNumericUpDownTemplateApplied;

            //numericUpDown.ValueChanged += (s, e) => OnNumericUpDownValueChanged(s, e, inputBorder, okButton);

            okButton.Click += (s, e) => OnOkButtonClick(s, e, numericUpDown, inputBorder, dialog);

            cancelButton.Click += (s, e) => dialog.Close(null);

            numericUpDown.KeyDown +=
                (s, e) => OnNumericUpDownKeyDown(s, e, numericUpDown, inputBorder, okButton, dialog);

            // В методе CreateButtonPanelStyled, после создания numericUpDown, добавьте:

            numericUpDown.TemplateApplied += (s, e) =>
            {
                var innerTextBox = numericUpDown.GetTemplateChildren()
                    .OfType<TextBox>()
                    .FirstOrDefault(t => t.Name == "PART_TextBox");

                if (innerTextBox != null)
                {
                    // Подписываемся на TextChanged для обновления цвета рамки
                    innerTextBox.TextChanged += (ts, te) =>
                    {
                        // Обновляем цвет после каждого изменения текста
                        UpdateBorderColor(numericUpDown, inputBorder);

                        // Также обновляем состояние кнопки OK
                        decimal val = numericUpDown.Value ?? 0;
                        okButton.IsEnabled = val >= _currentMinValue && val > 0;
                    };
                }
            };

            // Также можно добавить KeyUp для надежности:
            numericUpDown.KeyUp += (s, e) =>
            {
                Dispatcher.UIThread.InvokeAsync(() => { UpdateBorderColor(numericUpDown, inputBorder); },
                    DispatcherPriority.Background);
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);

            return buttonPanel;
        }

        private void OnOkButtonClick(object? sender, RoutedEventArgs e, NumericUpDown numericUpDown, Border inputBorder,
            Window dialog)
        {
            Console.WriteLine("=== OkButton Click ===");

            // Получаем текст для проверки
            string currentText = numericUpDown.Text ?? "";

            // Проверка на пустое поле
            if (string.IsNullOrWhiteSpace(currentText))
            {
                Console.WriteLine("  Поле пустое, показываем ошибку");
                StartErrorAnimation(inputBorder, numericUpDown);
                ShowErrorToolTip(numericUpDown, "Введите количество");
                numericUpDown.Focus();
                return;
            }

            decimal val = numericUpDown.Value ?? 0;
            Console.WriteLine($"  Value: {val}, Min: {_currentMinValue}");

            // ✅ ПРОВЕРКА: значение должно быть больше 0
            if (val <= 0)
            {
                Console.WriteLine("  Value is zero or negative, showing error");
                StartErrorAnimation(inputBorder, numericUpDown);
                ShowErrorToolTip(numericUpDown, "Значение должно быть больше 0");
                numericUpDown.Focus();
                return;
            }

            if (val >= _currentMinValue)
            {
                Console.WriteLine($"  Closing dialog with value: {Convert.ToDouble(val)}");
                dialog.Close(Convert.ToDouble(val));
            }
            else
            {
                Console.WriteLine("  Invalid value, showing error animation");
                StartErrorAnimation(inputBorder, numericUpDown);
                ShowErrorToolTip(numericUpDown, $"Введите значение >= {_currentMinValue}");
                numericUpDown.Focus();
            }
        }

        private void OnNumericUpDownKeyDown(object? sender, KeyEventArgs e, NumericUpDown numericUpDown,
            Border inputBorder, Button okButton, Window dialog)
        {
            Console.WriteLine($"=== KeyDown: {e.Key}, KeyModifiers: {e.KeyModifiers} ===");

            // Гарантируем применение шаблона перед поиском элементов
            if (numericUpDown.IsLoaded)
                numericUpDown.ApplyTemplate();

            // Ищем внутренний TextBox
            var innerTextBox = numericUpDown.GetTemplateChildren()
                .OfType<TextBox>()
                .FirstOrDefault(t => t.Name == "PART_TextBox");

            // Безопасные значения по умолчанию, если TextBox не найден
            string currentText = innerTextBox?.Text ?? numericUpDown.Text ?? "";
            int caretIndex = innerTextBox?.CaretIndex ?? 0;
            int selectionStart = innerTextBox?.SelectionStart ?? 0;
            int selectionEnd = innerTextBox?.SelectionEnd ?? 0;

            if (innerTextBox != null)
            {
                Console.WriteLine($"  TextBox найден, Caret: {caretIndex}, Selection: {selectionStart}-{selectionEnd}");
                Console.WriteLine($"  TextBox.Text: '{innerTextBox.Text}'");
            }
            else
            {
                Console.WriteLine($"  TextBox НЕ НАЙДЕН!");
                // Fallback: поиск по визуальному дереву
                innerTextBox = numericUpDown.GetVisualDescendants()
                    .OfType<TextBox>()
                    .FirstOrDefault();
                if (innerTextBox != null)
                {
                    caretIndex = innerTextBox.CaretIndex;
                    selectionStart = innerTextBox.SelectionStart;
                    selectionEnd = innerTextBox.SelectionEnd;
                    Console.WriteLine($"  TextBox найден через VisualDescendants");
                }
            }

            Console.WriteLine($"  Current text: '{currentText}', IsFractional: {_currentIsFractional}");

            // Корректная проверка выделения с учётом порядка Start/End
            int minSel = Math.Min(selectionStart, selectionEnd);
            int maxSel = Math.Max(selectionStart, selectionEnd);
            bool isAllTextSelected = minSel == 0 && maxSel == currentText.Length;
            Console.WriteLine($"  Весь текст выделен: {isAllTextSelected}");

            // === Обработка F12 ===
            if (e.Key == Key.F12)
            {
                Console.WriteLine("  F12 pressed");
                if (_currentIsFractional)
                {
                    Console.WriteLine("  Fractional item - F12 allowed");

                    // Проверка на пустое поле
                    if (string.IsNullOrWhiteSpace(currentText))
                    {
                        Console.WriteLine("  Поле пустое, показываем ошибку");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        ShowErrorToolTip(numericUpDown, "Введите вес");
                        e.Handled = true;
                        return;
                    }

                    // Проверка на ноль
                    if (decimal.TryParse(currentText, NumberStyles.Any, CultureInfo.InvariantCulture,
                            out decimal parsedValue))
                    {
                        if (parsedValue <= 0)
                        {
                            Console.WriteLine("  Value is zero or negative, showing error");
                            StartErrorAnimation(inputBorder, numericUpDown);
                            ShowErrorToolTip(numericUpDown, "Вес должен быть больше 0");
                            e.Handled = true;
                            return;
                        }
                    }

                    if (okButton.IsEnabled)
                    {
                        Console.WriteLine("  OK button enabled, raising click");
                        okButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                    else
                    {
                        Console.WriteLine("  OK button disabled, showing error");
                        StartErrorAnimation(inputBorder, numericUpDown);
                    }
                }
                else
                {
                    Console.WriteLine("  Non-fractional item - F12 ignored");
                    StartErrorAnimation(inputBorder, numericUpDown);
                    ShowInfoToolTip(numericUpDown, "Для штучного товара используйте Enter");
                }

                e.Handled = true;
                return;
            }

            // === Обработка Enter ===
            if (e.Key == Key.Enter)
            {
                Console.WriteLine($"=== ENTER PRESSED - IsFractional: {_currentIsFractional} ===");
                Console.WriteLine($"  CurrentText: '{currentText}'");

                e.Handled = true;

                string normalizedText = currentText.Replace(',', '.');

                if (decimal.TryParse(normalizedText, NumberStyles.Any, CultureInfo.InvariantCulture,
                        out decimal parsedValue))
                {
                    Console.WriteLine($"  Parsed value: {parsedValue}");

                    if (parsedValue <= 0)
                    {
                        Console.WriteLine("  Value <= 0 - showing error");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        ShowErrorToolTip(numericUpDown,
                            _currentIsFractional ? "Вес должен быть больше 0" : "Количество должно быть больше 0");
                        return;
                    }

                    if (_currentIsFractional && parsedValue < 0.001m)
                    {
                        Console.WriteLine("  Value < 0.001 - showing error");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        ShowErrorToolTip(numericUpDown, "Вес должен быть не менее 0.001");
                        return;
                    }

                    if (_currentIsFractional)
                    {
                        ShowInfoToolTip(numericUpDown, "Для весового товара используйте F12");
                        StartErrorAnimation(inputBorder, numericUpDown);
                    }
                    else
                    {
                        okButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }
                }
                else
                {
                    Console.WriteLine("  Failed to parse - showing error");
                    StartErrorAnimation(inputBorder, numericUpDown);
                    ShowErrorToolTip(numericUpDown, "Некорректное число");
                }

                return;
            }

            // === Обработка Escape ===
            if (e.Key == Key.Escape)
            {
                Console.WriteLine("  Escape pressed, closing dialog");
                dialog.Close(null);
                e.Handled = true;
                return;
            }

            // === Разрешаем навигационные клавиши ===
            if (e.Key == Key.Back || e.Key == Key.Delete ||
                e.Key == Key.Left || e.Key == Key.Right ||
                e.Key == Key.Home || e.Key == Key.End ||
                e.Key == Key.Tab)
            {
                Console.WriteLine($"  Разрешаем управляющую клавишу: {e.Key}");
                return;
            }

            // === Логика для штучного товара ===
            if (!_currentIsFractional)
            {
                bool isDotOrComma = e.Key == Key.OemPeriod || e.Key == Key.OemComma ||
                                    e.Key == Key.Decimal || e.Key == Key.OemQuestion;
                if (isDotOrComma)
                {
                    Console.WriteLine($"  Блокируем ввод точки/запятой для штучного товара");
                    e.Handled = true;
                    return;
                }

                bool isDigit = (e.Key >= Key.D0 && e.Key <= Key.D9) || (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9);
                if (!isDigit)
                {
                    Console.WriteLine($"  Блокируем нецифровой символ для штучного товара: {e.Key}");
                    e.Handled = true;
                    return;
                }

                int digit = (e.Key >= Key.D0 && e.Key <= Key.D9) ? e.Key - Key.D0 : e.Key - Key.NumPad0;
                Console.WriteLine($"  Вводится цифра: {digit}, позиция курсора: {caretIndex}");

                // Если весь текст выделен
                if (isAllTextSelected && currentText.Length > 0)
                {
                    if (decimal.TryParse(currentText, NumberStyles.Any, CultureInfo.InvariantCulture,
                            out decimal currentValue))
                    {
                        Console.WriteLine($"  Текущее значение: {currentValue}");
                        if (currentValue > 0 && digit == 0)
                        {
                            Console.WriteLine($"  Блокируем замену {currentValue} на 0");
                            ShowErrorToolTip(numericUpDown, "Количество должно быть больше 0");
                            StartErrorAnimation(inputBorder, numericUpDown);
                            e.Handled = true;
                            return;
                        }
                        else if (digit > 0)
                        {
                            Console.WriteLine($"  Разрешаем замену {currentValue} на {digit}");
                        }
                    }

                    return;
                }

                // СЛУЧАЙ 1: Ввод нуля (для штучного товара)
                if (digit == 0)
                {
                    // ЛИДИРУЮЩИЙ НОЛЬ - ВСЕГДА ЗАПРЕЩЕН для штучного товара
                    if (string.IsNullOrEmpty(currentText) || caretIndex == 0)
                    {
                        Console.WriteLine($"  Блокируем лидирующий ноль для штучного товара");
                        ShowErrorToolTip(numericUpDown, "Количество должно быть больше 0");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        e.Handled = true;
                        return;
                    }
                    // Если в строке только "0" и курсор в конце - ЗАПРЕЩАЕМ добавление нулей
                    else if (currentText == "0" && caretIndex == 1)
                    {
                        Console.WriteLine($"  Блокируем добавление нуля после нуля");
                        ShowErrorToolTip(numericUpDown, "Количество должно быть больше 0");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        e.Handled = true;
                        return;
                    }
                    // Если в строке только "0" и курсор в других позициях - тоже запрещаем
                    else if (currentText == "0")
                    {
                        Console.WriteLine($"  Блокируем любые операции с нулем");
                        ShowErrorToolTip(numericUpDown, "Количество должно быть больше 0");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        e.Handled = true;
                        return;
                    }
                    // Ноль после других цифр - разрешен
                    else if (caretIndex > 0)
                    {
                        Console.WriteLine($"  Ноль после других цифр разрешен");
                    }
                    else
                    {
                        Console.WriteLine($"  Блокируем ввод лишнего нуля");
                        e.Handled = true;
                        return;
                    }
                }
                // СЛУЧАЙ 2: Ввод ненулевой цифры
                else
                {
                    // Разрешаем если:
                    // 1. Поле пустое (первый символ)
                    if (string.IsNullOrEmpty(currentText))
                    {
                        Console.WriteLine($"  Первая цифра {digit} разрешена");
                    }
                    // 2. В поле только "0" и курсор в начале (замена лидирующего нуля на цифру)
                    else if (currentText == "0" && caretIndex == 0)
                    {
                        Console.WriteLine($"  Замена лидирующего нуля на {digit} разрешена");
                    }
                    // 3. В поле только "0" и курсор в конце (добавление цифры после нуля - получится "05") - ЗАПРЕЩАЕМ!
                    else if (currentText == "0" && caretIndex == 1)
                    {
                        Console.WriteLine($"  Блокируем добавление цифры после лидирующего нуля");
                        ShowErrorToolTip(numericUpDown, "Количество должно быть больше 0");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        e.Handled = true;
                        return;
                    }
                    // 4. Курсор в начале числа - РАЗРЕШАЕМ вставку цифры в начало!
                    else if (caretIndex == 0)
                    {
                        Console.WriteLine($"  Разрешаем вставку цифры {digit} в начало числа");
                    }
                    // 5. Курсор НЕ в начале (ввод после других цифр) - разрешаем
                    else if (caretIndex > 0)
                    {
                        Console.WriteLine($"  Цифра {digit} после других цифр разрешена");
                    }
                    // ВСЕ ОСТАЛЬНЫЕ СЛУЧАИ - БЛОКИРУЕМ!
                    else
                    {
                        Console.WriteLine($"  Блокируем ввод цифры {digit}");
                        e.Handled = true;
                        return;
                    }
                }
            }
            // === Логика для весового товара ===
            else
            {
                bool isDot = e.Key == Key.OemPeriod || e.Key == Key.Decimal || e.Key == Key.OemQuestion;
                bool isComma = e.Key == Key.OemComma;

                if (isDot)
                {
                    // 1. Проверяем, нет ли уже разделителя
                    if (currentText.Contains(".") || currentText.Contains(","))
                    {
                        Console.WriteLine($"  Блокируем второй разделитель");
                        ShowErrorToolTip(numericUpDown, "Разделитель уже есть");
                        StartErrorAnimation(inputBorder, numericUpDown);
                        e.Handled = true;
                        return;
                    }

                    // 2. Убираем блокировку пустой строки, чтобы точка вела себя так же, как запятая 
                    // (обычно NumericUpDown сам преобразует "," в "0,")

                    // 3. Блокируем стандартную обработку точки
                    e.Handled = true;

                    // 4. Вставляем запятую программно
                    if (innerTextBox != null)
                    {
                        // SelectedText заменит выделенный текст или вставит запятую на место курсора
                        innerTextBox.SelectedText = ",";

                        // Обновляем цвет рамки (валидация)
                        UpdateBorderColor(numericUpDown, inputBorder);

                        Console.WriteLine($"  Точка заменена на запятую. Текст: {innerTextBox.Text}");
                    }

                    return;
                }

                if (isComma)
                {
                    Console.WriteLine($"  Запятая разрешена, будет преобразована в точку");
                    return;
                }

                // Обработка цифр для весового товара
                if ((e.Key >= Key.D0 && e.Key <= Key.D9) || (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad9))
                {
                    int digit = (e.Key >= Key.D0 && e.Key <= Key.D9) ? e.Key - Key.D0 : e.Key - Key.NumPad0;
                    Console.WriteLine($"  Вводится цифра: {digit}, позиция курсора: {caretIndex}");

                    if (isAllTextSelected)
                    {
                        Console.WriteLine($"  Весь текст выделен, разрешаем замену на {digit}");
                        return;
                    }

                    string normalizedText = currentText.Replace(',', '.');
                    int dotIndex = normalizedText.IndexOf('.');

                    if (dotIndex >= 0)
                    {
                        string integerPart = normalizedText.Substring(0, dotIndex);

                        if (caretIndex <= dotIndex)
                        {
                            // 🔹 ЦЕЛАЯ ЧАСТЬ

                            // СЛУЧАЙ: Курсор в начале целой части (перед первым символом)
                            if (caretIndex == 0)
                            {
                                if (digit == 0)
                                {
                                    // Нельзя вставить ноль в начало
                                    Console.WriteLine($"  Блокируем ввод нуля в начало целой части");
                                    ShowInfoToolTip(numericUpDown, "Нельзя вставить ноль перед числом");
                                    StartErrorAnimation(inputBorder, numericUpDown);
                                    e.Handled = true;
                                    return;
                                }
                                else
                                {
                                    // Можно вставить значащую цифру в начало
                                    Console.WriteLine(
                                        $"  Вставка значащей цифры {digit} в начало целой части разрешена");
                                    return;
                                }
                            }

                            // СЛУЧАЙ: Курсор внутри целой части (не в начале и не в конце)
                            if (caretIndex > 0 && caretIndex < dotIndex)
                            {
                                Console.WriteLine($"  Вставка цифры {digit} в середину целой части разрешена");
                                return;
                            }

                            // СЛУЧАЙ: Курсор в конце целой части (перед точкой)
                            if (caretIndex == dotIndex)
                            {
                                if (integerPart == "0")
                                {
                                    // Если целая часть "0" и курсор перед точкой (0|,1)
                                    // Любая вставка создаст "0X," — запрещено!
                                    Console.WriteLine($"  Блокируем вставку между 0 и точкой");
                                    ShowInfoToolTip(numericUpDown, "Выделите ноль для замены");
                                    StartErrorAnimation(inputBorder, numericUpDown);
                                    e.Handled = true;
                                    return;
                                }
                                else
                                {
                                    // Если целая часть не "0", можно добавлять цифры перед точкой
                                    Console.WriteLine($"  Добавление цифры {digit} перед точкой разрешено");
                                    return;
                                }
                            }
                        }
                        else
                        {
                            // 🔹 Дробная часть
                            int digitsAfterDot = normalizedText.Length - dotIndex - 1;

                            // Если курсор после точки
                            if (caretIndex > dotIndex)
                            {
                                // Проверяем, есть ли выделение (замена) или нет (вставка/добавление)
                                bool isReplacing = (selectionStart != selectionEnd);

                                if (digitsAfterDot >= 3)
                                {
                                    // Уже 3 знака после запятой
                                    if (isReplacing)
                                    {
                                        // Разрешаем замену существующих цифр
                                        Console.WriteLine($"  Замена цифры после точки разрешена");
                                        return;
                                    }
                                    else
                                    {
                                        // Вставка или добавление новой цифры — запрещено
                                        Console.WriteLine($"  Блокируем ввод - уже 3 знака после запятой");
                                        ShowErrorToolTip(numericUpDown, "Максимум 3 знака после запятой");
                                        StartErrorAnimation(inputBorder, numericUpDown);
                                        e.Handled = true;
                                        return;
                                    }
                                }
                                else
                                {
                                    // Ещё есть место для новых цифр
                                    Console.WriteLine($"  Цифра после точки разрешена");
                                    return;
                                }
                            }
                        }
                    }
                    else
                    {
                        // 🔹 Нет точки
                        if (digit == 0 && caretIndex == 0 && !string.IsNullOrEmpty(currentText) && currentText != "0")
                        {
                            Console.WriteLine($"  Блокируем ввод нуля в начало числа");
                            ShowErrorToolTip(numericUpDown, "Число не может начинаться с 0");
                            StartErrorAnimation(inputBorder, numericUpDown);
                            e.Handled = true;
                            return;
                        }

                        Console.WriteLine($"  Ввод цифры {digit} без точки разрешен");
                    }

                    return;
                }

                Console.WriteLine($"  Блокируем недопустимый символ для весового товара: {e.Key}");
                e.Handled = true;
                return;
            }

            // В конце метода обновляем цвет рамки
            UpdateBorderColor(numericUpDown, inputBorder);
        }

        private void ShowErrorToolTip(Control control, string message)
        {
            var toolTipContent = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(50, 50, 50)),
                BorderBrush = Brushes.Red, // Красная рамка для ошибок
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(12, 8),
                Child = new TextBlock
                {
                    Text = $"⚠ {message}",
                    Foreground = Brushes.White,
                    FontSize = 16,
                    FontWeight = FontWeight.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 300
                }
            };

            ToolTip.SetTip(control, toolTipContent);
            ToolTip.SetShowDelay(control, 0);
            ToolTip.SetPlacement(control, Avalonia.Controls.PlacementMode.Top);
            ToolTip.SetVerticalOffset(control, -15);
            ToolTip.SetIsOpen(control, true);

            Task.Delay(2500).ContinueWith(_ =>
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ToolTip.SetIsOpen(control, false);
                    ToolTip.SetTip(control, null);
                });
            });
        }

        private void ShowInfoToolTip(Control control, string message)
        {
            var toolTipContent = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(50, 50, 50)),
                BorderBrush = Brushes.DodgerBlue, // Синяя рамка для информации
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(12, 8),
                Child = new TextBlock
                {
                    Text = $"ℹ {message}",
                    Foreground = Brushes.White,
                    FontSize = 16,
                    FontWeight = FontWeight.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    MaxWidth = 300
                }
            };

            ToolTip.SetTip(control, toolTipContent);
            ToolTip.SetShowDelay(control, 0);
            ToolTip.SetPlacement(control, Avalonia.Controls.PlacementMode.Top);
            ToolTip.SetVerticalOffset(control, -15);
            ToolTip.SetIsOpen(control, true);

            Task.Delay(2500).ContinueWith(_ =>
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                {
                    ToolTip.SetIsOpen(control, false);
                    ToolTip.SetTip(control, null);
                });
            });
        }


        private void StartErrorAnimation(Border border, NumericUpDown numericUpDown)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            int tick = 0;
            _activeTimers.Add(timer);

            timer.Tick += (s, e) =>
            {
                if (tick % 2 == 0)
                {
                    border.BorderBrush = Brushes.Red;
                    border.Background = new SolidColorBrush(Color.FromArgb(50, 255, 0, 0));
                }
                else
                {
                    border.BorderBrush = Brushes.Gold;
                    border.Background = new SolidColorBrush(Color.FromArgb(50, 255, 215, 0));
                }

                tick++;
                if (tick >= 6)
                {
                    timer.Stop();
                    // Восстанавливаем цвет на основе актуального значения
                    UpdateBorderColor(numericUpDown, border);
                    _activeTimers.Remove(timer);
                }
            };

            timer.Start();
        }

        private void UpdateBorderColor(NumericUpDown numericUpDown, Border inputBorder)
        {
            // Получаем актуальный текст из внутреннего TextBox
            var innerTextBox = numericUpDown.GetTemplateChildren()
                .OfType<TextBox>()
                .FirstOrDefault(t => t.Name == "PART_TextBox");

            string currentText = innerTextBox?.Text ?? numericUpDown.Text ?? "";

            // Пытаемся распарсить текущий текст
            if (decimal.TryParse(currentText.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture,
                    out decimal val))
            {
                // Проверка на валидное значение
                if (val >= _currentMinValue && val > 0)
                {
                    inputBorder.BorderBrush = Brushes.SteelBlue;
                }
                else
                {
                    inputBorder.BorderBrush = Brushes.Red;
                }
            }
            else
            {
                inputBorder.BorderBrush = Brushes.Red;
            }

            inputBorder.Background = Brushes.AliceBlue;
        }



        ///// <summary>
        ///// Применяет изменения количества
        ///// </summary>
        //private async void ApplyQuantityChanges(ProductItem product, string quantityText, int dataIndex)
        //{
        //    if (int.TryParse(quantityText, out int newQuantity) && newQuantity >= 1 && newQuantity <= 9999)
        //    {
        //        product.Quantity = newQuantity;
        //        RecalculateProductSums(product);
        //        UpdateProductRowInGrid(dataIndex);
        //        UpdateTotalSum();
        //        Console.WriteLine($"✓ Количество товара '{product.Tovar}' изменено на {product.Quantity}");
        //        await write_new_document("0", calculation_of_the_sum_of_the_document().ToString(),
        //                       "0", "0", false, "0", "0", "0", "0");
        //    }
        //    else
        //    {
        //        Console.WriteLine("⚠ Неверное количество товара");
        //    }
        //}

        ///// <summary>
        ///// Корректно позиционирует диалоговое окно
        ///// </summary>
        //private void PositionDialogCorrectly(Window dialog)
        //{
        //    try
        //    {
        //        // Получаем главное окно
        //        var mainWindow = this.FindAncestorOfType<Window>();
        //        if (mainWindow == null) return;

        //        // Получаем экран
        //        var screen = mainWindow.Screens.ScreenFromPoint(mainWindow.Position);
        //        if (screen == null) return;

        //        // Рабочая область экрана
        //        var workingArea = screen.WorkingArea;

        //        // Позиция в центре родительского окна
        //        double targetX = mainWindow.Position.X + (mainWindow.Bounds.Width / 2) - (dialog.Bounds.Width / 2);
        //        double targetY = mainWindow.Position.Y + (mainWindow.Bounds.Height / 2) - (dialog.Bounds.Height / 2);

        //        // Корректируем позицию
        //        if (targetX < workingArea.X) targetX = workingArea.X + 10;
        //        if (targetY < workingArea.Y) targetY = workingArea.Y + 10;
        //        if (targetX + dialog.Bounds.Width > workingArea.Right) targetX = workingArea.Right - dialog.Bounds.Width - 10;
        //        if (targetY + dialog.Bounds.Height > workingArea.Bottom) targetY = workingArea.Bottom - dialog.Bounds.Height - 50;

        //        dialog.Position = new PixelPoint((int)targetX, (int)targetY);
        //        dialog.Topmost = true;
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine($"Ошибка при позиционировании диалога: {ex.Message}");
        //        Dispatcher.UIThread.InvokeAsync(async () =>
        //        {
        //            await MessageBoxHelper.Show($"Ошибка при позиционировании диалога: {ex.Message}", "Позиционировании диалог",
        //                MessageBoxButton.OK, MessageBoxType.Error, this);
        //        });
        //    }
        //}

        #endregion

        private async void InitializeFormData()
        {
            try
            {
                Console.WriteLine("=== Инициализация данных формы ===");

                // Инициализация ComboBox с типами чеков
                if (CheckType != null)
                {
                    CheckType.Items.Clear();
                    CheckType.Items.Add("Продажа");
                    CheckType.Items.Add("Возврат");

                    if (MainStaticClass.Code_right_of_user == 1 && await MainStaticClass.PrintingUsingLibraries() == 1)
                    {
                        CheckType.Items.Add("КоррекцияПродажи");
                    }

                    CheckType.SelectedIndex = 0;
                    Console.WriteLine("✓ CheckType инициализирован");
                }

                if (NumCash != null)
                {
                    NumCash.Text = $"К № {MainStaticClass.CashDeskNumber}";
                    NumCash.Tag = MainStaticClass.CashDeskNumber;
                    Console.WriteLine("✓ NumCash установлен");
                }

                if (date_time_start != null)
                {
                    date_time_start.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
                    Console.WriteLine("✓ date_time_start установлен");
                }

                if (User != null)
                {
                    User.Text = MainStaticClass.Cash_Operator;
                    User.Tag = MainStaticClass.Cash_Operator_Client_Code;
                    Console.WriteLine("✓ User установлен");
                }

                // Обновление общей суммы
                UpdateTotalSum();

                // Если поле date_time_write заполнено, загружаем данные из БД
                if (!string.IsNullOrEmpty(date_time_write))
                {
                    Console.WriteLine($"✓ Поле date_time_write заполнено: {date_time_write}");
                    Console.WriteLine("Вызываем метод загрузки данных из БД...");

                    Dispatcher.UIThread.Post(() =>
                    {
                        try
                        {
                            ToOpenTheWrittenDownDocument();
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"✗ Ошибка при загрузке данных из БД: {ex.Message}");
                            Dispatcher.UIThread.InvokeAsync(async () =>
                            {
                                await MessageBoxHelper.Show($"✗ Ошибка при загрузке данных из БД: {ex.Message}",
                                    "InitializeFormData",
                                    MessageBoxButton.OK, MessageBoxType.Error, this);
                            });
                        }
                    });
                }

                InitializeQrCodeLengths();

                Console.WriteLine("✓ Данные формы инициализированы");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при инициализации данных формы: {ex.Message}");

                await MessageBoxHelper.Show($"✗ Ошибка при инициализации данных формы: {ex.Message}",
                    "Инициализация данных формы",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        private void InitializeQrCodeLengths()
        {
            // Объявите qr_code_lenght как поле класса:
            // private List<int> qr_code_lenght = new List<int>();

            qr_code_lenght.Clear();
            qr_code_lenght.Add(29);
            qr_code_lenght.Add(30);
            qr_code_lenght.Add(31);
            qr_code_lenght.Add(32);
            qr_code_lenght.Add(37);
            qr_code_lenght.Add(40);
            qr_code_lenght.Add(41);
            qr_code_lenght.Add(76);
            qr_code_lenght.Add(83);
            qr_code_lenght.Add(115);
            qr_code_lenght.Add(127);

            Console.WriteLine($"✓ Инициализирован qr_code_lenght: {qr_code_lenght.Count} значений");
        }

        /// <summary>
        /// Фискальная Печать
        /// регистрация продажного чека
        /// </summary>
        /// <param name="pay"></param>
        private async Task<bool> fiscall_print_pay()
        {

            bool result = true;

            if (MainStaticClass.SystemTaxation == 0)
            {
                await MessageBoxHelper.Show(
                    "В константах не определена система налогообложения, печать чеков невозможна", "Проверки настроек",
                    this);
                return false;
            }

            if ((MainStaticClass.SystemTaxation != 3) && (MainStaticClass.SystemTaxation != 5))
            {
                PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                {
                    if (MainStaticClass.GetKithenPrint != "")
                    {
                        //Еще надо проверить форму оплаты, что только наличные 
                        double[] type_payment = await get_cash_on_type_payment();
                        if ((type_payment[1] == 0) && (type_payment[2] == 0))
                        {
                            //kitchen_print(this);
                        }
                    }
                    else
                    {
                        result = await printingUsingLibraries.print_sell_2_or_return_sell(this);
                    }
                }
            }
            else
            {
                //if (print_to_button == 0)
                //{

                //    PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                //    result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);//Если первый печатать без маркировки то очищается буфер в проверенных
                //    result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                //}
                //else if (print_to_button == 1)
                //{                    
                //    if (this.checkBox_to_print_repeatedly_p.IsChecked==true)
                //    {
                //        //await new PrintingUsingLibraries().print_sell_2_3_or_return_sell(this, 1);
                //        PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                //        result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);
                //    }
                //    if (this.checkBox_to_print_repeatedly.IsChecked == true)
                //    {
                //        //await new PrintingUsingLibraries().print_sell_2_3_or_return_sell(this, 0);
                //        PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                //        result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                //    }
                //}
                if (print_to_button == 0)
                {
                    PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();

                    // Печатаем чек с маркировкой (1)
                    result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);

                    // Если чек с маркировкой упал — ВТОРОЙ НЕ ПЕЧАТАЕМ и сразу выходим
                    if (!result) return false;

                    // Печатаем чек без маркировки (0) только если первый успех
                    result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                }
                else if (print_to_button == 1)
                {
                    if (this.checkBox_to_print_repeatedly_p.IsChecked == true)
                    {
                        PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                        result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 1);

                        // Если не удалось напечатать повторно чек с маркировкой — выходим
                        if (!result) return false;
                    }

                    // ВАЖНО: Проверяем, что предыдущая печать была успешна (или её не было)
                    if (result)
                    {
                        if (this.checkBox_to_print_repeatedly.IsChecked == true)
                        {
                            PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                            result = await printingUsingLibraries.print_sell_2_3_or_return_sell(this, 0);
                        }
                    }
                }

                closing = false;
                //this.Close();
            }

            return result;
        }

        /// <summary>
        /// Получение сумм по типам оплаты
        /// 
        /// </summary>
        /// <returns></returns>
        private async Task<double[]> get_cash_on_type_payment()
        {
            double[] result = new double[3];
            result[0] = 0;
            result[1] = 0;
            result[2] = 0;
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                conn.Open();
                string query =
                    "SELECT cash_money, non_cash_money, sertificate_money  FROM checks_header WHERE document_number=" +
                    numdoc;
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    result[0] = Convert.ToDouble(reader.GetDecimal(0));
                    result[1] = Convert.ToDouble(reader.GetDecimal(1));
                    result[2] = Convert.ToDouble(reader.GetDecimal(2));
                }

                reader.Close();
                command.Dispose();
                conn.Close();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Произошли ошибки при получении сумм по типам оплаты" + ex.Message);

                await MessageBoxHelper.Show("Произошли ошибки при получении сумм по типам оплаты" + ex.Message,
                    "get_cash_on_type_payment",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;
        }

        /// <summary>
        /// Устанавливает флаг 
        /// распечатан для налогообложения
        /// по схеме патент
        /// </summary>
        public async void its_print_p(int variant)
        {
            NpgsqlConnection? conn = null;
            NpgsqlCommand? command = null;
            NpgsqlTransaction? trans = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                trans = conn.BeginTransaction();

                string query = "";
                if (variant == 0)
                {
                    query = " UPDATE checks_header   SET its_print=true WHERE document_number=" + numdoc.ToString() +
                            ";" + "UPDATE checks_header SET is_sent = 0 WHERE document_number = " + numdoc.ToString();
                }
                else
                {
                    query = " UPDATE checks_header   SET its_print_p=true WHERE document_number=" + numdoc.ToString() +
                            ";" + "UPDATE checks_header SET is_sent = 0 WHERE document_number = " + numdoc.ToString();
                }

                command = new NpgsqlCommand(query, conn);
                command.Transaction = trans;
                command.ExecuteNonQuery();

                query = " DELETE FROM document_wil_be_printed WHERE document_number=" + numdoc.ToString() +
                        " AND tax_type =" + (MainStaticClass.SystemTaxation + variant).ToString();
                command = new NpgsqlCommand(query, conn);
                command.Transaction = trans;
                command.ExecuteNonQuery();
                trans.Commit();
                command.Dispose();
                conn.Close();

            }
            catch (Exception ex)
            {
                if (trans != null)
                {
                    trans.Rollback();
                }

                await MessageBoxHelper.Show("Ошибка при установке флага распечатан " + ex.Message,
                    "Установка флага распечатан", MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }

                conn?.Dispose();
            }
        }



        /// <summary>
        /// Функция возвращает значение флага напечатан для чека,
        /// при ошибке получения вернется истина
        /// </summary>
        /// <returns></returns>
        public async Task<bool> ItcPrinted()
        {
            NpgsqlConnection? conn = null;
            NpgsqlCommand? command = null;
            bool result = true;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query = "SELECT its_print  FROM checks_header WHERE date_time_write = '" + this.date_time_write +
                               "'";
                command = new NpgsqlCommand(query, conn);
                object? result_query = command.ExecuteScalar();

                if (result_query != DBNull.Value)
                {
                    result = Convert.ToBoolean(result_query);
                }
                else
                {
                    result = false;
                }

                conn.Close();

            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибка при получении флага распечатан " + ex.Message,
                    "Получение флага распечатан", MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;
        }

        /// <summary>
        /// Функция возвращает значение флага напечатан для чека,
        /// при ошибке получения вернется истина
        /// </summary>
        /// <returns></returns>
        public async Task<bool> ItcPrintedP()
        {
            NpgsqlConnection conn = null;
            NpgsqlCommand command = null;
            bool result = true;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query = "SELECT its_print_p  FROM checks_header WHERE date_time_write = '" +
                               this.date_time_write + "'";
                command = new NpgsqlCommand(query, conn);
                object? result_query = command.ExecuteScalar();

                if (result_query != DBNull.Value)
                {
                    result = Convert.ToBoolean(result_query);
                }
                else
                {
                    result = false;
                }

                conn.Close();

            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибка при получении флага распечатан по патенту " + ex.Message);

                await MessageBoxHelper.Show("Ошибка при получении флага распечатан по патенту " + ex.Message,
                    "ItcPrintedP",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;
        }

        private async Task<int> GetItsDeletedDocument()
        {
            int result = 0;

            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query =
                    "SELECT checks_header.its_deleted FROM  checks_header where checks_header.date_time_write='"
                    + date_time_write + "'";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                result = Convert.ToInt16(command.ExecuteScalar());
                conn.Close();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибки при получении признака удаленности документа " + ex.Message);

                await MessageBoxHelper.Show("Ошибки при получении признака удаленности документа " + ex.Message,
                    "GetItsDeletedDocument",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
                result = 1;
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;
        }

        private void UpdateTotalSum()
        {
            try
            {
                decimal totalProducts = _productsData.Sum(p => p.SumAtDiscount);
                decimal totalCertificates = _certificatesData.Sum(c => c.Nominal);
                //decimal total = totalProducts + totalCertificates;

                if (txtB_total_sum != null)
                {
                    txtB_total_sum.Text = totalProducts.ToString("N2"); // total.ToString("N2");
                    Console.WriteLine(
                        $"✓ Общая сумма обновлена: Товары={totalProducts:N2}, Сертификаты={totalCertificates:N2}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при обновлении общей суммы: {ex.Message}");
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Ошибка при обновлении общей суммы: {ex.Message}", "UpdateTotalSum",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
        }

        // Метод для открытия записанного документа (аналог старого метода)
        private void ToOpenTheWrittenDownDocument()
        {
            Console.WriteLine($"=== ToOpenTheWrittenDownDocument начат (date_time_write='{date_time_write}') ===");

            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();

                string query =
                    "SELECT checks_header.client, checks_header.cash_desk_number, checks_header.comment, checks_header.cash, " +
                    " checks_header.remainder,checks_header.date_time_start,checks_header.discount,clients.name AS clients_name ,users.name AS users_name  " +
                    ",tovar.name AS tovar_name , tovar.its_certificate, tovar.its_marked, tovar.fractional," +
                    "checks_table.tovar_code, checks_table.quantity,checks_table.price, checks_table.price_at_a_discount,checks_table.sum, " +
                    " checks_table.sum_at_a_discount,checks_table.action_num_doc,checks_table.action_num_doc1,checks_table.action_num_doc2," +
                    " checks_header.check_type " +
                    " ,characteristic.name AS characteristic_name,checks_header.document_number,checks_header.autor,characteristic.guid,clients.code AS clients_code ," +
                    " checks_header.sertificate_money,checks_header.non_cash_money,checks_header.cash_money,checks_header.bonuses_it_is_counted, " +
                    " checks_header.bonuses_it_is_written_off, " +
                    " checks_table.bonus_standard,checks_table.bonus_promotion,checks_table.promotion_b_mover,checks_table.item_marker,checks_header.requisite," +
                    " checks_header.its_deleted,checks_header.system_taxation,checks_header.guid AS checks_header_guid,checks_header.guid1 AS checks_header_guid," +
                    "payment_by_sbp,checks_header.action_num_doc, " +
                    " checks_header.extra, checks_header.order_state, checks_header.order_id, checks_table.is_added_to_order_on_cash " +
                    
                    " FROM checks_header left join checks_table ON checks_header.document_number=checks_table.document_number " +
                    " left join clients ON checks_header.client  = clients.code " +
                    " left join tovar ON checks_table.tovar_code = tovar.code " +
                    " left join users ON  checks_header.autor = users.code " +
                    " left join characteristic ON  checks_table.characteristic = characteristic.guid " +
                    //" where checks_header.date_time_write='" + date_time_write + "' order by checks_table.numstr;";
                    " where checks_header.date_time_write = '" + date_time_write + "' AND checks_header.document_number = " + numdoc.ToString() + " order by checks_table.numstr; ";

                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                bool header_fill = false;

                // Очищаем существующие данные перед загрузкой новых
                _productsData.Clear();
                _certificatesData.Clear(); // Также очищаем сертификаты
                _productsCurrentRow = 1; // Сбрасываем счетчик строк для товаров

                Console.WriteLine("Чтение данных из БД...");

                while (reader.Read())
                {
                    if (!header_fill)
                    {
                        // Заполнение заголовка документа
                        this.guid = reader["checks_header_guid"].ToString();
                        //this.guid1 = reader["checks_header_guid"].ToString();
                        this.Client.Tag = reader["client"].ToString();
                        this.Client.Text = reader["clients_name"].ToString();
                        this.User.Text = reader["users_name"].ToString();
                        this.txtB_cash_money.Text = reader["cash_money"].ToString();
                        this.txtB_non_cash_money.Text = reader["non_cash_money"].ToString();
                        this.txtB_sertificate_money.Text = reader["sertificate_money"].ToString();
                        this.txtB_bonus_money.Text = reader["bonuses_it_is_written_off"].ToString();
                        this.numdoc = Convert.ToInt64(reader["document_number"]);
                        this.txtB_num_doc.Text = this.numdoc.ToString();
                        this.checkBox_payment_by_sbp.IsChecked = Convert.ToBoolean(reader["payment_by_sbp"]);
                        this.Extra = Convert.ToBoolean(reader["extra"]);

                        // ==== Интернет-заказ ====
                        this.OrderState = (OrderState)Convert.ToInt16(reader["order_state"]);
                        this.OrderId = reader["order_id"] == DBNull.Value ? 0L : Convert.ToInt64(reader["order_id"]);

                        if (this.OrderState == OrderState.Waiting)
                        {                            
                            this.date_time_start.Text = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"); // время открытия — в поле
                        }

                        if (CheckType != null)
                        {
                            this.CheckType.SelectedIndex = Convert.ToInt16(reader["check_type"]);
                        }

                        header_fill = true;
                        Console.WriteLine("✓ Заголовок документа заполнен");
                    }

                    // Получаем цену со скидкой
                    decimal priceAtDiscount = Convert.ToDecimal(reader["price_at_a_discount"]);
                    
                    bool isCertificate = reader["its_certificate"] != DBNull.Value
                                         && Convert.ToBoolean(reader["its_certificate"]);
                    bool isMarked      = reader["its_marked"] != DBNull.Value
                                         && Convert.ToBoolean(reader["its_marked"]);
                    bool isFractional  = reader["fractional"] != DBNull.Value
                                         && Convert.ToBoolean(reader["fractional"]);

                    // Проверяем, является ли строка сертификатом (цена со скидкой < 0)
                    if (priceAtDiscount < 0)
                    {
                        // Добавляем в сертификаты
                        var certificateItem = new CertificateItem
                        {
                            Code = reader["tovar_code"].ToString(),
                            Certificate = reader["tovar_name"].ToString().Trim(),
                            Nominal = Math.Abs(priceAtDiscount), // Берем абсолютное значение (неминус)
                            Barcode = reader["item_marker"].ToString().Replace("vasya2021", "'").Trim()
                        };

                        _certificatesData.Add(certificateItem);
                        Console.WriteLine(
                            $"Добавлен сертификат: {certificateItem.Certificate} (Код: {certificateItem.Code}, Номинал: {certificateItem.Nominal})");
                    }
                    else
                    {
                        // Добавляем данные в Grid товаров
                        var productItem = new ProductItem
                        {
                            Code = Convert.ToInt32(reader["tovar_code"]),
                            Tovar = reader["tovar_name"].ToString().Trim(),
                            Quantity = Convert.ToDecimal(reader["quantity"]),
                            Price = Convert.ToDecimal(reader["price"]),
                            PriceAtDiscount = priceAtDiscount, // Используем уже полученное значение
                            Sum = Convert.ToDecimal(reader["sum"]),
                            SumAtDiscount = Convert.ToDecimal(reader["sum_at_a_discount"]),
                            Action = Convert.ToInt32(reader["action_num_doc"]),
                            Gift = Convert.ToInt32(reader["action_num_doc1"]),
                            Action2 = Convert.ToInt32(reader["action_num_doc2"]),
                            Mark = reader["item_marker"].ToString().Replace("vasya2021", "'").Trim(),
                            IsAddedToOrderOnCash = Convert.ToBoolean(reader["is_added_to_order_on_cash"]), 
                            IsSertificate  = isCertificate,
                            IsMarked      = isMarked,
                            IsFractional  = isFractional
                        };

                        _productsData.Add(productItem);
                        Console.WriteLine(
                            $"Добавлена запись в товары: {productItem.Tovar} (Код: {productItem.Code}, Цена: {productItem.Price})");
                    }
                }

                reader.Close();
                Console.WriteLine(
                    $"✓ Прочитано из БД: {_productsData.Count} товаров, {_certificatesData.Count} сертификатов");

                // Обновляем Grid товаров (УБИРАЕМ ПЕРЕСОЗДАНИЕ - просто обновляем данные)
                if (_productsTableGrid != null && _productsScrollViewer != null && _tabProducts != null)
                {
                    Console.WriteLine("Обновление данных Grid товаров...");

                    // НЕ очищаем Grid и не пересоздаем колонки!
                    // Просто очищаем старые строки с данными (начиная со строки 1, так как строка 0 - заголовки)

                    // 1. Удаляем все строки данных (кроме заголовков)
                    while (_productsTableGrid.RowDefinitions.Count > 1)
                    {
                        _productsTableGrid.RowDefinitions.RemoveAt(_productsTableGrid.RowDefinitions.Count - 1);
                    }

                    // 2. Удаляем все элементы кроме заголовков (строки с данными и Border строк)
                    var elementsToRemove = new List<Control>();
                    foreach (Control child in _productsTableGrid.Children)
                    {
                        if (Grid.GetRow(child) > 0) // Все что ниже строки 0 (заголовки)
                        {
                            elementsToRemove.Add(child);
                        }
                    }

                    foreach (var element in elementsToRemove)
                    {
                        _productsTableGrid.Children.Remove(element);
                    }

                    // 3. Сбрасываем счетчик строк
                    _productsCurrentRow = 0;

                    // 4. Добавляем новые данные в существующий Grid с новыми параметрами
                    AddProductsGridRows(_productsTableGrid, ref _productsCurrentRow, _productsData);

                    Console.WriteLine($"✓ Данные Grid товаров обновлены: {_productsData.Count} записей");

                    // 5. Автоматически выделяем первую строку после загрузки данных
                    if (_productsData.Count > 0)
                    {
                        SelectProductRow(0);

                        // Устанавливаем фокус на таблицу товаров
                        Dispatcher.UIThread.Post(() => { _productsScrollViewer?.Focus(); },
                            DispatcherPriority.Background);
                    }
                }
                else
                {
                    Console.WriteLine("⚠ Grid товаров не инициализирован, создаем новый...");
                    // Если Grid еще не создан (маловероятно), создаем его
                    CreateProductsGrid();
                }

                // Обновляем Grid сертификатов
                if (_certificatesTableGrid != null && _certificatesScrollViewer != null && _tabCertificates != null)
                {
                    Console.WriteLine("Обновление данных Grid сертификатов...");

                    // 1. Удаляем все строки данных (кроме заголовков)
                    while (_certificatesTableGrid.RowDefinitions.Count > 1)
                    {
                        _certificatesTableGrid.RowDefinitions.RemoveAt(_certificatesTableGrid.RowDefinitions.Count - 1);
                    }

                    // 2. Удаляем все элементы кроме заголовков
                    var elementsToRemove = new List<Control>();
                    foreach (Control child in _certificatesTableGrid.Children)
                    {
                        if (Grid.GetRow(child) > 0)
                        {
                            elementsToRemove.Add(child);
                        }
                    }

                    foreach (var element in elementsToRemove)
                    {
                        _certificatesTableGrid.Children.Remove(element);
                    }

                    // 3. Сбрасываем счетчик строк
                    _certificatesCurrentRow = 1;

                    // 4. Добавляем новые данные
                    AddCertificatesGridRows(_certificatesTableGrid, ref _certificatesCurrentRow, _certificatesData);

                    Console.WriteLine($"✓ Данные Grid сертификатов обновлены: {_certificatesData.Count} записей");
                }

                // Обновляем общую сумму
                UpdateTotalSum();
                //IsNewCheck = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Общая ошибка в ToOpenTheWrittenDownDocument: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
                Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show($"✗ Общая ошибка в ToOpenTheWrittenDownDocument: {ex.Message}",
                        "ToOpenTheWrittenDownDocument",
                        MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
            finally
            {
                if (conn != null && conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                    Console.WriteLine("✓ Соединение с БД закрыто");
                }
            }

            Console.WriteLine("=== ToOpenTheWrittenDownDocument завершен ===");
        }

        #region Публичные методы для совместимости

        //public void CloseForm()
        //{
        //    Closed?.Invoke(this, EventArgs.Empty);
        //}

        #endregion




        //private Int64 get_new_number_document()
        //{
        //    NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
        //    conn.Open();
        //    NpgsqlCommand command = new NpgsqlCommand();
        //    command.Connection = conn;
        //    //            command.CommandText = "SELECT COUNT(*) FROM checks_header";
        //    command.CommandText = "SELECT nextval('checks_header_document_number_seq'::regclass);";
        //    Int64 result = Convert.ToInt64(command.ExecuteScalar());
        //    conn.Close();
        //    MainStaticClass.write_event_in_log(" Получение номера для нового документа ", "Документ чек", result.ToString());
        //    return result;
        //}

        private async Task<Int64> get_new_number_document()
        {
            try
            {
                using (var conn = MainStaticClass.NpgsqlConn())
                {
                    conn.ConnectionString += ";Timeout=3";
                    conn.Open();

                    using (var command = new NpgsqlCommand(
                               "SELECT nextval('checks_header_document_number_seq'::regclass);",
                               conn))
                    {
                        command.CommandTimeout = 3;
                        var result = command.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            Int64 number = Convert.ToInt64(result);
                            MainStaticClass.write_event_in_log(" Получение номера документа",
                                "Успешно", number.ToString());
                            return number;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MainStaticClass.write_event_in_log(" ОШИБКА получения номера документа",
                    ex.GetType().Name, ex.Message);
                Console.WriteLine($"✗ {ex.Message}");
                await MessageBoxHelper.Show(ex.Message, "Ошибка при получении номера",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }

            return -1;
        }


        private async void set_sale_disburse_button()
        {
            //if ((!itsnew) && (itc_printed()))
            if (!IsNewCheck) //Если документ не новый он для чтения и там ничего менять нельзя
            {
                return;
            }

            //if (MainStaticClass.SelfServiceKiosk == 1)
            //{
            //    this.client.Text = "";
            //    this.client.Tag = "";
            //}
            //else
            //{ 
            if (this.check_type.SelectedIndex == 1)
            {
                if (client.Tag != null)
                {
                    if (client.Tag.ToString().Trim() !=
                        "") //Выбрана дисконтная карта, тип документа изенен быть не может
                    {
                        await MessageBoxHelper.Show(" Выбрана дисконтная карта, тип документа изменен быть не может ",
                            "Проверки ввода", MessageBoxButton.OK, MessageBoxType.Error, this);
                        this.check_type.SelectedIndex = 0;
                        return;
                    }
                }
            }
            //}
        }

        private async void check_type_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (IsNewCheck)
            {
                this.check_type.IsEnabled = false;
                if (check_type.SelectedIndex > 0)
                {
                    if (_productsData.Count > 0)
                    {
                        await MessageBoxHelper.Show("Тип чека необходимо выбирать перед добавлением строк",
                            "Выбор типа чека", MessageBoxButton.OK, MessageBoxType.Warning, this);
                        return;
                    }

                    BtnFillOnSales.IsVisible = true;
                    NumSales.IsVisible = true;
                    //if (MainStaticClass.Code_right_of_user != 1)
                    //{
                    //inputbarcode.Enabled = false;
                    txtB_search_product.IsEnabled = false;
                    //client_barcode.IsEnabled = false;
                    //txtB_client_phone.Enabled = false;
                    //}
                }
            }

            set_sale_disburse_button();
        }


        private void enable_print()
        {
            if ((MainStaticClass.SystemTaxation != 3) && (MainStaticClass.SystemTaxation != 5))
            {
                checkBox_to_print_repeatedly.IsEnabled = true;
                checkBox_to_print_repeatedly_p.IsEnabled = false;
            }
            else
            {
                int _checkBox_to_print_repeatedly_ = 0;
                int _checkBox_to_print_repeatedly_p_ = 0;

                foreach (ProductItem productItem in _productsData)
                {
                    if (productItem.Mark.Trim().Length > 14)
                    {
                        _checkBox_to_print_repeatedly_p_ = 1; //Здесь путаница, печатать не маркировку 
                    }
                    else
                    {
                        _checkBox_to_print_repeatedly_ = 1; //Здесь путаница, печатать маркировку 
                    }

                    if ((_checkBox_to_print_repeatedly_ == 1) && (_checkBox_to_print_repeatedly_p_ == 1))
                    {
                        break;
                    }
                }

                if (_checkBox_to_print_repeatedly_ == 1)
                {
                    checkBox_to_print_repeatedly.IsEnabled = true;
                }

                if (_checkBox_to_print_repeatedly_p_ == 1)
                {
                    checkBox_to_print_repeatedly_p.IsEnabled = true;
                }
            }
        }

        public void SetCertificatesFromPay(List<InputSertificates.CertificateItem> certificatesFromPay)
        {
            if (certificatesFromPay == null || certificatesFromPay.Count == 0)
            {
                _certificatesData.Clear();
                return;
            }

            _certificatesData.Clear();

            foreach (var cert in certificatesFromPay)
            {
                // Конвертируем из InputSertificates.CertificateItem в Cash_check.CertificateItem
                var certificateItem = new CertificateItem
                {
                    Code = cert.Code,
                    Certificate = cert.Name, // Название сертификата
                    Nominal = cert.Amount,
                    Barcode = cert.Barcode
                };

                _certificatesData.Add(certificateItem);
            }

            // Обновляем Grid сертификатов если нужно
            //RefreshCertificatesGrid();
        }

        public async Task InsertIncidentRecordAsync(string tovar, string quantity, string type_of_operation,
            string reason)
        {
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                conn.Open();
                string query = "INSERT INTO deleted_items(" +
                               "num_doc," +
                               "num_cash," +
                               "date_time_start," +
                               "date_time_action," +
                               "tovar," +
                               "quantity," +
                               "type_of_operation," +
                               "guid," +
                               "autor," +
                               "reason)	VALUES(" +
                               numdoc.ToString() + "," +
                               num_cash.Tag.ToString() + ",'" +
                               date_time_start.Text.Replace("Чек", "").Trim() + "','" +
                               DateTime.Now.ToString("yyy-MM-dd HH:mm:ss") + "'," +
                               tovar.ToString() + "," +
                               quantity.ToString().Replace(",", ".") + "," +
                               type_of_operation + ",'" +
                               guid + "','" +
                               MainStaticClass.CashOperatorInn + "','" +
                               reason + "');";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                command.ExecuteNonQuery();
                command.Dispose();
                conn.Close();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show(" insert_incident_record " + ex.Message, "InsertIncidentRecordAsync",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }
        }

        private async Task<int> get_its_deleted_document()
        {
            int result = 0;

            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query =
                    "SELECT checks_header.its_deleted FROM  checks_header where checks_header.date_time_write='"
                    + date_time_write + "'";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                result = Convert.ToInt16(command.ExecuteScalar());
                conn.Close();
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибки при получении признака удаленности документа " + ex.Message,
                    "get_its_deleted_document",
                    MessageBoxButton.OK, MessageBoxType.Error, this);
                result = 1;
            }
            finally
            {
                if (conn?.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return result;

        }
    }
}