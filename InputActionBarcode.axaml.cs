using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Cash8Avalon
{

    public enum DialogResult
    {
        None = 0,
        OK = 1,
        Cancel = 2,
        Abort = 3,
        Retry = 4,
        Ignore = 5,
        Yes = 6,
        No = 7
    }


    /// <summary>
    /// Строка подсказки: код карты и/или телефон + имя клиента.
    /// Класс объявлен на уровне namespace (public), чтобы на него могла
    /// ссылаться разметка: x:DataType="local:PhoneSuggestion" в DataTemplate.
    /// </summary>
    public sealed class PhoneSuggestion
    {
        public string Code { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty; // уже без хвостовых пробелов character(100)

        /// <summary>Что подставить в поле ввода: телефон (начинается с 9) или код карты.</summary>
        public string Value => !string.IsNullOrWhiteSpace(Phone) && Phone.StartsWith("9") ? Phone : Code;

        public override string ToString() => (Value + "  " + Name).TrimEnd();

        public int Hits { get; set; }   // сколько раз карточку брали в этом магазине

        // для показа серым в строке подсказки (пусто, если карточка ни разу не использовалась)
        public string DisplayHits
        {
            get
            {
                if (Hits <= 0) return "";
                int n = Hits % 100, d = n % 10;
                if (n >= 11 && n <= 14) return Hits + " раз";
                if (d == 1) return Hits + " раз";
                if (d >= 2 && d <= 4) return Hits + " раза";
                return Hits + " раз";
            }
        }
    }


    public partial class InputActionBarcode : BaseWindow
    {
        // Объявляем поля для элементов управления
        private TextBox? _inputBarcodeTextBox;
        private TextBlock? _authorizationTextBlock;

        public event EventHandler<string>? BarcodeEntered;

        public string EnteredBarcode => _inputBarcodeTextBox?.Text?.Trim() ?? string.Empty;
        //public string EnteredBarcode = "";

        //public bool? DialogResult { get; private set; } // ← ДОБАВЬТЕ ЭТО

        /*Тип вызова этой формы
         * 1.Вызов для ввода акционного штрихкода (штрихкод акции)
         * 2.Вызов для ввода акционного штрихкода (штрихкод товара когда подарок)
         * 3.Вызов для ввода 
         * 4.Вызов для ввода штрихкода продавца консультанта
         * 5.вызов для ввод 4 последних цифр телефона 
         * 6.вызов для ввода QR - кода маркера товара
         * 7.вызов для ввода кода карты/телефона клиента (с подсказками по мере ввода)
         */
        public Cash_check caller = null;
        //public ProcessingOfActions caller2 = null;
        //public VerifyActions caller3 = null;
        public DataTable dtCopy = null;

        public int call_type = 0;
        public int count = 0;
        public int num_doc = 0; //номер акционного документа по которому выдается подарок
        public int mode = 0;//Это для акционных подарков когда перебирается основная dt тогда нужна другая dt,эта переменная показывает в какую dt вставлять строки

        // ================== ПОДСКАЗКИ КЛИЕНТА (call_type == 7) ==================
        // Поиск на сервере по префиксу (LIKE 'префикс%') — база ничего не грузит
        // в память кассы. Список показывается, только когда по префиксу остаётся
        // не больше SuggestLimit совпадений.
        private const int SuggestMinDigits = 5;    // с какой длины ввода начинать запросы
        private const int SuggestLimit = 200;       // показываем список, только если совпадений <= этого числа
        private const int SuggestDebounceMs = 300; // пауза после последней нажатой клавиши перед запросом

        private ListBox? _suggestionList;
        private DispatcherTimer? _suggestTimer;
        private int _suggestRequestId = 0;         // защита от устаревших ответов (кассир печатает быстрее, чем БД отвечает)
        private bool _updatingTextFromSuggestion = false; // чтобы TextChanged не перезапускал поиск при подстановке выбранной строки

        /// <summary>Строка подсказки: код карты и/или телефон + имя клиента.</summary>
        // САМ КЛАСС PhoneSuggestion ПЕРЕНЕСЁН НА УРОВЕНЬ NAMESPACE (выше, после
        // enum DialogResult): x:DataType в разметке не может ссылаться на
        // private-вложенный класс.

        //System.Windows.Forms.Timer input_barcode_timer = null;
        //DialogResult dialogResult = DialogResult.None;

        public InputActionBarcode()
        {
            InitializeComponent();

            // Инициализируем элементы после загрузки XAML
            InitializeControls();

            // Таймер дебаунса подсказок: запрос в базу летит только после паузы
            // в SuggestDebounceMs после последней нажатой клавиши
            _suggestTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(SuggestDebounceMs)
            };
            _suggestTimer.Tick += SuggestTimer_Tick;

            // Устанавливаем позицию окна
            //Position = new PixelPoint(332, 99);

            // Подписываемся на события
            SubscribeToEvents();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }



        protected virtual void OnBarcodeEntered(string barcode)
        {
            BarcodeEntered?.Invoke(this, barcode);
        }

        private void InitializeControls()
        {
            // Находим элементы по имени из XAML
            _inputBarcodeTextBox = this.FindControl<TextBox>("inputBarcodeTextBox");
            _authorizationTextBlock = this.FindControl<TextBlock>("authorizationTextBlock");
            _suggestionList = this.FindControl<ListBox>("SuggestionList");

            if (_inputBarcodeTextBox == null)
            {
                Console.WriteLine("Ошибка: TextBox inputBarcodeTextBox не найден!");
            }

            if (_authorizationTextBlock == null)
            {
                Console.WriteLine("Ошибка: TextBlock authorizationTextBlock не найден!");
            }

            if (_suggestionList == null)
            {
                Console.WriteLine("Ошибка: ListBox SuggestionList не найден!");
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e); // ← ЭТА СТРОКА ДОБАВЛЕНА (ВАЖНО!)

            if (e.Key == Key.Escape)
            {
                this.DialogResult = false;
                this.Close();
                e.Handled = true;
            }
        }

        private void SubscribeToEvents()
        {
            // Подписываемся на события загрузки окна
            Loaded += OnWindowLoaded;

            // При закрытии окна останавливаем таймер и отбрасываем летящий запрос
            Closed += OnWindowClosedForSuggest;

            // Подписываемся на события TextBox
            if (_inputBarcodeTextBox != null)
            {
                _inputBarcodeTextBox.KeyDown += InputBarcodeTextBox_KeyDown;

                // Подсказки: следим за вводом
                _inputBarcodeTextBox.TextChanged += OnSuggestTextChanged;

                // Стрелки/Enter/Esc перехватываем ТУННЕЛЕМ: у TextBox свои class-обработчики
                // на стрелки (движение каретки), обычная подписка KeyDown их бы не увидела.
                // Тот же приём, что в Cash_checks для глобальных клавиш.
                _inputBarcodeTextBox.AddHandler(InputElement.KeyDownEvent, OnSuggestKeyDown, RoutingStrategies.Tunnel);
            }

            // Двойной клик по строке подсказки = выбрать клиента
            if (_suggestionList != null)
            {
                _suggestionList.DoubleTapped += OnSuggestionDoubleTapped;
            }
        }

        private void OnWindowLoaded(object? sender, RoutedEventArgs e)
        {
            // Устанавливаем фокус на TextBox после загрузки окна
            _inputBarcodeTextBox?.Focus();

            if (call_type == 1)
            {
                _authorizationTextBlock.Text = "Введите штрихкод(промокод), включающий акцию";
                _inputBarcodeTextBox.MaxLength = 13;
            }
            else if (call_type == 2)
            {
                _authorizationTextBlock.Text = "Введите штрихкод подарка";
                _inputBarcodeTextBox.MaxLength = 13;
            }
            else if (call_type == 3)
            {
                _authorizationTextBlock.Text = "Введите штрихкод администратора";
                _inputBarcodeTextBox.MaxLength = 13;
            }
            else if (call_type == 4)
            {
                //authorization.Text = "Введите штрихкод продавца";
                //input_barcode_timer = new System.Windows.Forms.Timer();
                //input_barcode_timer.Interval = 700;
                //this.input_barcode_timer.Tick += new EventHandler(input_barcode_timer_Tick);
                //this.input_barcode.MouseUp += new MouseEventHandler(input_barcode_MouseUp);
                //this.input_barcode.MaxLength = 13;
            }
            else if (call_type == 5)
            {
                _authorizationTextBlock.Text = "Введите последние 4 цифры номера телефона";
                _inputBarcodeTextBox.MaxLength = 4;
            }
            else if (call_type == 6)
            {
                _authorizationTextBlock.Text = " Просканируйте код маркировки. Отказ - Esc ";
                //this.input_barcode.MaxLength = 100;
            }
            else if (call_type == 7) // Ввод клиента
            {
                _authorizationTextBlock.Text = "Введите код карты (10 символов) или номер телефона (13 символов без +7)";
                _inputBarcodeTextBox.MaxLength = 13;
                // Список подсказок раздувает окно вниз (окно растёт от левого верхнего
                // угла, поле ввода остаётся на месте) — снимаем лимит высоты 200
                this.MaxHeight = 560;
            }
        }


        private async void InputBarcodeTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (call_type == 1)
            {
                //Cash_check parent = ((Cash_check)this.Parent);

                if (e.Key == Key.Enter)
                {
                    //if (caller3 != null)//проверка акций
                    //{
                    //    //if (!(caller3.check_action(_inputBarcodeTextBox.Text)))
                    //    //{
                    //    //    await MessageBox.Show("Акция с таким штрихкодом не найдена");
                    //    //}
                    //    //else
                    //    //{
                    //    //    if (caller3.action_barcode_list.IndexOf(_inputBarcodeTextBox.Text) == -1)
                    //    //    {
                    //    //        caller3.action_barcode_list.Add(_inputBarcodeTextBox.Text);//Для обычных акций
                    //    //    }
                    //    //}

                    //}

                    //    this.Close();
                    //}
                    //else if (e.Key == Key.Escape)
                    //{
                    //    if (call_type == 1)
                    //    {
                    //        caller.inpun_action_barcode = false;
                    //    }
                    //    //this.Close();
                    //    // Закрываем окно с результатом false (отмена)
                    //    Close(false);
                    //    e.Handled = true;
                    // Или используем безопасное закрытие с сохранением результата
                    e.Handled = true;

                    // Закрываем с результатом true
                    CloseWithResult(true);
                }
            }
            else if (call_type == 2)//После сообщения о подарке ввод штрихкода товара
            {
                //    //Cash_check parent = ((Cash_check)this.Parent);
                if (e.Key == Key.Enter)
                {
                    if (caller != null)
                    {
                        //caller.find_barcode_or_code_in_tovar_action(this._inputBarcodeTextBox.Text, count, true, num_doc);
                    }
                    else
                    {
                        //            //if (dtCopy == null)
                        //            //{
                        //            //caller2.find_barcode_or_code_in_tovar_action_dt(this.input_barcode.Text, count, true, num_doc, mode);
                        //            //}
                        //            //else
                        //            //{
                        //            caller2.find_barcode_or_code_in_tovar_action_dt(this._inputBarcodeTextBox.Text, count, true, num_doc, mode, dtCopy);
                        //            //}
                    }

                    //        this.Close();
                    //    }
                    //}
                    //else if (call_type == 3)//Проверка на удаление документа
                    //{
                    //    if (e.KeyChar == 13)
                    //    {
                    //        caller.inpun_action_barcode = false;
                    //        this.Close();
                    //    }
                    //}
                    //else if (call_type == 5)//Проверка на 4 последние цифры телефона 
                    //{
                    //    //if (e.KeyChar != 13)
                    //    //{
                    //    //    //MessageBox.Show("необходимо ввести 4 цифры ");
                    //    //    return;
                    //    //}
                    //    //if (input_barcode.Text.Trim().Length < 4)
                    //    //{
                    //    //    await MessageBox.Show("Необходимо ввести 4 цифры ");
                    //    //    return;
                    //    //}
                    //    //int result = 0;
                    //    //string client = caller.client.Tag.ToString();
                    //    //NpgsqlConnection conn = MainStaticClass.NpgsqlConn();

                    //    //try
                    //    //{
                    //    //    conn.Open();
                    //    //    string query = "SELECT COUNT(*) FROM clients where right(phone, 4)='" + input_barcode.Text + "' AND code='" + caller.client.Tag.ToString() + "'";
                    //    //    NpgsqlCommand command = new NpgsqlCommand(query, conn);
                    //    //    result = Convert.ToInt16(command.ExecuteScalar());
                    //    //    conn.Close();
                    //    //}
                    //    //catch (NpgsqlException ex)
                    //    //{
                    //    //    await MessageBox.Show("Ошибка при проверке номера телефона " + ex.Message);
                    //    //}
                    //    //catch (Exception ex)
                    //    //{
                    //    //    await MessageBox.Show("Ошибка при проверке номера телефона " + ex.Message);
                    //    //}
                    //    //finally
                    //    //{
                    //    //    if (conn.State == ConnectionState.Open)
                    //    //    {
                    //    //        conn.Close();
                    //    //    }
                    //    //}
                    //    //if (result != 1)
                    //    //{
                    //    //    await MessageBox.Show("Введенные цифры не верны");
                    //    //    _inputBarcodeTextBox.Text = "";
                    //    //    if (MainStaticClass.ckeck_failed_input_phone_on_client(caller.client.Tag.ToString()) > 2)
                    //    //    {
                    //    //        await MessageBox.Show("Вы превысили число попыток(3) ввести последние 4 цифры номера телефона");
                    //    //        this.Close();
                    //    //    }
                    //    //    insert_record_failed_input_phone();
                    //    //}
                    //    //else
                    //    //{
                    //    //    this.DialogResult = DialogResult.OK;
                    //    //    this.Close();
                }
            }
            else if (call_type == 6)//Проверка на длину кода маркировки
            {
                if (e.Key != Key.Enter)
                {
                    return;
                }
                //длина строки маркера не должна быть меньше 31 символов
                if (_inputBarcodeTextBox.Text.Trim().Length < 14)
                {
                    await MessageBox.Show("Длина строки кода маркера меньше 14 символа, это ошибка !!! ", "Проверка штрихкода", MessageBoxButton.OK, MessageBoxType.Error, this as Window);
                    _inputBarcodeTextBox.Text = "";
                    return;
                }
                /////////////////////////////////////////////////ЭТО НАДО ВСЕ ПРОВЕРИТЬ !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
                //Здесь проверяем, на отсутствие символов кириллицы
                //Regex reg = new Regex(@"^([^а-яА-Я]+)$");
                //System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(e.KeyChar.ToString(), "[а-яА-Я]");
                Regex reg = new Regex("[а-яА-ЯёЁ]");
                if (reg.IsMatch(_inputBarcodeTextBox.Text.Trim()))
                {
                    await MessageBox.Show("Обнаружены кириллические символы,ПЕРЕКЛЮЧИТЕ ЯЗЫК ВВОДА НА АНГЛИЙСКИЙ И ПОВТОРИТЕ ВВОД КОДА МАРКИРОВКИ ЕЩЕ РАЗ", "Проверка ввода кода маркировки", MessageBoxButton.OK, MessageBoxType.Error, this as Window);
                    _inputBarcodeTextBox.Text = "";
                    return;
                }

                //this.DialogResult = true;
                //this.Close();
                e.Handled = true;
                CloseWithResult(true);
            }
            else if (call_type == 7)
            {
                // ВАЖНО: Enter с выбранной строкой подсказки перехватывается раньше,
                // туннельным обработчиком OnSuggestKeyDown (там сразу ApplySuggestion).
                // Сюда управление доходит только если список скрыт или ничего не выбрано.
                if (e.Key == Key.Enter)
                {
                    Console.WriteLine("Нажатие Enter в форме ввода кода/телефона клиента");
                    string code = _inputBarcodeTextBox?.Text?.Trim() ?? "";

                    if (string.IsNullOrEmpty(code))
                    {
                        await MessageBox.Show("Введите код клиента");
                        return;
                    }

                    if (code.Length != 10 && code.Length != 13)
                    {
                        await MessageBox.Show("Код должен содержать 10 или 13 символов");
                        _inputBarcodeTextBox?.SelectAll();
                        return;
                    }

                    //// Проверяем, если телефон должен начинаться с 9
                    //if (code.Length != 13 && !code.StartsWith("9"))
                    //{
                    //    await MessageBox.Show("Номер телефона должен начинаться с 9");
                    //    _inputBarcodeTextBox?.SelectAll();
                    //    return;
                    //}

                    // Устанавливаем введенный код в публичное свойство
                    // EnteredBarcode - это свойство с геттером, которое возвращает значение из TextBox
                    // Нам нужно сохранить значение перед закрытием, так как после закрытия TextBox может быть недоступен

                    // Лучше добавить поле для хранения введенного значения:
                    // private string _enteredBarcode;
                    // public string EnteredBarcode => _enteredBarcode;

                    // Или используем безопасное закрытие с сохранением результата
                    e.Handled = true;

                    // Закрываем с результатом true
                    CloseWithResult(true);

                    Console.WriteLine($"Форма успешно закрывается, был введен код: {code}");
                }
            }

            //if (e.Key == Key.Escape)
            //{
            //    if (call_type == 1)
            //    {
            //        caller.inpun_action_barcode = false;
            //    }
            //    //this.Close();
            //    // Закрываем окно с результатом false (отмена)
            //    Close(false);
            //    e.Handled = true;
            //}

            //else if (e.KeyChar == 27)
            //{
            //    if (call_type == 1)
            //    {
            //        caller.inpun_action_barcode = false;
            //    }
            //    this.Close();
            //}

        }


        // ================== МЕХАНИКА ПОДСКАЗОК (call_type == 7) ==================

        /// <summary>Кассир печатает — перезапускаем таймер дебаунса.</summary>
        private void OnSuggestTextChanged(object? sender, TextChangedEventArgs e)
        {
            if (call_type != 7 || _suggestTimer == null) return;
            if (_updatingTextFromSuggestion) return; // текст подставлен программно — это не ввод

            string text = _inputBarcodeTextBox?.Text?.Trim() ?? "";

            if (text.Length < SuggestMinDigits)
            {
                // Мало цифр — совпадений будут тысячи, список не нужен
                _suggestTimer.Stop();
                HideSuggestions();
                return;
            }

            // Ждём паузы после последней клавиши, чтобы не долбить базу на каждый символ
            _suggestTimer.Stop();
            _suggestTimer.Start();
        }

        /// <summary>Пауза после ввода истекла — ищем совпадения в базе.</summary>
        private void SuggestTimer_Tick(object? sender, EventArgs e)
        {
            _suggestTimer?.Stop();
            _ = RunSuggestQueryAsync();
        }

        /// <summary>
        /// Асинхронно запрашивает совпадения и показывает список, только если
        /// ответ актуален (текст не изменился, пока летел запрос) и совпадений
        /// не больше SuggestLimit.
        /// </summary>
        private async Task RunSuggestQueryAsync()
        {
            if (call_type != 7 || _inputBarcodeTextBox == null) return;

            string prefix = _inputBarcodeTextBox.Text.Trim();
            if (prefix.Length < SuggestMinDigits)
            {
                HideSuggestions();
                return;
            }

            int myId = ++_suggestRequestId; // номер этого запроса

            List<PhoneSuggestion> found;
            try
            {
                // База работает в фоне — интерфейс кассы не замирает
                found = await Task.Run(() => QuerySuggestions(prefix, SuggestLimit + 1));
            }
            catch (Exception ex)
            {
                // Ошибку поиска не показываем кассиру диалогом — просто пишем в консоль
                Console.WriteLine("[Suggest] ошибка запроса подсказок: " + ex.Message);
                HideSuggestions();
                return;
            }

            // Пока летел запрос, текст изменили или окно закрыли — ответ устарел
            if (myId != _suggestRequestId) return;
            if (call_type != 7 || _inputBarcodeTextBox == null) return;
            if (_inputBarcodeTextBox.Text.Trim() != prefix) return;

            ShowSuggestions(found, prefix);
        }

        // ===== Настройки автокомплита =====
        // С какой длины префикса показываем частые карточки (этап 1)
        private const int MinLenPopular = 4;
        // С какой длины префикса включается полный поиск по всем клиентам (этап 2)
        private const int MinLenFull = 6;
        // Сколько самых частых карточек участвует в этапе 1
        private const int PopularTop = 2000;

        private static List<PhoneSuggestion> QuerySuggestions(string prefix, int limit)
        {
            // вызывающий код передаёт limit = 11: последняя строка - детектор "совпадений больше 10"
            int maxShown = limit - 1;   // 10

            var result = new List<PhoneSuggestion>();
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                conn.Open();

                // ---------- Этап 1: частые карточки из client_usage ----------
                // Внутренний LIMIT PopularTop берёт только самые используемые карточки,
                // поэтому запрос быстрый при любой длине ввода, даже на 2 млн клиентов
                if (prefix.Length >= MinLenPopular)
                {
                    string sqlPopular =
                        "SELECT c.name, c.code, c.phone, u.use_count AS hits " +
                        "FROM (SELECT * FROM public.client_usage " +
                        "      ORDER BY use_count DESC, last_use_date DESC NULLS LAST " +
                        "      LIMIT " + PopularTop + ") u " +
                        "JOIN public.clients c ON c.code = u.code " +
                        "WHERE c.its_work = 1 AND (c.phone LIKE @p OR c.code LIKE @p) " +
                        "ORDER BY u.use_count DESC, u.last_use_date DESC NULLS LAST, c.code " +
                        "LIMIT " + limit;

                    using (var command = new NpgsqlCommand(sqlPopular, conn))
                    {
                        command.Parameters.AddWithValue("@p", prefix + "%");
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                result.Add(new PhoneSuggestion
                                {
                                    Phone = reader["phone"] == DBNull.Value ? "" : reader["phone"].ToString().Trim(),
                                    Name = reader["name"] == DBNull.Value ? "" : reader["name"].ToString().Trim(),
                                    Code = reader["code"] == DBNull.Value ? "" : reader["code"].ToString().Trim(),
                                    Hits = Convert.ToInt32(reader["hits"])
                                });
                            }
                        }
                    }
                }

                // ---------- Этап 2: полный поиск по всем клиентам ----------
                if (prefix.Length >= MinLenFull)
                {
                    var full = new List<PhoneSuggestion>();

                    string sql =
                        "SELECT c.name, c.code, c.phone, COALESCE(u.use_count, 0) AS hits " +
                        "FROM public.clients c " +
                        "LEFT JOIN public.client_usage u ON u.code = c.code " +
                        "WHERE c.its_work = 1 AND (c.phone LIKE @p OR c.code LIKE @p) " +
                        "ORDER BY COALESCE(u.use_count, 0) DESC, u.last_use_date DESC NULLS LAST, c.code " +
                        "LIMIT " + limit;

                    using (var command = new NpgsqlCommand(sql, conn))
                    {
                        command.Parameters.AddWithValue("@p", prefix + "%");
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                full.Add(new PhoneSuggestion
                                {
                                    Phone = reader["phone"] == DBNull.Value ? "" : reader["phone"].ToString().Trim(),
                                    Name = reader["name"] == DBNull.Value ? "" : reader["name"].ToString().Trim(),
                                    Code = reader["code"] == DBNull.Value ? "" : reader["code"].ToString().Trim(),
                                    Hits = Convert.ToInt32(reader["hits"])
                                });
                            }
                        }
                    }

                    if (full.Count > maxShown)
                    {
                        // Совпадений больше 10: полный список не показываем,
                        // остаются только частые карточки (они уже в result)
                    }
                    else
                    {
                        // Дополняем частые остальными совпадениями, без дублей по коду
                        var seenCodes = new HashSet<string>();
                        foreach (PhoneSuggestion p in result) seenCodes.Add(p.Code);

                        foreach (PhoneSuggestion s in full)
                        {
                            if (seenCodes.Add(s.Code))
                            {
                                result.Add(s);
                            }
                        }
                    }
                }

                // На экран выводим не больше 10 строк
                if (result.Count > maxShown)
                {
                    result.RemoveRange(maxShown, result.Count - maxShown);
                }
            }
            finally
            {
                conn.Close();
            }

            return result;
        }




        /// <summary>
        /// Показываем список ТОЛЬКО если совпадений не больше SuggestLimit —
        /// как и хотели: подсказка появляется, когда по мере ввода номеров
        /// осталось мало.
        /// </summary>
        private void ShowSuggestions(List<PhoneSuggestion> items, string prefix)
        {
            if (_suggestionList == null) return;

            if (items == null || items.Count == 0)
            {
                HideSuggestions();
                Console.WriteLine("[Suggest] совпадений нет: " + prefix);
                return;
            }

            if (items.Count > SuggestLimit)
            {
                // Совпадений ещё много (>10) — список не показываем, кассир продолжает набор
                HideSuggestions();
                Console.WriteLine("[Suggest] совпадений больше " + SuggestLimit + ", ждём продолжения ввода: " + prefix);
                return;
            }

            // Avalonia 12: свойство Items только для чтения — задаём ItemsSource
            _suggestionList.ItemsSource = items;
            _suggestionList.SelectedIndex = -1;
            _suggestionList.IsVisible = true;
            Console.WriteLine("[Suggest] показано " + items.Count + " подсказок для \"" + prefix + "\"");
        }

        /// <summary>Скрыть и очистить список подсказок.</summary>
        private void HideSuggestions()
        {
            if (_suggestionList != null && _suggestionList.IsVisible)
            {
                _suggestionList.IsVisible = false;
                _suggestionList.ItemsSource = null; // Avalonia 12: Items read-only
                _suggestionList.SelectedIndex = -1;
            }
        }

        /// <summary>
        /// Клавиши при открытом списке. Туннельный обработчик: срабатывает ДО
        /// встроенных обработчиков TextBox, поэтому стрелки не двигают каретку,
        /// а Enter не доходит до валидации ввода.
        /// </summary>
        private void OnSuggestKeyDown(object? sender, KeyEventArgs e)
        {
            if (call_type != 7 || _suggestionList == null || !_suggestionList.IsVisible) return;

            int count = _suggestionList.ItemCount;
            if (count <= 0) return;

            switch (e.Key)
            {
                case Key.Down:
                    {
                        int next = _suggestionList.SelectedIndex + 1;
                        if (next >= count) next = 0; // по кругу
                        _suggestionList.SelectedIndex = next;
                        _suggestionList.ScrollIntoView(_suggestionList.SelectedItem);
                        e.Handled = true;
                    }
                    break;

                case Key.Up:
                    {
                        int prev = _suggestionList.SelectedIndex - 1;
                        if (prev < -1) prev = count - 1; // по кругу
                        _suggestionList.SelectedIndex = prev;
                        _suggestionList.ScrollIntoView(_suggestionList.SelectedItem);
                        e.Handled = true;
                    }
                    break;

                case Key.Escape:
                    // Первый Esc закрывает только список (окно остаётся открытым),
                    // второй Esc дойдёт до OnKeyDown и закроет окно
                    HideSuggestions();
                    e.Handled = true;
                    break;

                case Key.Enter:
                    // Выбрана строка — подтверждаем клиента; иначе Enter пойдёт
                    // дальше в InputBarcodeTextBox_KeyDown (обычная валидация)
                    if (_suggestionList.SelectedItem is PhoneSuggestion selected)
                    {
                        ApplySuggestion(selected);
                        e.Handled = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// Применить выбранную подсказку: подставить номер и, если длина
        /// стандартная (10 или 13), сразу подтвердить — путь дальше ровно тот же,
        /// что при ручном вводе и Enter (ProcessClientDiscount в Cash_check).
        /// </summary>
        private void ApplySuggestion(PhoneSuggestion item)
        {
            if (item == null || _inputBarcodeTextBox == null) return;

            HideSuggestions();

            string value = item.Value;

            _updatingTextFromSuggestion = true; // TextChanged не должен запустить новый поиск
            _inputBarcodeTextBox.Text = value;
            _updatingTextFromSuggestion = false;
            _inputBarcodeTextBox.CaretIndex = value.Length;

            Console.WriteLine("[Suggest] выбран клиент: " + value + " / " + item.Name);

            if (value.Length == 10 || value.Length == 13)
            {
                // Стандартная длина — сразу закрываем окно с результатом,
                // Cash_check получит номер через EnteredBarcode как обычно
                CloseWithResult(true);
            }
            else
            {
                // Нестандартная длина — оставляем окно открытым, кассир проверит
                // и нажмёт Enter (тогда увидит штатное сообщение про 10/13 символов)
                _inputBarcodeTextBox.Focus();
            }
        }

        /// <summary>Двойной клик/двойной тап по строке = выбрать клиента.</summary>
        private void OnSuggestionDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (_suggestionList?.SelectedItem is PhoneSuggestion selected)
            {
                ApplySuggestion(selected);
                e.Handled = true;
            }
        }

        /// <summary>Окно закрывается — останавливаем таймер и забываем летящий запрос.</summary>
        private void OnWindowClosedForSuggest(object? sender, EventArgs e)
        {
            _suggestTimer?.Stop();
            _suggestRequestId++; // ответ, который прилетит после закрытия, будет отброшен
            HideSuggestions();
        }

        private void ProcessBarcode()
        {
            if (_inputBarcodeTextBox == null) return;

            string barcode = _inputBarcodeTextBox.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(barcode))
            {
                // Можно показать сообщение об ошибке
                return;
            }

            // Вызываем событие
            OnBarcodeEntered(barcode);

            // Очищаем поле и возвращаем фокус
            _inputBarcodeTextBox.Text = string.Empty;
            _inputBarcodeTextBox.Focus();
        }

        // Свойство для получения введенного штрихкода


        // Метод для очистки поля ввода
        public void ClearInput()
        {
            if (_inputBarcodeTextBox != null)
            {
                _inputBarcodeTextBox.Text = string.Empty;
                _inputBarcodeTextBox.Focus();
            }
        }

        //// Метод для установки позиции окна
        //public void SetPosition(int x, int y)
        //{
        //    Position = new PixelPoint(x, y);
        //}

        // Метод для изменения текста авторизации
        public void SetAuthorizationMessage(string message)
        {
            if (_authorizationTextBlock != null)
            {
                _authorizationTextBlock.Text = message;
            }
        }

        // Событие для передачи результата


        // Метод для установки фокуса на поле ввода
        public void FocusInputField()
        {
            _inputBarcodeTextBox?.Focus();
        }
    }
}
