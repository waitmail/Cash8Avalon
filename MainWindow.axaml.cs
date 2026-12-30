//using Avalonia;
//using Avalonia.Controls;
//using Avalonia.Controls.ApplicationLifetimes;
//using Avalonia.Input;
//using Avalonia.Layout;
//using Avalonia.Markup.Xaml;
//using Avalonia.Media;
//using Avalonia.Threading;
//using Avalonia.VisualTree;
//using Cash8Avalon.ViewModels;
//using Newtonsoft.Json;
//using Npgsql;
//using System;
//using System.Collections.Generic;
//using System.Data;
//using System.Diagnostics;
//using System.IO;
//using System.Linq;
//using System.Threading;
//using System.Threading.Tasks;


//namespace Cash8Avalon
//{
//    public partial class MainWindow : Window
//    {
//        private DispatcherTimer _unloadingTimer;
//        private MainViewModel _viewModel;
//        private bool _isReallyClosing = false;

//        // ✅ Пункт 1: Флаг для защиты от доступа к уничтоженному UI
//        private bool _isDisposed = false;

//        private CancellationTokenSource _lifetimeCts;
//        // ✅ ДОБАВЬТЕ ЭТО ПОЛЕ для защиты от повторного запуска
//        private bool _isClosingInProgress = false;

//        private bool _isGetUsersStarted = false;

//        public MainWindow()
//        {
//            InitializeComponent();
//            _lifetimeCts = new CancellationTokenSource();
//            InitializeUnloadingTimer();

//            _viewModel = new MainViewModel();
//            DataContext = _viewModel;

//            this.Closing += MainWindow_Closing;
//            // ✅ Пункт 2: Подписываемся на событие закрытия для финальной очистки
//            this.Closed += MainWindow_Closed;
//        }

//        /// <summary>
//        /// Безопасный показ сообщения. Защита от гонки состояний при закрытии окна.
//        /// </summary>
//        private async Task ShowSafeMessage(string message, string title,
//            MessageBoxButton buttons = MessageBoxButton.OK,
//            MessageBoxType type = MessageBoxType.Info)
//        {
//            // 1. Проверка, что окно живое
//            if (_isDisposed || !this.IsVisible) return;

//            try
//            {
//                // 2. Передаем this как владельца (решает проблему фокуса)
//                await MessageBoxHelper.Show(message, title, buttons, type, this);
//            }
//            catch (ObjectDisposedException)
//            {
//                // Игнорируем, если окно уничтожилось в момент показа
//                Console.WriteLine("[UI] Попытка показать MessageBox на уничтоженном окне.");
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[UI] Ошибка при показе MessageBox: {ex.Message}");
//            }
//        }

//        // ✅ Пункт 2: Реализация метода финальной очистки        
//        private void MainWindow_Closed(object? sender, EventArgs e)
//        {
//            Console.WriteLine("[MainWindow] Финальная очистка (Closed)");

//            // Отписываемся, чтобы избежать повторных вызовов
//            this.Closed -= MainWindow_Closed;
//            // ✅ Закрываем соединение с ККТ АТОЛ
//            // Вызываем СИНХРОННО и до остальной очистки: процесс не должен завершиться,
//            // пока libfptr не освободил USB-устройство
//            try
//            {
//                MainStaticClass.CloseFn(); // подставьте ваш класс, где живёт IFptr
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[MainWindow] Ошибка закрытия ККТ: {ex.Message}");
//            }

//            // ✅ Очищаем DataContext для помощи GC
//            this.DataContext = null;

//            // Обнуляем ссылки для GC
//            _viewModel = null;
//            _lifetimeCts = null;
//            _unloadingTimer = null;
//            Environment.Exit(0);
//            Console.WriteLine("[MainWindow] Все ресурсы освобождены");
//        }

//        //private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
//        //{
//        //    // ✅ 1. Защита от повторного нажатия (Решает проблему "цикла")
//        //    if (_isClosingInProgress)
//        //    {
//        //        e.Cancel = true; // Отменяем попытку закрыть повторно, пока идет процесс
//        //        return;
//        //    }

//        //    if (_isReallyClosing) return;

//        //    // ✅ 2. Устанавливаем флаг и блокируем интерфейс сразу
//        //    _isClosingInProgress = true;
//        //    e.Cancel = true;
//        //    this.IsEnabled = false; // Блокируем главное окно, чтобы пользователь не кликал по нему

//        //    _unloadingTimer?.Stop();

//        //    // 3. Окно ожидания — общий SplashProgress (та же заставка, что при старте программы)
//        //    var waitSplash = new SplashProgress(new SplashProgressOptions
//        //    {
//        //        Title = "Завершение работы",
//        //        HeaderText = "Завершение работы...",
//        //        // ✅ Текст нейтральный, чтобы не пугать пользователя, если сеть отвалится
//        //        InitialMessage = "Идёт отправка данных на сервер.\nПожалуйста, подождите...",
//        //        AccentHex = "#2196F3",
//        //        AccentBackgroundHex = "#E3F2FD",
//        //        Decorations = WindowDecorations.BorderOnly,
//        //        ShowShadow = false,
//        //        ShowDoneState = false,
//        //        ResultHoldMs = 0
//        //    });

//        //    // ✅ Показываем окно ожидания поверх заблокированного главного окна
//        //    waitSplash.Show(this);

//        //    var stopwatch = new Stopwatch();
//        //    stopwatch.Start();

//        //    // ✅ Закрываем остальные окна (Cash_check и т.д.)
//        //    await Dispatcher.UIThread.InvokeAsync(() =>
//        //    {
//        //        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
//        //        {
//        //            // Закрываем все окна, кроме главного и окна ожидания
//        //            var windowsToClose = desktopLifetime.Windows.Where(w => w != this && w != waitSplash.Window && w.IsVisible).ToList();
//        //            foreach (var win in windowsToClose) { try { win.Close(); } catch { } }
//        //        }
//        //    }, DispatcherPriority.Background);

//        //    // Даем время на закрытие дочерних окон
//        //    await Task.Delay(100);

//        //    // 4. ВЫГРУЗКА ДАННЫХ (с жестким таймаутом)
//        //    try
//        //    {
//        //        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Начало выгрузки...");

//        //        // ✅ Запускаем задачу выгрузки, НЕ ожидая её (нет await).
//        //        // Используем _lifetimeCts.Token, чтобы можно было послать сигнал отмены.
//        //        // 1. Создаем объект для передачи прогресса (обновляет текст в окне ожидания)
//        //        var progress = waitSplash.CreateProgress();

//        //        // 2. Передаем progress вторым аргументом!
//        //        var unloadTask = PerformUnloadAsync(_lifetimeCts.Token, progress);

//        //        // ✅ Запускаем таймер "нетерпения" (25 секунд)
//        //        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(25));

//        //        // ✅ Ждем: кто закончится первым? Задача или Таймер?
//        //        var completedTask = await Task.WhenAny(unloadTask, timeoutTask);

//        //        if (completedTask == timeoutTask)
//        //        {
//        //            // Сработал таймер! Прошло 25 секунд.
//        //            Console.WriteLine($"⚠ Таймаут! Выгрузка не успела завершиться за 25 сек. Принудительное закрытие.");
//        //            MainStaticClass.WriteRecordErrorLog("Таймаут выгрузки (25 сек). Приложение закрыто принудительно.", "MainWindow_Closing", 0, MainStaticClass.CashDeskNumber, "Timeout");

//        //            // Просим задачу остановиться
//        //            if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
//        //            {
//        //                _lifetimeCts.Cancel();
//        //            }

//        //            // ✅ ИСПРАВЛЕНИЕ: "Наблюдаем" за брошенной задачей, чтобы не потерять ошибку
//        //            _ = unloadTask.ContinueWith(t =>
//        //            {
//        //                if (t.IsFaulted && t.Exception?.InnerException is not OperationCanceledException)
//        //                {
//        //                    Console.WriteLine($"[Background] Ошибка выгрузки: {t.Exception?.InnerException?.Message}");
//        //                    MainStaticClass.WriteRecordErrorLog(t.Exception?.InnerException, 0, MainStaticClass.CashDeskNumber, "UnloadAsync (background)");
//        //                }
//        //            }, TaskScheduler.Default);
//        //        }
//        //        else
//        //        {
//        //            // Задача завершилась РАНЬШЕ таймера (успех или ошибка внутри задачи)
//        //            // Теперь проверяем, не упала ли она с ошибкой
//        //            try
//        //            {
//        //                await unloadTask; // Получаем результат (или исключение)
//        //                Console.WriteLine($"✓ Выгрузка завершена успешно за {stopwatch.Elapsed.TotalSeconds:F1} сек");
//        //            }
//        //            catch (Exception ex)
//        //            {
//        //                Console.WriteLine($"✗ Ошибка выгрузки: {ex.Message}");
//        //                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка выгрузки при закрытии приложения");
//        //            }
//        //        }
//        //    }
//        //    catch (Exception ex)
//        //    {
//        //        // Общая ошибка (например, при создании задач)
//        //        Console.WriteLine($"✗ Критическая ошибка в блоке закрытия: {ex.Message}");
//        //    }
//        //    finally
//        //    {
//        //        // 5. Финальная очистка
//        //        stopwatch.Stop();

//        //        // Заставка закрывается вместе со своим таймером и анимацией
//        //        waitSplash.CloseSplash();

//        //        if (_unloadingTimer != null)
//        //        {
//        //            _unloadingTimer.Tick -= UnloadingTimer_Tick;
//        //        }

//        //        if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
//        //        {
//        //            _lifetimeCts.Cancel();
//        //        }

//        //        if (MainStaticClass.MainWindow == this)
//        //        {
//        //            MainStaticClass.MainWindow = null;
//        //        }

//        //        _isDisposed = true;

//        //        _lifetimeCts?.Dispose();
//        //    }

//        //    // ✅ Снимаем обработчик и закрываем окно
//        //    _isReallyClosing = true;
//        //    this.Closing -= MainWindow_Closing;
//        //    this.Close();
//        //}

//        private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
//        {
//            // ✅ 1. Защита от повторного нажатия (Решает проблему "цикла")
//            if (_isClosingInProgress)
//            {
//                e.Cancel = true; // Отменяем попытку закрыть повторно, пока идет процесс
//                return;
//            }

//            if (_isReallyClosing) return;

//            // ✅ 2. Устанавливаем флаг и блокируем интерфейс сразу
//            _isClosingInProgress = true;
//            e.Cancel = true;
//            this.IsEnabled = false; // Блокируем главное окно, чтобы пользователь не кликал по нему

//            _unloadingTimer?.Stop();

//            // 3. Окно ожидания — общий SplashProgress (та же заставка, что при старте программы)
//            var waitSplash = new SplashProgress(new SplashProgressOptions
//            {
//                Title = "Завершение работы",
//                HeaderText = "Завершение работы...",
//                // ✅ Текст нейтральный, чтобы не пугать пользователя, если сеть отвалится
//                InitialMessage = "Идёт отправка данных на сервер.\nПожалуйста, подождите...",
//                AccentHex = "#2196F3",
//                AccentBackgroundHex = "#E3F2FD",
//                Decorations = Avalonia.Controls.WindowDecorations.BorderOnly,
//                ShowShadow = false,
//                ShowDoneState = false,
//                ResultHoldMs = 0
//            });

//            // ✅ Показываем окно ожидания поверх заблокированного главного окна
//            waitSplash.Show(this);

//            var stopwatch = new Stopwatch();
//            stopwatch.Start();

//            // ✅ Закрываем остальные окна (Cash_check и т.д.)
//            await Dispatcher.UIThread.InvokeAsync(() =>
//            {
//                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
//                {
//                    // Закрываем все окна, кроме главного и окна ожидания
//                    var windowsToClose = desktopLifetime.Windows.Where(w => w != this && w != waitSplash.Window && w.IsVisible).ToList();
//                    foreach (var win in windowsToClose) { try { win.Close(); } catch { } }
//                }
//            }, DispatcherPriority.Background);

//            // Даем время на закрытие дочерних окон
//            await Task.Delay(100);

//            // 4. ВЫГРУЗКА ДАННЫХ (с жестким таймаутом)
//            try
//            {
//                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Начало выгрузки...");

//                // ✅ Запускаем задачу выгрузки, НЕ ожидая её (нет await).
//                // Используем _lifetimeCts.Token, чтобы можно было послать сигнал отмены.
//                // 1. Создаем объект для передачи прогресса (обновляет текст в окне ожидания)
//                var progress = waitSplash.CreateProgress();

//                // 2. Передаем progress вторым аргументом!
//                var unloadTask = PerformUnloadAsync(_lifetimeCts.Token, progress);

//                // ✅ Запускаем таймер "нетерпения" (25 секунд)
//                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(25));

//                // ✅ Ждем: кто закончится первым? Задача или Таймер?
//                var completedTask = await Task.WhenAny(unloadTask, timeoutTask);

//                if (completedTask == timeoutTask)
//                {
//                    // Сработал таймер! Прошло 25 секунд.
//                    Console.WriteLine($"⚠ Таймаут! Выгрузка не успела завершиться за 25 сек. Принудительное закрытие.");
//                    MainStaticClass.WriteRecordErrorLog("Таймаут выгрузки (25 сек). Приложение закрыто принудительно.", "MainWindow_Closing", 0, MainStaticClass.CashDeskNumber, "Timeout");

//                    // Просим задачу остановиться
//                    if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
//                    {
//                        _lifetimeCts.Cancel();
//                    }

//                    // ✅ ИСПРАВЛЕНИЕ: "Наблюдаем" за брошенной задачей, чтобы не потерять ошибку
//                    _ = unloadTask.ContinueWith(t =>
//                    {
//                        if (t.IsFaulted && t.Exception?.InnerException is not OperationCanceledException)
//                        {
//                            Console.WriteLine($"[Background] Ошибка выгрузки: {t.Exception?.InnerException?.Message}");
//                            MainStaticClass.WriteRecordErrorLog(t.Exception?.InnerException, 0, MainStaticClass.CashDeskNumber, "UnloadAsync (background)");
//                        }
//                    }, TaskScheduler.Default);
//                }
//                else
//                {
//                    // Задача завершилась РАНЬШЕ таймера (успех или ошибка внутри задачи)
//                    // Теперь проверяем, не упала ли она с ошибкой
//                    try
//                    {
//                        await unloadTask; // Получаем результат (или исключение)
//                        Console.WriteLine($"✓ Выгрузка завершена успешно за {stopwatch.Elapsed.TotalSeconds:F1} сек");
//                    }
//                    catch (Exception ex)
//                    {
//                        Console.WriteLine($"✗ Ошибка выгрузки: {ex.Message}");
//                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка выгрузки при закрытии приложения");
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                // Общая ошибка (например, при создании задач)
//                Console.WriteLine($"✗ Критическая ошибка в блоке закрытия: {ex.Message}");
//            }
//            finally
//            {
//                // 5. Финальная очистка
//                stopwatch.Stop();

//                // Заставка закрывается вместе со своим таймером и анимацией
//                waitSplash.CloseSplash();

//                if (_unloadingTimer != null)
//                {
//                    _unloadingTimer.Tick -= UnloadingTimer_Tick;
//                }

//                if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
//                {
//                    _lifetimeCts.Cancel();
//                }

//                if (MainStaticClass.MainWindow == this)
//                {
//                    MainStaticClass.MainWindow = null;
//                }

//                _isDisposed = true;

//                _lifetimeCts?.Dispose();
//            }

//            // ✅ Снимаем обработчик и закрываем окно
//            _isReallyClosing = true;
//            this.Closing -= MainWindow_Closing;
//            this.Close();
//        }

//        private void InitializeUnloadingTimer()
//        {
//            _unloadingTimer = new DispatcherTimer
//            {
//                Interval = TimeSpan.FromMinutes(5)
//            };
//            _unloadingTimer.Tick += UnloadingTimer_Tick;
//        }

//        private void CreateDefaultSettingsFile(string filePath)
//        {
//            string defaultSettings = @"[ip адрес сервера]
//                127.0.0.1
//                [имя базы данных]
//                Cash_Place
//                [сервисный пароль]
//                1
//                [порт сервера]
//                5432
//                [пароль postgres]
//                a123456789
//                [пользователь postgres]
//                postgres";

//            MainStaticClass.EncryptData(filePath, defaultSettings);
//        }

//        /// <summary>
//        /// Показывает окно обновления и возвращает результат
//        /// </summary>
//        /// <returns>True — обновление успешно, False — отменено/ошибка</returns>
//        private async Task<bool> ShowUpdateWindowModalAsync(bool show_phone)
//        {
//            try
//            {
//                var updateWindow = new LoadProgramFromInternet
//                {
//                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
//                    show_phone = show_phone
//                };

//                // ✅ Всегда используем ShowDialog — окно уже показано
//                bool result = await updateWindow.ShowDialog(this);
//                Console.WriteLine($"[Update] Результат: {result}");
//                return result;
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"✗ Ошибка при показе окна обновления: {ex.Message}");
//                return false;
//            }
//        }

//        public async Task UpdateChecksIfDateValidAsync()
//        {

//            // 1. Проверяем условие: если СЕГОДНЯ меньше 01.07.2026
//            DateTime limitDate = new DateTime(2026, 7, 17);

//            if (DateTime.Today >= limitDate)
//            {
//                Console.WriteLine("Текущая дата больше или равна 17.07.2026. Запрос не выполняется.");
//                return;
//            }

//            // Дата в формате ISO (YYYY-MM-DD) — самый безопасный способ передачи даты в PostgreSQL
//            DateTime targetDate = new DateTime(2026, 6, 25);

//            string sqlQuery = @"
//            UPDATE public.checks_header 
//                SET is_sent = 0, 
//                its_print_p = true 
//            WHERE date_time_write >= @targetDate
//                AND extra = true 
//                AND its_print = true 
//                AND its_print_p IS NULL";

//            try
//            {
//                using (var connection = MainStaticClass.NpgsqlConn())
//                {
//                    await connection.OpenAsync();

//                    using (var command = new NpgsqlCommand(sqlQuery, connection))
//                    {
//                        command.Parameters.AddWithValue("@targetDate", targetDate);

//                        int rowsAffected = await command.ExecuteNonQueryAsync();
//                        Console.WriteLine($"Запрос успешно выполнен. Обновлено строк: {rowsAffected}");
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Ошибка при выполнении запроса: {ex.Message}");
//                // Здесь можно добавить логирование ошибки
//            }
//        }


//        // ============================================================
//        // ЗАПУСК ПРИЛОЖЕНИЯ: КОНВЕЙЕР ШАГОВ
//        // ============================================================
//        // Каждый шаг — отдельный метод с одной ответственностью.
//        // RunStartupPipelineAsync управляет порядком и досрочным прерыванием запуска.
//        // ============================================================

//        protected override async void OnOpened(EventArgs e)
//        {
//            MainStaticClass.MainWindow = this;

//            try
//            {
//                await RunStartupPipelineAsync(e);
//            }
//            catch (Exception ex)
//            {
//                // ✅ Защита async void: необработанное исключение больше не уронит приложение
//                Console.WriteLine($"✗ Критическая ошибка OnOpened: {ex.Message}");
//                if (!_isDisposed)
//                {
//                    await Task.Delay(150);
//                    await ShowSafeMessage($"✗ Критическая ошибка: {ex.Message}", "Старт программы", MessageBoxButton.OK, MessageBoxType.Error);
//                    this.Close();
//                }
//            }
//        }

//        /// <summary>
//        /// Последовательность шагов запуска. Любой шаг может прервать конвейер.
//        /// Порядок и точки возврата сохранены 1:1 с прежним методом OnOpened.
//        /// </summary>
//        private async Task RunStartupPipelineAsync(EventArgs e)
//        {
//            // Шаг 1. Геометрия окна (максимизация, Linux-хак с Topmost)
//            await ApplyWindowLayoutAsync();

//            // Шаг 2. Проверка свободного места на диске
//            await CheckDiskSpaceAsync();
//            if (_isDisposed) return;

//            // Шаг 3. Файл настроек и загрузка конфигурации
//            await EnsureSettingsFileAsync();
//            await LoadConfigurationAsync(e);
//            if (_isDisposed) return;

//            // Шаг 4. Проверка обновлений (false — запуск прерван: обновились или окно закрыто)
//            if (!await CheckForUpdatesAsync()) return;

//            // Шаг 5. Синхронизация пользователей
//            string usersSyncStatus = await SyncUsersAsync();
//            if (_isDisposed) return;

//            // Шаг 6. Авторизация
//            bool loginSuccess = await AuthorizeAsync(usersSyncStatus);
//            if (_isDisposed) return;

//            // Шаг 7. ⚡ СРАЗУ после ввода пароля открываем окно списка чеков.
//            // В самом открытии — ни одного обращения к БД и ФН.
//            // Все прежние проверки (заголовок, БД, ФН, CDN, меню) уходят в фоновую задачу.
//            if (loginSuccess)
//            {
//                OpenChecksListFast();
//                _ = RunDeferredPostLoginChecksAsync();
//            }
//            else
//            {
//                this.Close();
//            }

//            // Бывший Шаг 8 (синхронизация времени) перенесён в RunDeferredPostLoginChecksAsync,
//            // чтобы UI-поток оставался свободным для отрисовки списка чеков.
//        }

//        /// <summary>
//        /// Шаг 1. Размеры окна: максимизация + Linux-хак с Topmost.
//        /// </summary>
//        private async Task ApplyWindowLayoutAsync()
//        {
//            await Task.Delay(50);

//            if (OperatingSystem.IsLinux())
//            {
//                this.WindowState = WindowState.Maximized;
//                var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
//                if (screen != null)
//                {
//                    this.Width = screen.WorkingArea.Width;
//                    this.Height = screen.WorkingArea.Height;
//                    this.Position = new PixelPoint(0, 0);
//                }
//                this.Topmost = true;
//                await Task.Delay(50);
//                this.Topmost = false;
//            }
//            else
//            {
//                this.WindowState = WindowState.Maximized;
//            }
//        }

//        /// <summary>
//        /// Шаг 2. Проверка свободного места на диске (универсально: Windows + Linux).
//        /// </summary>
//        private async Task CheckDiskSpaceAsync()
//        {
//            try
//            {
//                string basePath = AppDomain.CurrentDomain.BaseDirectory;
//                // В Windows вернет "C:\", в Linux вернет "/"
//                string rootPath = Path.GetPathRoot(basePath) ?? Path.DirectorySeparatorChar.ToString();

//                var drive = new DriveInfo(rootPath);

//                // 5 ГБ в байтах
//                long minRequiredBytes = 5L * 1024 * 1024 * 1024;
//                long freeBytes = drive.AvailableFreeSpace;

//                if (freeBytes < minRequiredBytes)
//                {
//                    double freeGb = freeBytes / (1024.0 * 1024.0 * 1024.0);
//                    string warningMsg = $"ВНИМАНИЕ!\n" +
//                                        $"НАПИШИТЕ ЗАЯВКУ В ИТ ОТДЕЛ!\n" +
//                                        $"На диске, где установлена программа ({rootPath}), критически мало свободного места.\n" +
//                                        $"Осталось: {freeGb:F2} ГБ (Рекомендуемый минимум: 5 ГБ).\n\n" +
//                                        $"Нехватка места может привести к повреждению базы данных, ошибкам записи логов и сбоям синхронизации!\n" +
//                                        $"Пожалуйста, освободите место на диске.";

//                    if (_isDisposed) return;
//                    await Task.Delay(50);
//                    await ShowSafeMessage(warningMsg, "Критически мало свободного места", MessageBoxButton.OK, MessageBoxType.Warning);
//                }
//                else
//                {
//                    double freeGb = freeBytes / (1024.0 * 1024.0 * 1024.0);
//                    Console.WriteLine($"✓ Проверка диска пройдена. Свободно на {rootPath}: {freeGb:F2} ГБ");
//                }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[WARNING] Не удалось проверить свободное место на диске: {ex.Message}");
//            }
//        }

//        /// <summary>
//        /// Шаг 3a. Если файла настроек нет — создаем дефолтный и предупреждаем пользователя.
//        /// </summary>
//        private async Task EnsureSettingsFileAsync()
//        {
//            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting.gaa");
//            if (!File.Exists(configPath))
//            {
//                CreateDefaultSettingsFile(configPath);
//                if (_isDisposed) return;
//                await ShowSafeMessage($"Не обнаружен файл Setting.gaa...", "Проверка файлов настроек", MessageBoxButton.OK, MessageBoxType.Error);
//                await Task.Delay(100);
//            }
//        }

//        /// <summary>
//        /// Шаг 3b. Загрузка конфигурации и начальное состояние меню.
//        /// </summary>
//        private async Task LoadConfigurationAsync(EventArgs e)
//        {
//            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting.gaa");

//            Console.WriteLine($"Загружаем конфигурацию из: {configPath}");
//            MainStaticClass.loadConfig(configPath);
//            base.OnOpened(e);
//            UpdateMenuVisibility(0);

//            await Task.Delay(50);
//        }

//        /// <summary>
//        /// Шаг 4. Проверка обновлений через окно-заставку.
//        /// Возвращает false, если запуск нужно прервать (окно закрыто или обновление успешно установлено).
//        /// </summary>
//        private async Task<bool> CheckForUpdatesAsync()
//        {
//            bool hasUpdate = false;

//            var options = new SplashProgressOptions
//            {
//                Title = "Проверка обновлений",
//                InitialMessage = "Идёт проверка наличия обновлений на сервере.",
//                AccentHex = "#4CAF50",
//                AccentBackgroundHex = "#E8F5E9"
//            };

//            try
//            {
//                hasUpdate = await SplashProgress.RunAsync(this, options, async splash =>
//                {
//                    bool result = false;
//                    try
//                    {
//                        result = await Task.Run(() => MainStaticClass.CheckNewVersionProgrammAsync());
//                        splash.SetMessage(result ? "Доступно обновление!" : "Для вашей версии обновлений нет.");
//                    }
//                    catch
//                    {
//                        splash.SetMessage("Не удалось проверить обновления.");
//                    }
//                    return result;
//                });
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Ошибка обновлений: {ex.Message}");
//            }

//            if (_isDisposed) return false;

//            if (hasUpdate)
//            {
//                bool updateSuccess = await ShowUpdateWindowModalAsync(false);
//                if (updateSuccess) { this.Close(); return false; }
//            }

//            return true;
//        }

//        /// <summary>
//        /// Шаг 5. Загрузка списка пользователей через окно-заставку.
//        /// Возвращает статус для заголовка окна авторизации.
//        /// </summary>
//        private async Task<string> SyncUsersAsync()
//        {
//            string usersSyncStatus = "Статус синхронизации неизвестен";

//            var options = new SplashProgressOptions
//            {
//                Title = "Синхронизация",
//                InitialMessage = "Идёт загрузка списка пользователей...",
//                AccentHex = "#4CAF50",
//                AccentBackgroundHex = "#E8F5E9"
//            };

//            try
//            {
//                usersSyncStatus = await SplashProgress.RunAsync(this, options, async splash =>
//                {
//                    try
//                    {
//                        // Ждем результат
//                        bool success = await Task.Run(() => GetUsers(_lifetimeCts.Token));

//                        if (success)
//                        {
//                            usersSyncStatus = "Пользователи синхронизированы";
//                            splash.SetMessage("Список пользователей успешно загружен!", "#000000");
//                        }
//                        else
//                        {
//                            usersSyncStatus = "Ошибка обновления пользователей";
//                            splash.SetMessage("Не удалось загрузить пользователей. Подробности в логах.", "#D32F2F");
//                        }

//                        await UpdateChecksIfDateValidAsync();
//                    }
//                    catch (Exception ex)
//                    {
//                        splash.SetMessage("Критическая ошибка загрузки.", "#D32F2F");
//                    }
//                    return usersSyncStatus;
//                });
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Ошибка пользователей: {ex.Message}");
//            }

//            return usersSyncStatus;
//        }

//        /// <summary>
//        /// Шаг 6. Окно авторизации. true — вход выполнен.
//        /// </summary>
//        private async Task<bool> AuthorizeAsync(string usersSyncStatus)
//        {
//            var loginWindow = new Interface_switching();

//            // Статус из Шага 5 попадает в заголовок окна логина
//            loginWindow.Title = usersSyncStatus;

//            bool loginSuccess = false;
//            loginWindow.AuthorizationSuccess += (s, password) => { loginSuccess = true; loginWindow.Close(); };
//            loginWindow.AuthorizationCancel += (s, args) => { loginSuccess = false; loginWindow.Close(); };

//            await loginWindow.ShowDialog(this); // Теперь фокус перехватится корректно!

//            return loginSuccess;
//        }

//        /// <summary>
//        /// Шаг 7a. ⚡ Мгновенное открытие списка чеков сразу после ввода пароля.
//        /// Содержит ТОЛЬКО мгновенные операции: ни одного обращения к БД и ФН.
//        /// Всё остальное (прежний Шаг 7) выполняется в фоне: RunDeferredPostLoginChecksAsync.
//        /// </summary>
//        private void OpenChecksListFast()
//        {
//            var sw = Stopwatch.StartNew();
//            Console.WriteLine("[FAST-START] Пароль принят — открываем список чеков...");

//            MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
//            MainStaticClass.Last_Write_Check = DateTime.Now.AddSeconds(1);

//            // Заголовок без обращений к БД и ФН — остаток допишется в фоне
//            this.Title = "Касса   " + MainStaticClass.CashDeskNumber;
//            this.Title += " | " + MainStaticClass.Nick_Shop;
//            this.Title += " | " + MainStaticClass.version();

//            UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
//            _viewModel.OpenCashChecks();

//            sw.Stop();
//            Console.WriteLine($"[FAST-START] Список чеков открыт за {sw.ElapsedMilliseconds} мс после ввода пароля");
//        }

//        /// <summary>
//        /// Шаг 7b. Все проверки прежнего RunPostLoginChecksAsync (заголовок, БД, ФН, CDN, меню),
//        /// но ВЫПОЛНЯЕМЫЕ В ФОНЕ после того, как окно списка чеков уже открыто.
//        /// Порядок и семантика проверок сохранены 1:1; фатальные ошибки (система
//        /// налогообложения, версия ФН) по-прежнему закрывают кассу — просто позже,
//        /// когда кассир уже видит список. Тяжёлые синхронные обращения к БД
//        /// (check_system_taxation, last_date_download_tovars, очистка логов) вынесены
//        /// в Task.Run, чтобы не подвешивать UI-поток.
//        /// </summary>
//        private async Task RunDeferredPostLoginChecksAsync()
//        {
//            var sw = Stopwatch.StartNew();
//            try
//            {
//                Console.WriteLine("=== ВЫПОЛНЕНИЕ ПРОВЕРОК ПРИ СТАРТЕ (фоновые, окно списка уже открыто) ===");

//                // ⚡ Версия драйвера Атол может подгружать библиотеку и обращаться к ФН —
//                // выполняем строго вне UI-потока, иначе окно списка зависает сразу после появления.
//                string version_program = await Task.Run(async () => await MainStaticClass.GetAtolDriverVersion());
//                if (_isDisposed) return;

//                // Дописываем в заголовок то, что требует БД/ФН (в оригинале это делалось ДО открытия окна).
//                // last_date_download_tovars() — синхронный запрос к БД, поэтому в Task.Run.
//                string titleSuffix = await Task.Run(() =>
//                {
//                    string suffix = " | " + LoadDataWebService.last_date_download_tovars().ToString("yyyy-MM-dd hh:mm:ss");
//                    suffix += " | " + version_program;
//                    return suffix;
//                });
//                Dispatcher.UIThread.Post(() =>
//                {
//                    if (_isDisposed) return;
//                    this.Title += titleSuffix;
//                });

//                // Синхронные (conn.Open/ExecuteScalar) обращения к БД — в Task.Run, чтобы не блокировать UI
//                MainStaticClass.SystemTaxation = await Task.Run(async () => await check_system_taxation());
//                if (_isDisposed) return;

//                bool constantsExist = await Task.Run(async () => await MainStaticClass.exist_table_name("constants"));
//                if (_isDisposed) return;

//                if (constantsExist)
//                {
//                    // ⚡ DB/DDL-проверки — вне UI-потока
//                    await Task.Run(async () => await check_add_field());
//                    await Task.Run(async () => await OrdersManager.UpdateWaitingOrdersDateAsync());

//                    // Предзагрузка инвентаря — с паузой 1.5 с, чтобы не конкурировать
//                    // с первичной загрузкой списка чеков за соединения/процессор
//                    _ = PreloadInventoryAfterDelayAsync();

//                    await Task.Run(async () => await UpdateUnloadingPeriod());

//                    int intervalMinutes = await Task.Run(async () => await MainStaticClass.GetUnloadingInterval());
//                    if (intervalMinutes > 0)
//                    {
//                        _unloadingTimer.Interval = TimeSpan.FromMinutes(intervalMinutes);
//                        _unloadingTimer.Start();
//                        Console.WriteLine($"✓ Таймер выгрузки запущен с интервалом {intervalMinutes} минут");
//                    }

//                    // Бывший Шаг 8 конвейера: фоновая синхронизация времени
//                    if (intervalMinutes != 0)
//                    {
//                        StartBackgroundTimeSync();
//                    }

//                    if (MainStaticClass.CashDeskNumber != 9)
//                    {
//                        // ФН, дата/время, система налогообложения, версия ФН.
//                        // false = фатальная ошибка (налогообложение/версия ФН) — окно закрывается.
//                        if (!await CheckFiscalEquipmentAsync()) return;

//                        // Фоновые загрузки (как раньше, fire-and-forget) — целиком вне UI-потока
//                        _ = Task.Run(async () => await UploadPhoneClients());
//                        _ = Task.Run(async () => await loadBonusClients());

//                        if (string.IsNullOrEmpty(MainStaticClass.CDN_Token))
//                        {
//                            if (_isDisposed) return;
//                            await Task.Delay(150);
//                            await ShowSafeMessage("В этой кассе не заполнен CDN токен!\r\nПРОДАЖА МАРКИРОВАННОГО ТОВАРА ОГРАНИЧЕНА!", "Проверка cdn токена", MessageBoxButton.OK, MessageBoxType.Error);
//                        }
//                        else
//                        {
//                            _ = LoadCdnWithStartAsync(_lifetimeCts.Token);
//                        }

//                        // ⚡ Инициализация фискальной печати и проверка СНО — обращения к ФН,
//                        // выполняем вне UI-потока, чтобы не подвешивать окно списка.
//                        if (await Task.Run(async () => await MainStaticClass.PrintingUsingLibraries(this)) == 1)
//                        {
//                            PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
//                            await Task.Run(async () => await printingUsingLibraries.CheckTaxationTypes(this));
//                        }
//                    }

//                    _ = CheckFilesAndFolders();
//                    Console.WriteLine("✓ ВСЕ ПРОВЕРКИ УСПЕШНО ВЫПОЛНЕНЫ");
//                }
//                else
//                {
//                    if (_isDisposed) return;
//                    await Task.Delay(150);
//                    await ShowSafeMessage("В этой бд нет таблицы constatnts, необходимо создать таблицы бд", "Проверка наличия таблицы", MessageBoxButton.OK, MessageBoxType.Error);
//                }

//                // Чистка старых логов (в оригинале — синхронно на UI-потоке; теперь в фоне)
//                await Task.Run(() => MainStaticClass.delete_all_events_in_log(MainStaticClass.GetMinDateWorkLogs));

//                UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"✗ Критическая ошибка: {ex.Message}");
//                if (!_isDisposed)
//                {
//                    await Task.Delay(150);
//                    await Dispatcher.UIThread.InvokeAsync(async () =>
//                    {
//                        await ShowSafeMessage($"✗ Критическая ошибка: {ex.Message}", "Старт программы", MessageBoxButton.OK, MessageBoxType.Error);
//                        this.Close();
//                    });
//                }
//            }
//            finally
//            {
//                // ⚡ Стартовые проверки завершены в ЛЮБОМ исходе — разрешаем кассиру
//                // создавать чеки (ProcessInsertKey дожидается этого сигнала перед обращением к ФН).
//                SignalFiscalInitDone();

//                sw.Stop();
//                Console.WriteLine($"[FAST-START] Фоновые проверки после входа завершены за {sw.Elapsed.TotalSeconds:F1} с");
//            }
//        }

//        /// <summary>
//        /// Отложенная предзагрузка инвентаря (DictionaryProductData / DictionaryPriceGiftAction).
//        /// Запускается с UI-потока после паузы, чтобы список чеков успел загрузиться первым.
//        /// </summary>
//        private async Task PreloadInventoryAfterDelayAsync()
//        {
//            try
//            {
//                await Task.Delay(1500); // продолжение вернётся на UI-поток
//                if (_isDisposed) return;
//                // ⚡ Словарь товаров наполняем целиком в фоне: продолжение после Task.Delay
//                // возвращается на UI-поток, и синхронная "шапка" метода иначе выполнялась бы там.
//                _ = Task.Run(async () => await InventoryManager.FillDictionaryProductDataAsync(this));
//                _ = Task.Run(() => InventoryManager.DictionaryPriceGiftAction);
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[FAST-START] Предзагрузка инвентаря: {ex.Message}");
//            }
//        }

//        // ⚡ ШЛЮЗ ФИСКАЛЬНОГО УСТРОЙСТВА ================================
//        // Стартовые проверки ФН теперь идут в фоне ПОСЛЕ того, как список чеков уже виден.
//        // Поэтому: (а) каждое обращение к ФН выполняется в Task.Run — медленный/отсутствующий
//        // ФН не занимает UI-поток и интерфейс остаётся живым; (б) все обращения к ФН
//        // сериализуются шлюзом FiscalDeviceGate, чтобы кассир не обратился к устройству
//        // параллельно со стартовыми проверками (ProcessInsertKey ждёт SignalFiscalInitDone).
//        public static readonly SemaphoreSlim FiscalDeviceGate = new SemaphoreSlim(1, 1);

//        private static readonly TaskCompletionSource<bool> _fiscalInitTcs =
//            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

//        /// <summary>Резолвится, когда стартовые проверки ФН завершены (в любом исходе).</summary>
//        public static Task<bool> WaitForFiscalInitAsync() => _fiscalInitTcs.Task;

//        private static void SignalFiscalInitDone() => _fiscalInitTcs.TrySetResult(true);

//        /// <summary>
//        /// Проверки кассового оборудования (вызывается только когда CashDeskNumber != 9):
//        /// статус смены ФН, дата/время ФН, система налогообложения, версия ФН.
//        /// Возвращает false при фатальной проблеме — окно закрывается.
//        /// Сами обращения к ФН выполняются в Task.Run и под шлюзом FiscalDeviceGate.
//        /// </summary>
//        private async Task<bool> CheckFiscalEquipmentAsync()
//        {
//            PrintingUsingLibraries printing = new PrintingUsingLibraries();

//            await FiscalDeviceGate.WaitAsync();
//            try
//            {
//                if (MainStaticClass.Use_Fiscall_Print)
//                {
//                    printing = new PrintingUsingLibraries();
//                    // ⚡ Статус смены — обращение к ФН, выполняем вне UI-потока
//                    await Task.Run(async () => await printing.getShiftStatus(this));
//                }

//                // Проверка времени с ФН. В оригинале — fire-and-forget без await; здесь ждём
//                // завершения, чтобы обращения к ФН шли строго по очереди (под шлюзом).
//                await Task.Run(async () => await MainStaticClass.validate_date_time_with_fn(3, this));

//                if (MainStaticClass.SystemTaxation == 0)
//                {
//                    if (_isDisposed) return false;

//                    // Даем UI потоку закончить отрисовку после окна логина
//                    await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

//                    await ShowSafeMessage(
//                        "У вас не заполнена система налогообложения!\r\nСоздание и печать чеков невозможна!\r\nОБРАЩАЙТЕСЬ В БУХГАЛТЕРИЮ!",
//                        "Проверка системы налогообложения",
//                        MessageBoxButton.OK,
//                        MessageBoxType.Error);

//                    // ⚠️ ОШИБКА ФАТАЛЬНАЯ - дальше идти нельзя, закрываем кассу!
//                    this.Close();
//                    return false;
//                }

//                bool restart = false, error = false;
//                // ⚡ Версия ФН — синхронное обращение к устройству, теперь вне UI-потока
//                await Task.Run(() => MainStaticClass.check_version_fn(ref restart, ref error));
//                if (!error && restart)
//                {
//                    if (_isDisposed) return false;
//                    await Task.Delay(250);
//                    await ShowSafeMessage("У вас неверно была установлена версия ФН, необходим перезапуск программы", "Проверка версии ФН", MessageBoxButton.OK, MessageBoxType.Error);
//                    this.Close();
//                    return false;
//                }
//            }
//            finally
//            {
//                FiscalDeviceGate.Release();
//            }

//            return true;
//        }

//        /// <summary>
//        /// Шаг 8. Фоновая синхронизация времени (запускается и забывается, ошибки наблюдаются).
//        /// </summary>
//        private void StartBackgroundTimeSync()
//        {
//            _ = InitializeTimeSyncAsync(_lifetimeCts.Token).ContinueWith(t =>
//            {
//                if (t.IsFaulted) Console.WriteLine($"[TimeSync] Критическая ошибка: {t.Exception?.Message}");
//            });
//        }

//        /// <summary>
//        /// Проверяет, что колонка "comment" в таблице "checks_header" имеет тип varchar(50).
//        /// Возвращает true, если тип некорректен/отсутствует (и окно было закрыто). Возвращает false, если всё нормально.
//        /// </summary>
//        private async Task<bool> check_correct_type_column()
//        {
//            const string targetSchema = "public";
//            const string targetTable = "checks_header";
//            const string targetColumn = "comment";
//            const string expectedType = "character varying";
//            const int expectedMaxLength = 50;

//            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//            {
//                await conn.OpenAsync();

//                string query = @"
//            SELECT data_type, character_maximum_length
//            FROM information_schema.columns
//            WHERE table_schema = @schema
//              AND table_name = @table
//              AND column_name = @column";

//                using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
//                {
//                    command.Parameters.AddWithValue("@schema", targetSchema);
//                    command.Parameters.AddWithValue("@table", targetTable);
//                    command.Parameters.AddWithValue("@column", targetColumn);

//                    using (var reader = await command.ExecuteReaderAsync())
//                    {
//                        if (!reader.HasRows)
//                        {
//                            // Колонка не найдена
//                            Console.WriteLine($"Колонка {targetSchema}.{targetTable}.{targetColumn} не существует.");
//                            SettingConnect sc = new SettingConnect();
//                            await sc.AddField_Click(this);
//                            this.Close();
//                            return true; // ✅ Была ошибка, вызвали Close, возвращаем true
//                        }

//                        await reader.ReadAsync();
//                        string currentType = reader.GetString(0);
//                        int? currentLength = reader.IsDBNull(1) ? null : reader.GetInt32(1);

//                        bool isCorrect = (currentType == expectedType && currentLength == expectedMaxLength);

//                        if (!isCorrect)
//                        {
//                            //SettingConnect sc = new SettingConnect();
//                            //await sc.AddField_Click(this);
//                            //this.Close();
//                            //return true; // ✅ Была ошибка, вызвали Close, возвращаем true
//                            await RunMigrationsAndCloseAsync();
//                            return true;
//                        }

//                        return false; // ✅ Все нормально, возвращаем false
//                    }
//                }
//            }
//        }


//        private async Task<bool> check_exists_column()
//        {
//            using (var conn = MainStaticClass.NpgsqlConn())
//            {
//                try
//                {
//                    await conn.OpenAsync();
//                    string query = "SELECT EXISTS(SELECT 1 FROM information_schema.columns WHERE table_schema = 'public' AND table_name = 'checks_table' AND column_name = 'is_added_to_order_on_cash');";

//                    using (var command = new NpgsqlCommand(query, conn))
//                    {
//                        var result = await command.ExecuteScalarAsync();

//                        if (result == null || !Convert.ToBoolean(result))
//                        {
//                            //SettingConnect sc = new SettingConnect();
//                            //await sc.AddField_Click(this);
//                            //this.Close();
//                            //return true; // ✅ Вызвали Close, возвращаем true
//                            await RunMigrationsAndCloseAsync();
//                            return true;
//                        }
//                    }
//                }
//                catch (Exception ex)
//                {
//                    //await Dispatcher.UIThread.InvokeAsync(() =>
//                        await MessageBox.Show(ex.Message, "check_exists_column", this);
//                }
//            }
//            return false; // ✅ Все нормально, возвращаем false
//        }


//        /// <summary>
//        /// Выполняет async-работу на UI-потоке и дожидается её ПОЛНОГО завершения.
//        /// Можно вызывать из любого потока (в т.ч. из Task.Run).
//        /// Простой InvokeAsync здесь не годится: внутри делегата есть await,
//        /// и InvokeAsync вернулся бы раньше, чем работа закончится.
//        /// </summary>
//        private static async Task RunOnUiAsync(Func<Task> uiWork)
//        {
//            var finished = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

//            Dispatcher.UIThread.Post(async () =>
//            {
//                try
//                {
//                    await uiWork();
//                    finished.SetResult(null);
//                }
//                catch (Exception ex)
//                {
//                    finished.SetException(ex);
//                }
//            }, DispatcherPriority.Normal);

//            await finished.Task;
//        }

//        /// <summary>
//        /// Запускает миграции (SettingConnect.AddField_Click) и закрывает главное окно.
//        /// Вызывается из фоновых проверок, поэтому всё делается через RunOnUiAsync.
//        /// После Close() сработает MainWindow_Closed → Environment.Exit(0), как и раньше.
//        /// </summary>
//        private async Task RunMigrationsAndCloseAsync()
//        {
//            await RunOnUiAsync(async () =>
//            {
//                if (_isDisposed) return;
//                SettingConnect sc = new SettingConnect();
//                await sc.AddField_Click(this); // список queries + append_column
//                this.Close();
//            });
//        }

//        //private async Task<bool> check_exists_table()
//        //{
//        //    using (var conn = MainStaticClass.NpgsqlConn())
//        //    {
//        //        try
//        //        {
//        //            await conn.OpenAsync();
//        //            string query = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'client_usage');";

//        //            using (var command = new NpgsqlCommand(query, conn))
//        //            {
//        //                var result = await command.ExecuteScalarAsync();

//        //                if (result == null || !Convert.ToBoolean(result))
//        //                {
//        //                    SettingConnect sc = new SettingConnect();
//        //                    await sc.AddField_Click(this);
//        //                    this.Close();
//        //                    return true; // ✅ Вызвали Close, возвращаем true
//        //                }
//        //            }
//        //        }
//        //        catch (Exception ex)
//        //        {
//        //            //await Dispatcher.UIThread.InvokeAsync(() =>
//        //                MessageBox.Show(ex.Message, "check_exists_table", this);

//        //        }
//        //    }
//        //    return false; // ✅ Все нормально, возвращаем false
//        //}

//        private async Task<bool> check_exists_table()
//        {
//            bool tableExists;
//            using (var conn = MainStaticClass.NpgsqlConn())
//            {
//                try
//                {
//                    await conn.OpenAsync();
//                    const string query = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_name='client_usage');";
//                    using (var command = new NpgsqlCommand(query, conn))
//                    {
//                        var result = await command.ExecuteScalarAsync();
//                        tableExists = (result != null && Convert.ToBoolean(result));
//                    }
//                }
//                catch (Exception ex)
//                {
//                    string msg = ex.Message;
//                    await Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(msg, "check_exists_table", this));
//                    return false;
//                }
//            }

//            // Таблица есть — реструктуризация не нужна.
//            if (tableExists) return false;

//            RestructureWindow? waitWindow = null;
//            SettingConnect? sc = null;
//            try
//            {
//                // 1) Окно со спиннером открываем строго на UI-потоке.
//                await Dispatcher.UIThread.InvokeAsync(() =>
//                {
//                    waitWindow = new RestructureWindow();
//                    waitWindow.Show();
//                    sc = new SettingConnect();
//                });

//                // Отчёт о ходе: приходит из фонового потока — передаём на UI-поток.
//                var progress = new Action<int, int>((done, total) =>
//                {
//                    string text = "Выполняется запрос " + done.ToString() + " из " + total.ToString() + "…";
//                    Dispatcher.UIThread.Post(() =>
//                    {
//                        if (waitWindow != null) waitWindow.SetStatus(text);
//                    });
//                });

//                // 2) Миграции: внутри AddField_Click SQL выполняется в Task.Run (фоновый поток),
//                //    поэтому спиннер крутится и интерфейс не залипает. silent=true — без лишних окон.
//                await sc!.AddField_Click(null, progress, true);
//            }
//            catch (Exception ex)
//            {
//                string msg = ex.Message;
//                await Dispatcher.UIThread.InvokeAsync(() =>
//                {
//                    if (waitWindow != null) waitWindow.ForceClose();
//                    MessageBox.Show("Ошибка реструктуризации базы данных:\n" + msg, "Реструктуризация", this);
//                    this.Close();
//                });
//                return true;
//            }

//            // 3) Успех: убираем спиннер, показываем итог, после ОК программа штатно закрывается.
//            await Dispatcher.UIThread.InvokeAsync(() =>
//            {
//                if (waitWindow != null) waitWindow.ForceClose();
//                MessageBox.Show("Реструктуризация базы данных успешно завершена.\n" +
//                                "Программа будет закрыта.", "Реструктуризация завершена", this);
//                this.Close();
//            });

//            return true;
//        }

//        ///// <summary>
//        ///// Исправление старого типа автор в колонке и проверка наличия таблиц/колонок
//        ///// </summary>
//        private async Task check_add_field()
//        {
//            // Если метод вернул true (была проблема, окно закрывается), 
//            // прерываем выполнение остальных проверок!
//            if (await check_correct_type_column()) return;
//            if (await check_exists_table()) return;
//            if (await check_exists_column()) return;
//        }

//        private async Task InitializeTimeSyncAsync(CancellationToken token, int maxAttempts = 100, int timeoutSeconds = 15, int maxDelaySeconds = 600)
//        {
//            Console.WriteLine($"[TimeSync] Запуск инициализации (попыток: {maxAttempts}, таймаут: {timeoutSeconds}с)");

//            for (int attempt = 1; attempt <= maxAttempts; attempt++)
//            {
//                if (token.IsCancellationRequested)
//                {
//                    Console.WriteLine("[TimeSync] Отменено при закрытии окна.");
//                    return;
//                }

//                try
//                {
//                    Console.WriteLine($"[TimeSync] Попытка {attempt} из {maxAttempts}...");
//                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token);
//                    linkedCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
//                    DateTime serverTime = await GetServerTimeOnStartupAsync(linkedCts.Token);
//                    Console.WriteLine($"[TimeSync] ✅ УСПЕХ! Попытка {attempt}: {serverTime:HH:mm:ss}");
//                    TimeSync.SetInitialTime(serverTime);
//                    return;
//                }
//                catch (OperationCanceledException)
//                {
//                    if (token.IsCancellationRequested)
//                    {
//                        Console.WriteLine("[TimeSync] Отменено пользователем.");
//                        return;
//                    }
//                    Console.WriteLine($"[TimeSync] Попытка {attempt}: таймаут ({timeoutSeconds}с)");
//                }
//                catch (Exception ex)
//                {
//                    Console.WriteLine($"[TimeSync] Попытка {attempt}: ошибка - {ex.Message}");
//                }

//                if (attempt < maxAttempts)
//                {
//                    int delay = 1000 * Math.Min(attempt, maxDelaySeconds);
//                    try { await Task.Delay(delay, token); }
//                    catch (OperationCanceledException) { return; }
//                }
//            }
//            Console.WriteLine($"[TimeSync] ⚠ Не удалось инициализировать после {maxAttempts} попыток");
//        }

//        private static async Task<DateTime> GetServerTimeOnStartupAsync(CancellationToken token)
//        {
//            return await Task.Run(() =>
//            {
//                DS ds = MainStaticClass.get_ds();
//                ds.Timeout = 60000;
//                token.ThrowIfCancellationRequested();
//                var result = ds.GetDateTimeServer();
//                token.ThrowIfCancellationRequested();
//                return result;
//            }, token);
//        }

//        public class Users { public List<User> list_users { get; set; } }
//        public class User
//        {
//            public string shop { get; set; }
//            public string user_id { get; set; }
//            public string name { get; set; }
//            public string rights { get; set; }
//            public string password_m { get; set; }
//            public string password_b { get; set; }
//            public string fiscals_forbidden { get; set; }
//        }

//        //private async Task GetUsers(CancellationToken token)
//        //{
//        //    try
//        //    {
//        //        //System.Diagnostics.Debugger.Break();
//        //        token.ThrowIfCancellationRequested();
//        //        //DS ds = MainStaticClass.get_ds();
//        //        DS ds = await ServiceLocator.DsAsync();

//        //        ds.Timeout = 20000;
//        //        string nick_shop = MainStaticClass.Nick_Shop.Trim();

//        //        if (nick_shop.Length == 0)
//        //        {
//        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show(" Не удалось получить название магазина ", "Проверка названия магазина", this));
//        //            return;
//        //        }

//        //        string code_shop = MainStaticClass.Code_Shop.Trim();
//        //        if (code_shop.Length == 0)
//        //        {
//        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show(" Не удалось получить код магазина ", "Проверка кода магазина", this));
//        //            return;
//        //        }

//        //        string count_day = CryptorEngine.get_count_day();
//        //        string key = nick_shop + count_day + code_shop;
//        //        string encrypt_string = CryptorEngine.Encrypt(nick_shop + "|" + code_shop, true, key);

//        //        string answer = "";
//        //        try
//        //        {
//        //            token.ThrowIfCancellationRequested();
//        //            answer = ds.GetUsers(MainStaticClass.Nick_Shop, encrypt_string, "4");
//        //        }                
//        //        catch (System.Net.WebException ex)
//        //        {
//        //            HandleWebException(ex, "GetUsers");
//        //            return;
//        //        }
//        //        catch (Exception ex)
//        //        {
//        //            if (token.IsCancellationRequested) return;
//        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли ошибки при получении пользователей от веб сервиса " + ex.Message + ".", "Синхронизация пользователей", this));
//        //            return;
//        //        }

//        //        if (string.IsNullOrEmpty(answer)) return;
//        //        token.ThrowIfCancellationRequested();

//        //        string decrypt_string = CryptorEngine.Decrypt(answer, true, key);
//        //        Users users = JsonConvert.DeserializeObject<Users>(decrypt_string);

//        //        using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//        //        {
//        //            NpgsqlTransaction? trans = null;
//        //            try
//        //            {
//        //                conn.Open();
//        //                trans = conn.BeginTransaction();

//        //                // 1. Сброс прав (параметры не нужны, нет внешних данных)
//        //                string query = "UPDATE users SET rights=13";
//        //                using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
//        //                {
//        //                    command.Transaction = trans;
//        //                    command.ExecuteNonQuery();
//        //                }

//        //                // 2. Цикл обновления пользователей
//        //                foreach (User user in users.list_users)
//        //                {
//        //                    if (token.IsCancellationRequested) { trans.Rollback(); return; }

//        //                    // ✅ ИСПРАВЛЕНО: Используем параметризованные запросы

//        //                    // A. Удаление старой записи
//        //                    string deleteQuery = "DELETE FROM public.users WHERE inn = @inn";
//        //                    using (NpgsqlCommand cmdDelete = new NpgsqlCommand(deleteQuery, conn))
//        //                    {
//        //                        cmdDelete.Transaction = trans;
//        //                        cmdDelete.Parameters.AddWithValue("@inn", user.user_id);
//        //                        cmdDelete.ExecuteNonQuery();
//        //                    }

//        //                    // B. Вставка новой записи
//        //                    string insertQuery = @"INSERT INTO users 
//        //                        (code, name, rights, shop, password_m, password_b, inn, fiscals_forbidden) 
//        //                        VALUES 
//        //                        (@code, @name, @rights, @shop, @password_m, @password_b, @inn, @fiscals_forbidden)";

//        //                    using (NpgsqlCommand cmdInsert = new NpgsqlCommand(insertQuery, conn))
//        //                    {
//        //                        cmdInsert.Transaction = trans;
//        //                        cmdInsert.Parameters.AddWithValue("@code", user.user_id);
//        //                        cmdInsert.Parameters.AddWithValue("@name", user.name); // ✅ Кавычки обрабатываются драйвером автоматически
//        //                        cmdInsert.Parameters.AddWithValue("@rights", Convert.ToInt32(user.rights));
//        //                        cmdInsert.Parameters.AddWithValue("@shop", user.shop);
//        //                        cmdInsert.Parameters.AddWithValue("@password_m", user.password_m);
//        //                        cmdInsert.Parameters.AddWithValue("@password_b", user.password_b);
//        //                        cmdInsert.Parameters.AddWithValue("@inn", user.user_id);
//        //                        cmdInsert.Parameters.AddWithValue("@fiscals_forbidden", Convert.ToBoolean(user.fiscals_forbidden));

//        //                        cmdInsert.ExecuteNonQuery();
//        //                    }
//        //                }
//        //                trans.Commit();
//        //                Console.WriteLine("Пользователи успешно обновлены.");
//        //            }
//        //            catch (NpgsqlException ex)
//        //            {
//        //                if (trans != null) trans.Rollback();
//        //                if (!token.IsCancellationRequested)
//        //                    await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли ошибки sql при обновлении пользователей " + ex.Message, "Ошибки при обновлении пользователей", this));
//        //            }
//        //            catch (Exception ex)
//        //            {
//        //                if (trans != null) trans.Rollback();
//        //                if (!token.IsCancellationRequested)
//        //                    await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли общие ошибки при обновлении пользователей " + ex.Message, "Ошибки при обновлении пользователей", this));
//        //            }
//        //        }
//        //    }
//        //    catch (OperationCanceledException) { Console.WriteLine("GetUsers: операция отменена."); }
//        //    catch (Exception ex) { Console.WriteLine($"Критическая ошибка в GetUsers: {ex.Message}"); }
//        //}

//        // ✅ 1. Меняем возвращаемый тип на bool (true - успех, false - ошибка)
//        private async Task<bool> GetUsers(CancellationToken token)
//        {
//            try
//            {
//                token.ThrowIfCancellationRequested();
//                DS ds = await ServiceLocator.DsAsync();
//                ds.Timeout = 20000;

//                string nick_shop = MainStaticClass.Nick_Shop.Trim();
//                if (nick_shop.Length == 0)
//                    throw new InvalidOperationException("Не удалось получить название магазина");

//                string code_shop = MainStaticClass.Code_Shop.Trim();
//                if (code_shop.Length == 0)
//                    throw new InvalidOperationException("Не удалось получить код магазина");

//                string count_day = CryptorEngine.get_count_day();
//                string key = nick_shop + count_day + code_shop;
//                string encrypt_string = CryptorEngine.Encrypt(nick_shop + "|" + code_shop, true, key);

//                string answer = "";
//                try
//                {
//                    token.ThrowIfCancellationRequested();
//                    answer = ds.GetUsers(MainStaticClass.Nick_Shop, encrypt_string, "4");
//                }
//                catch (System.Net.WebException ex)
//                {
//                    HandleWebException(ex, "GetUsers");
//                    // ✅ 2. Не показываем MessageBox, а просто выбрасываем понятное исключение
//                    throw new InvalidOperationException("Ошибка сети при получении пользователей", ex);
//                }

//                if (string.IsNullOrEmpty(answer))
//                    throw new InvalidOperationException("Сервер вернул пустой ответ");

//                token.ThrowIfCancellationRequested();

//                string decrypt_string = CryptorEngine.Decrypt(answer, true, key);
//                Users users = JsonConvert.DeserializeObject<Users>(decrypt_string);

//                if (users == null || users.list_users == null)
//                    throw new InvalidOperationException("Не удалось расшифровать список пользователей");

//                // ✅ 3. Убираем вложенный try-catch для БД. Пусть ошибка летит в общий catch
//                using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//                {
//                    await conn.OpenAsync();
//                    using (NpgsqlTransaction trans = conn.BeginTransaction())
//                    {
//                        try
//                        {
//                            string query = "UPDATE users SET rights=13";
//                            using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
//                            {
//                                command.Transaction = trans;
//                                await command.ExecuteNonQueryAsync();
//                            }

//                            foreach (User user in users.list_users)
//                            {
//                                token.ThrowIfCancellationRequested();

//                                string deleteQuery = "DELETE FROM public.users WHERE inn = @inn";
//                                using (NpgsqlCommand cmdDelete = new NpgsqlCommand(deleteQuery, conn))
//                                {
//                                    cmdDelete.Transaction = trans;
//                                    cmdDelete.Parameters.AddWithValue("@inn", user.user_id);
//                                    await cmdDelete.ExecuteNonQueryAsync();
//                                }

//                                string insertQuery = @"INSERT INTO users 
//                            (code, name, rights, shop, password_m, password_b, inn, fiscals_forbidden) 
//                            VALUES (@code, @name, @rights, @shop, @password_m, @password_b, @inn, @fiscals_forbidden)";

//                                using (NpgsqlCommand cmdInsert = new NpgsqlCommand(insertQuery, conn))
//                                {
//                                    cmdInsert.Transaction = trans;
//                                    cmdInsert.Parameters.AddWithValue("@code", user.user_id);
//                                    cmdInsert.Parameters.AddWithValue("@name", user.name);
//                                    cmdInsert.Parameters.AddWithValue("@rights", Convert.ToInt32(user.rights));
//                                    cmdInsert.Parameters.AddWithValue("@shop", user.shop);
//                                    cmdInsert.Parameters.AddWithValue("@password_m", user.password_m);
//                                    cmdInsert.Parameters.AddWithValue("@password_b", user.password_b);
//                                    cmdInsert.Parameters.AddWithValue("@inn", user.user_id);
//                                    cmdInsert.Parameters.AddWithValue("@fiscals_forbidden", Convert.ToBoolean(user.fiscals_forbidden));
//                                    await cmdInsert.ExecuteNonQueryAsync();
//                                }
//                            }

//                            await trans.CommitAsync();
//                            Console.WriteLine("Пользователи успешно обновлены.");
//                            return true; // ✅ Явный сигнал об успехе
//                        }
//                        catch
//                        {
//                            await trans.RollbackAsync();
//                            throw; // ✅ Пробрасываем ошибку БД дальше
//                        }
//                    }
//                }
//            }
//            catch (OperationCanceledException)
//            {
//                MainStaticClass.WriteRecordErrorLog("GetUsers: операция отменена.", "GetUsers", 0, MainStaticClass.CashDeskNumber, "Синхрон пользователей");
//                Console.WriteLine("GetUsers: операция отменена.");
//                return false; // Отмена - это не ошибка, но и не успех
//            }
//            catch (Exception ex)
//            {
//                // ✅ 4. Единая точка сбора ошибок. Логируем, НО НЕ ПОКАЗЫВАЕМ MessageBox!
//                Console.WriteLine($"Ошибка в GetUsers: {ex.Message}");
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "GetUsers");
//                return false; // ✅ Явный сигнал о провале
//            }
//        }

//        protected override void OnKeyDown(KeyEventArgs e)
//        {
//            base.OnKeyDown(e);
//            if (e.Key == Key.F12)
//            {
//                e.Handled = true;
//                _ = ShowAuthorizationWindow();
//            }
//        }

//        private async Task ShowAuthorizationWindow()
//        {
//            try
//            {
//                var loginWindow = new Interface_switching();
//                bool loginSuccess = false;

//                loginWindow.AuthorizationSuccess += (s, password) => { loginSuccess = true; loginWindow.Close(); };
//                loginWindow.AuthorizationCancel += (s, args) => { loginSuccess = false; loginWindow.Close(); };

//                await loginWindow.ShowDialog(this);

//                if (loginSuccess)
//                {
//                    UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
//                    _viewModel.OpenCashChecks();
//                }
//                else { this.Close(); }
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Ошибка при показе окна авторизации: {ex.Message}");
//                // ✅ ИСПРАВЛЕНО: Передаем this
//                await MessageBoxHelper.Show($"Ошибка: {ex.Message}", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxType.Error, this);
//            }
//        }

//        private void UpdateMenuVisibility(int userRights)
//        {
//            //var menu = MainMenu ?? this.FindControl<Menu>("MainMenu");
//            //if (menu != null) menu.IsVisible = userRights != 2;
//            var menu = this.FindControl<Menu>("MainMenu");
//            if (menu != null)
//            {
//                // Логика:
//                // 1. Если userRights == 0 (при старте) -> Скрываем (false)
//                // 2. Если userRights == 2 (ограниченные права) -> Скрываем (false)
//                // 3. Во всех остальных случаях -> Показываем (true)

//                menu.IsVisible = userRights > 0 && userRights != 2;
//            }
//        }

//        private async Task UpdateUnloadingPeriod()
//        {
//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
//            try
//            {
//                await conn.OpenAsync();
//                string query = "UPDATE constants SET unloading_period = 4 WHERE unloading_period > 0";
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                await command.ExecuteNonQueryAsync();
//                Console.WriteLine("✓ Период выгрузки обновлен в БД");
//            }
//            catch (Exception ex)
//            {
//                // ✅ Проверка перед UI
//                if (!_isDisposed)
//                {
//                    await MessageBoxHelper.Show($"Ошибка при проверке/установке значения периода выгрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
//                }
//                Console.WriteLine($"✗ Общая ошибка в UpdateUnloadingPeriod: {ex.Message}");
//            }
//            finally
//            {
//                if (conn.State == ConnectionState.Open) await conn.CloseAsync();
//            }
//        }

//        private async void UnloadingTimer_Tick(object? sender, EventArgs e)
//        {
//            // ✅ Добавили null вторым аргументом
//            _ = PerformUnloadAsync(_lifetimeCts.Token, null).ContinueWith(t =>
//            {
//                if (t.Exception != null)
//                {
//                    MainStaticClass.WriteRecordErrorLog(t.Exception, 0, MainStaticClass.CashDeskNumber, "Ошибка периодической выгрузки");
//                    Console.WriteLine($"✗ Ошибка в таймере: {t.Exception.Message}");
//                }
//            }, TaskScheduler.Default);
//        }


//        //private async Task PerformUnloadAsync(CancellationToken ct)
//        //{
//        //    await Task.Run(async () =>
//        //    {
//        //        try
//        //        {
//        //            Console.WriteLine($"=== Запуск выгрузки данных ({DateTime.Now:HH:mm:ss}) ===");
//        //            MainStaticClass.SendOnlineStatus();
//        //            ct.ThrowIfCancellationRequested();

//        //            if (MainStaticClass.Last_Write_Check > MainStaticClass.Last_Send_Last_Successful_Sending)
//        //            {
//        //                await MainStaticClass.SendOnlineStatus();

//        //                try { ct.ThrowIfCancellationRequested(); var sdsp = new SendDataOnSalesPortions(); sdsp.send_sales_data_Click(null, null); Console.WriteLine("✓ Данные о продажах отправлены"); }
//        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки продаж"); Console.WriteLine($"✗ Продажи: {ex.Message}"); }

//        //                try { ct.ThrowIfCancellationRequested(); UploadDeletedItems(); Console.WriteLine("✓ Удаленные элементы отправлены"); }
//        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки удаленных элементов"); Console.WriteLine($"✗ Удаленные: {ex.Message}"); }

//        //                try { ct.ThrowIfCancellationRequested(); send_cdn_logs(); Console.WriteLine("✓ CDN логи отправлены"); }
//        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки CDN логов"); Console.WriteLine($"✗ CDN: {ex.Message}"); }

//        //                try { ct.ThrowIfCancellationRequested(); UploadErrorsLog(); Console.WriteLine("✓ Логи ошибок отправлены"); }
//        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки логов ошибок"); Console.WriteLine($"✗ Логи: {ex.Message}"); }

//        //                try { ct.ThrowIfCancellationRequested(); sent_open_close_shop(); Console.WriteLine("✓ Данные о сменах отправлены"); }
//        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки данных о сменах"); Console.WriteLine($"✗ Смены: {ex.Message}"); }

//        //                MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
//        //                Console.WriteLine("✓ Выгрузка завершена");
//        //            }
//        //            else { Console.WriteLine("⚠ Нет новых данных для выгрузки"); }
//        //        }
//        //        catch (OperationCanceledException)
//        //        {
//        //            Console.WriteLine("Выгрузка прервана по таймауту");
//        //            MainStaticClass.WriteRecordErrorLog("Выгрузка прервана по таймауту", "PerformUnloadAsync", 0, MainStaticClass.CashDeskNumber, "CancellationToken");
//        //            throw;
//        //        }
//        //        catch (Exception ex)
//        //        {
//        //            MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Непредвиденная ошибка в PerformUnloadAsync");
//        //            Console.WriteLine($"✗ Критическая ошибка: {ex}");
//        //            throw;
//        //        }
//        //    }, ct);
//        //}

//        // ✅ Добавили параметр IProgress<string> (стандартный паттерн C# для отчета о прогрессе)
//        private async Task PerformUnloadAsync(CancellationToken ct, IProgress<string> progress)
//        {
//            await Task.Run(async () =>
//            {
//                try
//                {
//                    Console.WriteLine($"=== Запуск выгрузки данных ({DateTime.Now:HH:mm:ss}) ===");
//                    progress?.Report("Отправка статуса кассы..."); // 0-й этап

//                    await MainStaticClass.SendOnlineStatus();
//                    ct.ThrowIfCancellationRequested();

//                    if (MainStaticClass.Last_Write_Check > MainStaticClass.Last_Send_Last_Successful_Sending)
//                    {
//                        // Обновляем общий счетчик этапов
//                        progress?.Report("Этап 1 из 5: Отправка чеков...");
//                        try
//                        {
//                            ct.ThrowIfCancellationRequested();
//                            var sdsp = new SendDataOnSalesPortions();
//                            await sdsp.send_sales_data_Click(null, null);
//                            Console.WriteLine("✓ Данные о продажах отправлены");
//                        }
//                        catch (Exception ex)
//                        {
//                            MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки продаж");
//                            Console.WriteLine($"✗ Продажи: {ex.Message}");
//                            // Можно добавить пометку об ошибке прямо в текст
//                            progress?.Report("Этап 1 из 5: Ошибка отправки чеков");
//                        }
//                        // #if DEBUG
//                        //                         if (System.Diagnostics.Debugger.IsAttached)
//                        //                         {
//                        //                             System.Diagnostics.Debugger.Break();
//                        //                         }
//                        // #endif
//                        progress?.Report("Этап 2 из 5: Отправка удалений...");
//                        try { ct.ThrowIfCancellationRequested(); await UploadDeletedItems(); Console.WriteLine("✓ Удаленные элементы отправлены"); }
//                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки удаленных элементов"); Console.WriteLine($"✗ Удаленные: {ex.Message}"); progress?.Report("Этап 2 из 5: Ошибка удалений"); }
//                        // #if DEBUG
//                        //                         if (System.Diagnostics.Debugger.IsAttached)
//                        //                         {
//                        //                             System.Diagnostics.Debugger.Break();
//                        //                         }
//                        // #endif
//                        progress?.Report("Этап 3 из 5: Отправка марок (CDN)...");
//                        //try { ct.ThrowIfCancellationRequested(); await send_cdn_logs(); Console.WriteLine("✓ CDN логи отправлены"); }
//                        //catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки CDN логов"); Console.WriteLine($"✗ CDN: {ex.Message}"); progress?.Report("Этап 3 из 5: Ошибка CDN"); }
//                        // #if DEBUG
//                        //                         if (System.Diagnostics.Debugger.IsAttached)
//                        //                         {
//                        //                             System.Diagnostics.Debugger.Break();
//                        //                         }
//                        // #endif
//                        progress?.Report("Этап 4 из 5: Отправка логов ошибок...");
//                        try { ct.ThrowIfCancellationRequested(); await UploadErrorsLog(); Console.WriteLine("✓ Логи ошибок отправлены"); }
//                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки логов ошибок"); Console.WriteLine($"✗ Логи: {ex.Message}"); progress?.Report("Этап 4 из 5: Ошибка логов"); }
//                        // #if DEBUG
//                        //                         if (System.Diagnostics.Debugger.IsAttached)
//                        //                         {
//                        //                             System.Diagnostics.Debugger.Break();
//                        //                         }
//                        // #endif
//                        progress?.Report("Этап 5 из 5: Отправка данных о сменах...");
//                        try { ct.ThrowIfCancellationRequested(); await sent_open_close_shop(); Console.WriteLine("✓ Данные о сменах отправлены"); }
//                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки данных о сменах"); Console.WriteLine($"✗ Смены: {ex.Message}"); progress?.Report("Этап 5 из 5: Ошибка смен"); }

//                        progress?.Report("✅ Все данные успешно отправлены!");
//                        MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
//                        Console.WriteLine("✓ Выгрузка завершена");
//                    }
//                    else
//                    {
//                        progress?.Report("✅ Нет новых данных для выгрузки");
//                        Console.WriteLine("⚠ Нет новых данных для выгрузки");
//                    }
//                }
//                catch (OperationCanceledException)
//                {
//                    progress?.Report("⏱ Время ожидания истекло. Закрытие...");
//                    Console.WriteLine("Выгрузка прервана по таймауту");
//                    MainStaticClass.WriteRecordErrorLog("Выгрузка прервана по таймауту", "PerformUnloadAsync", 0, MainStaticClass.CashDeskNumber, "CancellationToken");
//                    throw;
//                }
//                catch (Exception ex)
//                {
//                    progress?.Report("❌ Критическая ошибка при выгрузке");
//                    MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Непредвиденная ошибка в PerformUnloadAsync");
//                    Console.WriteLine($"✗ Критическая ошибка: {ex}");
//                    throw;
//                }
//            }, ct);
//        }

//        public class PhoneClient
//        {
//            public string NumPhone { get; set; }
//            public string ClientCode { get; set; }
//        }

//        public class PhonesClients : IDisposable
//        {
//            public string Version { get; set; }
//            public string NickShop { get; set; }
//            public string CodeShop { get; set; }
//            public List<PhoneClient> ListPhoneClient { get; set; }

//            void IDisposable.Dispose()
//            {

//            }
//        }


//        private async Task CheckCorectClients()
//        {
//            //#if DEBUG
//            //            if (System.Diagnostics.Debugger.IsAttached)
//            //            {
//            //                System.Diagnostics.Debugger.Break();
//            //            }
//            //#endif

//            ClientsCompareResult compareResult = await CheckClientsCountSync();

//            switch (compareResult)
//            {
//                case ClientsCompareResult.Equals:
//                    // Всё идеально, работаем спокойно
//                    Console.WriteLine("Количество клиентов совпадает.");
//                    break;

//                case ClientsCompareResult.MinorDifference:
//                    // Разница есть, но меньше 5000. Не паникуем, фоновую выгрузку не сбрасываем.
//                    Console.WriteLine("Небольшая разница в клиентах, допустимо. Синхронизация продолжится в обычном режиме.");
//                    break;

//                case ClientsCompareResult.MajorDifference:
//                    // Разница 5000 и более! Явный обрыв синхронизации.
//                    Console.WriteLine("КРИТИЧЕСКАЯ РАЗНИЦА! Проверяем, был ли сброс за последние 3 суток...");

//                    try
//                    {
//                        using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//                        {
//                            await conn.OpenAsync();

//                            // Атомарный запрос: сбросит дату выгрузки на 2000 год ТОЛЬКО если 
//                            // последний сброс был БОЛЕЕ 3-х суток назад (или его вообще никогда не было).
//                            string query = @"
//                        UPDATE public.constants 
//                        SET last_date_download_bonus_clients = @resetDate,
//                            last_date_reset_bonus_clients = @nowDate
//                        WHERE last_date_reset_bonus_clients IS NULL 
//                           OR last_date_reset_bonus_clients < (CURRENT_TIMESTAMP - INTERVAL '3 days')";

//                            using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
//                            {
//                                cmd.Parameters.AddWithValue("@resetDate", new DateTime(2000, 1, 1));
//                                cmd.Parameters.AddWithValue("@nowDate", DateTime.Now);

//                                // ExecuteNonQuery вернет количество измененных строк
//                                int rowsAffected = await cmd.ExecuteNonQueryAsync();

//                                if (rowsAffected > 0)
//                                {
//                                    // Строка обновилась, значит прошло больше 3-х суток. Мы сделали сброс!
//                                    Console.WriteLine("Дата синхронизации УСПЕШНО сброшена на 01.01.2000. При следующем цикле пойдет полная выгрузка.");

//                                    // Если нужно, чтобы полная выгрузка началась прямо сейчас же, раскомментируйте:
//                                    // await load_bonus_clients_internal(false); 
//                                }
//                                else
//                                {
//                                    // Строка НЕ обновилась (rowsAffected == 0). 
//                                    // Это значит, что в колонке last_date_reset_bonus_clients стоит дата свежее, чем 3 дня назад.
//                                    Console.WriteLine("Сброс даты синхронизации УЖЕ ВЫПОЛНЯЛСЯ за последние 3 суток. Повторный сброс отменен.");
//                                }
//                            }
//                        }
//                    }
//                    catch (Exception ex)
//                    {
//                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка при сбросе даты синхронизации клиентов");
//                    }
//                    break;

//                case ClientsCompareResult.Error:
//                    // Сеть отвалилась или БД упала. Ничего не делаем, попробуем в следующий раз.
//                    Console.WriteLine("Не удалось сверить количество. Пропуск.");
//                    break;
//            }
//        }

//        public class CountResult
//        {
//            public int count { get; set; }
//        }

//        private async Task<ClientsCompareResult> CheckClientsCountSync()
//        {
//            int localCount = 0;
//            int serverCount = -1;

//            // === ШАГ 1: Получаем количество из ЛОКАЛЬНОЙ базы ===
//            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//            {
//                try
//                {
//                    await conn.OpenAsync();
//                    string query = "SELECT COUNT(1) FROM clients WHERE code <> ''";
//                    using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
//                    {
//                        object result = await command.ExecuteScalarAsync();
//                        if (result != null && result != DBNull.Value)
//                        {
//                            localCount = Convert.ToInt32(result);
//                        }
//                    }
//                }
//                catch (Exception ex)
//                {
//                    MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "CheckClientsCountSync (Локальная БД)");
//                    return ClientsCompareResult.Error;
//                }
//            }

//            if (!MainStaticClass.service_is_worker()) return ClientsCompareResult.Error;

//            string nick_shop = MainStaticClass.Nick_Shop.Trim();
//            string code_shop = MainStaticClass.Code_Shop.Trim();
//            if (string.IsNullOrWhiteSpace(nick_shop) || string.IsNullOrWhiteSpace(code_shop)) return ClientsCompareResult.Error;

//            // === ШАГ 2: Запрос к серверу ===
//            try
//            {
//                DS ds = await ServiceLocator.DsAsync();
//                ds.Timeout = 20000;

//                string count_day = CryptorEngine.get_count_day();
//                string key = nick_shop + count_day + code_shop;
//                string payload = $"{nick_shop}|{DateTime.Now.Ticks}|{code_shop}";
//                string encrypt_string = CryptorEngine.Encrypt(payload, true, key);

//                string answer = ds.GetDiscountClientsCount(nick_shop, encrypt_string, "4");

//                if (answer == "-1")
//                {
//                    MainStaticClass.WriteRecordErrorLog("Сервер вернул -1", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "");
//                    return ClientsCompareResult.Error;
//                }

//                string decrypt_answer = CryptorEngine.Decrypt(answer, true, key);
//                dynamic serverData = JsonConvert.DeserializeObject(decrypt_answer);

//                if (serverData != null && serverData.count != null)
//                {
//                    serverCount = (int)serverData.count;
//                }
//                else
//                {
//                    return ClientsCompareResult.Error;
//                }

//                // === ШАГ 3: СРАВНЕНИЕ С УЧЕТОМ ПОРОГА ===

//                // Допустимая разница. Если расхождение больше этого значения - это проблема.
//                // Настройте это число под ваши реалии (например, 100 или 500)
//                const int CRITICAL_THRESHOLD = 5000;

//                // Считаем разницу по модулю (неважно, локальных больше или серверных)
//                int difference = Math.Abs(localCount - serverCount);

//                Console.WriteLine($"[СВЕРКА КЛИЕНТОВ] Локально: {localCount} | Сервер: {serverCount} | Разница: {difference}");

//                if (difference == 0)
//                {
//                    return ClientsCompareResult.Equals;
//                }
//                else if (difference <= CRITICAL_THRESHOLD)
//                {
//                    // Разница есть, но она в пределах нормы (например, 20 человек)
//                    MainStaticClass.WriteRecordErrorLog($"Незначительная рассинхронизация клиентов. Локально: {localCount}, Сервер: {serverCount}", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "ВНИМАНИЕ");
//                    return ClientsCompareResult.MinorDifference;
//                }
//                else
//                {
//                    // Разница критическая (например, 1000 человек)
//                    MainStaticClass.WriteRecordErrorLog($"КРИТИЧЕСКАЯ рассинхронизация клиентов! Локально: {localCount}, Сервер: {serverCount}", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "ОШИБКА СИНХРОНИЗАЦИИ");
//                    return ClientsCompareResult.MajorDifference;
//                }
//            }
//            catch (System.Net.WebException ex)
//            {
//                HandleWebException(ex, "CheckClientsCountSync");
//                return ClientsCompareResult.Error;
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "CheckClientsCountSync (Ошибка при сверке)");
//                return ClientsCompareResult.Error;
//            }
//        }

//        public enum ClientsCompareResult
//        {
//            Equals,          // Идеальное совпадение (или разница = 0)
//            MinorDifference, // Небольшая разница (в пределах допуска, не страшно)
//            MajorDifference, // Критическая разница (явная проблема, нужен перезалив)
//            Error            // Техническая ошибка (упала БД, нет сети и т.д.)
//        }

//        private async Task UploadPhoneClients()
//        {
//            //StringBuilder sb = new StringBuilder();
//            PhonesClients phonesClients = new PhonesClients();
//            phonesClients.CodeShop = MainStaticClass.Code_Shop;
//            phonesClients.NickShop = MainStaticClass.Nick_Shop;
//            phonesClients.ListPhoneClient = new List<PhoneClient>();

//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();

//            try
//            {
//                conn.Open();
//                string query = " SELECT barcode, phone  FROM temp_phone_clients; ";
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                NpgsqlDataReader reader = command.ExecuteReader();
//                while (reader.Read())
//                {
//                    PhoneClient phoneClient = new PhoneClient();
//                    phoneClient.NumPhone = reader["phone"].ToString().Trim();
//                    phoneClient.ClientCode = reader["barcode"].ToString();
//                    phonesClients.ListPhoneClient.Add(phoneClient);
//                }
//                reader.Close();
//                reader.Dispose();

//                if (phonesClients.ListPhoneClient.Count == 0)
//                {
//                    return;
//                }

//                if (!MainStaticClass.service_is_worker())
//                {
//                    //MessageBox.Show("Веб сервис недоступен");
//                    return;
//                }

//                DS ds = await ServiceLocator.DsAsync();
//                ds.Timeout = 20000;

//                //Получить параметра для запроса на сервер 
//                string nick_shop = MainStaticClass.Nick_Shop.Trim();
//                if (nick_shop.Trim().Length == 0)
//                {
//                    //MessageBox.Show(" Не удалось получить название магазина ");
//                    return;
//                }

//                string code_shop = MainStaticClass.Code_Shop.Trim();
//                if (code_shop.Trim().Length == 0)
//                {
//                    //MessageBox.Show(" Не удалось получить код магазина ");
//                    return;
//                }

//                string count_day = CryptorEngine.get_count_day();
//                string key = nick_shop.Trim() + count_day.Trim() + code_shop.Trim();
//                string data = JsonConvert.SerializeObject(phonesClients, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
//                string encrypt_string = CryptorEngine.Encrypt(data, true, key);
//                //string answer = ds.UploadPhoneClients(nick_shop, encrypt_string,MainStaticClass.GetWorkSchema.ToString());
//                string answer = ds.UploadPhoneClients(nick_shop, encrypt_string, "4");
//                if (answer == "1")
//                {
//                    query = "DELETE FROM temp_phone_clients";
//                    command = new NpgsqlCommand(query, conn);
//                    command.ExecuteNonQuery();
//                    command.Dispose();
//                }
//                else
//                {
//                    //MessageBox.Show("Произошли ошибки на сервере при передаче телефонов клиентов");
//                    MainStaticClass.WriteRecordErrorLog("Произошли ошибки на сервере при передаче телефонов клиентов", "UploadPhoneClients", 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию о телефонах клиентов");
//                }
//                conn.Close();
//            }
//            catch (System.Net.WebException ex)
//            {
//                HandleWebException(ex, "UploadPhoneClients");
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию о телефонах клиентов");
//            }
//            finally
//            {
//                if (conn.State == ConnectionState.Open)
//                {
//                    conn.Close();
//                }
//            }
//        }

//        // Вспомогательные классы OpenCloseShop, CdnLogs, DeletedItem, RecordsErrorLog оставляем без изменений
//        // ...
//        class OpenCloseShop { public DateTime? Open { get; set; } public DateTime? Close { get; set; } public DateTime Date { get; set; } public bool ItsSent { get; set; } }

//        private async Task sent_open_close_shop()
//        {
//            // Получаем данные из БД
//            List<OpenCloseShop> closeShops = await get_open_close_shop();

//            if (closeShops.Count == 0) return;

//            try
//            {
//                //DS ds = MainStaticClass.get_ds();
//                DS ds = await ServiceLocator.DsAsync();
//                ds.Timeout = 20000;

//                string nick_shop = MainStaticClass.Nick_Shop.Trim();
//                if (string.IsNullOrEmpty(nick_shop)) return;

//                string code_shop = MainStaticClass.Code_Shop.Trim();
//                if (string.IsNullOrEmpty(code_shop)) return;

//                string count_day = CryptorEngine.get_count_day();
//                string key = nick_shop + count_day + code_shop;

//                string data = JsonConvert.SerializeObject(closeShops, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
//                string data_crypt = CryptorEngine.Encrypt(data, true, key);

//                // Вызов веб-метода
//                bool result = ds.UploadOpeningClosingShops(nick_shop, data_crypt, "4");

//                if (result)
//                {
//                    MarkShopsAsSent(closeShops);
//                }
//            }
//            catch (System.Net.WebException ex)
//            {
//                HandleWebException(ex, "sent_open_close_shop");
//            }
//            // 2. Ловим остальные ошибки (JSON, БД при записи и т.д.)
//            catch (Exception ex)
//            {
//                // Кэш веб-сервиса НЕ сбрасываем, так как проблема скорее всего не в сети
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "sent_open_close_shop");
//            }
//        }

//        private void MarkShopsAsSent(List<OpenCloseShop> shops)
//        {
//            if (shops == null || shops.Count == 0) return;
//            using (var conn = MainStaticClass.NpgsqlConn())
//            {
//                conn.Open();
//                using (var transaction = conn.BeginTransaction())
//                {
//                    try
//                    {
//                        foreach (var shop in shops)
//                        {
//                            string updateQuery = "UPDATE public.open_close_shop SET its_sent = true WHERE date = @date";
//                            using (var cmd = new NpgsqlCommand(updateQuery, conn, transaction))
//                            {
//                                cmd.Parameters.AddWithValue("@date", shop.Date.Date);
//                                cmd.ExecuteNonQuery();
//                            }
//                        }
//                        transaction.Commit();
//                    }
//                    catch (Exception ex)
//                    {
//                        transaction.Rollback();
//                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка при обновлении its_sent");
//                    }
//                }
//            }
//        }

//        private async Task<List<OpenCloseShop>> get_open_close_shop()
//        {
//            List<OpenCloseShop> openCloseShops = new List<OpenCloseShop>();
//            using (var conn = MainStaticClass.NpgsqlConn())
//            {
//                try
//                {
//                    conn.Open();
//                    string query = "SELECT open, close, date, its_sent FROM public.open_close_shop WHERE its_sent = false;";
//                    using (var command = new NpgsqlCommand(query, conn))
//                    using (var reader = command.ExecuteReader())
//                    {
//                        int openOrdinal = reader.GetOrdinal("open");
//                        int closeOrdinal = reader.GetOrdinal("close");
//                        int dateOrdinal = reader.GetOrdinal("date");
//                        int itsSentOrdinal = reader.GetOrdinal("its_sent");
//                        while (reader.Read())
//                        {
//                            var openCloseShop = new OpenCloseShop
//                            {
//                                Open = reader.IsDBNull(openOrdinal) ? (DateTime?)null : reader.GetDateTime(openOrdinal),
//                                Close = reader.IsDBNull(closeOrdinal) ? (DateTime?)null : reader.GetDateTime(closeOrdinal),
//                                Date = reader.GetDateTime(dateOrdinal),
//                                ItsSent = reader.GetBoolean(itsSentOrdinal)
//                            };
//                            openCloseShops.Add(openCloseShop);
//                        }
//                    }
//                }
//                catch (NpgsqlException ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Отправка даты открытия/закрытия магазина"); }
//                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Отправка даты открытия/закрытия магазина"); }
//            }
//            return openCloseShops;
//        }

//        public class CdnLogs { public List<CdnLog> ListCdnLog { get; set; } }
//        public class CdnLog
//        {
//            public string NumCash { get; set; }
//            public string CdnAnswer { get; set; }
//            public string DateShop { get; set; }
//            public string NumDoc { get; set; }
//            public string Mark { get; set; }
//            public string Status { get; set; }
//        }

//        private async Task send_cdn_logs()
//        {
//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
//            try
//            {
//                string query = "SELECT num_cash, date, cdn_answer, numdoc, is_sent, mark, status FROM cdn_log WHERE is_sent=0;";
//                conn.Open();
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                NpgsqlDataReader reader = command.ExecuteReader();
//                CdnLogs logs = new CdnLogs();
//                logs.ListCdnLog = new List<CdnLog>();
//                while (reader.Read())
//                {
//                    CdnLog log = new CdnLog();
//                    log.CdnAnswer = reader["cdn_answer"].ToString();
//                    log.Mark = reader["mark"].ToString();
//                    log.NumCash = MainStaticClass.CashDeskNumber.ToString();
//                    log.NumDoc = reader["numdoc"].ToString();
//                    log.DateShop = Convert.ToDateTime(reader["date"]).ToString("dd-MM-yyyy HH:mm:ss");
//                    log.Status = reader["status"].ToString();
//                    logs.ListCdnLog.Add(log);
//                }
//                reader.Close(); // Важно закрыть ридер перед выполнением следующих команд (Update)

//                if (logs.ListCdnLog.Count > 0)
//                {
//                    //DS ds = MainStaticClass.get_ds();
//                    DS ds = await ServiceLocator.DsAsync();
//                    ds.Timeout = 20000;
//                    string nick_shop = MainStaticClass.Nick_Shop.Trim();
//                    if (nick_shop.Trim().Length == 0) return;
//                    string code_shop = MainStaticClass.Code_Shop.Trim();
//                    if (code_shop.Trim().Length == 0) return;
//                    string count_day = CryptorEngine.get_count_day();
//                    string key = nick_shop.Trim() + count_day.Trim() + code_shop.Trim();

//                    bool result_web_quey = false;
//                    string data = JsonConvert.SerializeObject(logs, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
//                    string data_crypt = CryptorEngine.Encrypt(data, true, key);

//                    result_web_quey = ds.UploadCDNLogsPortionJason(nick_shop, data_crypt, MainStaticClass.GetWorkSchema.ToString());

//                    if (result_web_quey)
//                    {
//                        foreach (CdnLog log in logs.ListCdnLog)
//                        {
//                            // ✅ ИСПРАВЛЕНО: Параметризованный запрос (безопасно и надежно)
//                            query = "UPDATE cdn_log SET is_sent = 1 WHERE date = @date";
//                            using (NpgsqlCommand updateCmd = new NpgsqlCommand(query, conn))
//                            {
//                                updateCmd.Parameters.AddWithValue("@date", DateTime.Parse(log.DateShop));
//                                updateCmd.ExecuteNonQuery();
//                            }
//                        }
//                    }
//                }
//            }
//            catch (System.Net.WebException ex)
//            {
//                HandleWebException(ex, "send_cdn_logs");
//            }
//            // 2. Ошибки PostgreSQL - кэш веб-сервиса НЕ трогаем
//            catch (NpgsqlException ex)
//            {
//                Console.WriteLine($"[DB] Ошибка БД: {ex.Message}");
//            }
//            // 3. Прочие ошибки (сериализация и т.д.) - кэш НЕ трогаем
//            catch (Exception ex)
//            {
//                Console.WriteLine($"[Error] Общая ошибка: {ex.Message}");
//            }
//            finally
//            {
//                if (conn.State == ConnectionState.Open) conn.Close();
//            }
//        }

//        /// <summary>
//        /// Централизованная обработка ошибок сети.
//        /// Сбрасывает кэш DNS при таймауте или недоступности сервера.
//        /// </summary>
//        private void HandleWebException(System.Net.WebException ex, string context)
//        {
//            if (ex.Status == System.Net.WebExceptionStatus.Timeout ||
//                ex.Status == System.Net.WebExceptionStatus.ConnectFailure)
//            {
//                Console.WriteLine($"[WebService] {context}: Ошибка сети ({ex.Status}). Сброс кэша DNS...");
//                MainStaticClass.ResetDsCache();
//            }
//            else
//            {
//                // Для ошибок протокола (404, 500) кэш не сбрасываем, просто пишем лог
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, $"{context} (WebException: {ex.Status})");
//            }
//        }

//        public class DeletedItem
//        {
//            public string num_doc { get; set; }
//            public string num_cash { get; set; }
//            public string date_time_start { get; set; }
//            public string date_time_action { get; set; }
//            public string tovar { get; set; }
//            public string quantity { get; set; }
//            public string type_of_operation { get; set; }
//            public string guid { get; set; }
//            public string autor { get; set; }
//            public string reason { get; set; }
//        }

//        public class DeletedItems : IDisposable
//        {
//            public string Version { get; set; }
//            public string NickShop { get; set; }
//            public string CodeShop { get; set; }
//            public List<DeletedItem> ListDeletedItem { get; set; }
//            void IDisposable.Dispose() { }
//        }

//        private async Task UploadDeletedItems()
//        {
//            DeletedItems deletedItems = new DeletedItems();
//            deletedItems.CodeShop = MainStaticClass.Code_Shop;
//            deletedItems.NickShop = MainStaticClass.Nick_Shop;
//            deletedItems.ListDeletedItem = new List<DeletedItem>();
//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();

//            try
//            {
//                conn.Open();
//                string query = "SELECT num_doc, num_cash, date_time_start, date_time_action, tovar, quantity, type_of_operation,guid,reason FROM deleted_items;";
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                NpgsqlDataReader reader = command.ExecuteReader();
//                while (reader.Read())
//                {
//                    DeletedItem deletedItem = new DeletedItem();
//                    deletedItem.num_doc = reader["num_doc"].ToString();
//                    deletedItem.num_cash = reader["num_cash"].ToString();
//                    deletedItem.date_time_start = reader["date_time_start"].ToString();
//                    deletedItem.date_time_action = reader["date_time_action"].ToString();
//                    deletedItem.tovar = reader["tovar"].ToString();
//                    deletedItem.quantity = reader["quantity"].ToString();
//                    deletedItem.type_of_operation = reader["type_of_operation"].ToString();
//                    deletedItem.guid = reader["guid"].ToString();
//                    deletedItem.autor = MainStaticClass.CashOperatorInn;
//                    deletedItem.reason = reader["reason"].ToString();
//                    deletedItems.ListDeletedItem.Add(deletedItem);
//                }
//                reader.Close();
//                reader.Dispose();

//                if (deletedItems.ListDeletedItem.Count == 0) return;

//                if (!MainStaticClass.service_is_worker()) return;

//                //DS ds = MainStaticClass.get_ds();
//                DS ds = await ServiceLocator.DsAsync();
//                ds.Timeout = 20000;

//                string nick_shop = MainStaticClass.Nick_Shop.Trim();
//                if (nick_shop.Trim().Length == 0) { Console.WriteLine("Не удалось получить название магазина (UploadDeletedItems)"); return; }

//                string code_shop = MainStaticClass.Code_Shop.Trim();
//                if (code_shop.Trim().Length == 0) { Console.WriteLine("Не удалось получить код магазина (UploadDeletedItems)"); return; }

//                string count_day = CryptorEngine.get_count_day();
//                string key = nick_shop.Trim() + count_day.Trim() + code_shop.Trim();
//                string data = JsonConvert.SerializeObject(deletedItems, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
//                string encrypt_string = CryptorEngine.Encrypt(data, true, key);
//                string answer = ds.UploadDeletedItems(nick_shop, encrypt_string, MainStaticClass.GetWorkSchema.ToString());

//                if (answer == "1")
//                {
//                    query = "DELETE FROM deleted_items";
//                    command = new NpgsqlCommand(query, conn);
//                    command.ExecuteNonQuery();
//                }
//                else { MainStaticClass.WriteRecordErrorLog("Произошли ошибки при передаче удаленных строк", "UploadDeletedItems", 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию об удаленных строках"); }
//                command.Dispose();
//                conn.Close();
//            }
//            catch (System.Net.WebException ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "UploadDeletedItems");
//                HandleWebException(ex, "UploadDeletedItems");
//            }
//            // 2. Ловим остальные ошибки (JSON, БД при записи и т.д.)
//            catch (Exception ex)
//            {
//                // Кэш веб-сервиса НЕ сбрасываем, так как проблема скорее всего не в сети
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "UploadDeletedItems");
//            }
//            finally { if (conn.State == ConnectionState.Open) conn.Close(); }
//        }

//        private async Task UploadErrorsLog()
//        {
//            try
//            {
//                var recordsErrorLog = ReadErrorLogsFromDatabase();
//                if (recordsErrorLog.ErrorLogs.Count > 0)
//                {
//                    bool uploadResult = await UploadErrorLogsToServer(recordsErrorLog);
//                    if (uploadResult) DeleteErrorLogsFromDatabase(recordsErrorLog);
//                }
//            }
//            catch (System.Net.WebException ex)
//            {
//                HandleWebException(ex, "UploadErrorsLog");
//            }
//            // 2. Остальные ошибки (БД, JSON)
//            catch (Exception ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Произошла ошибка при загрузке логов ошибок");
//            }
//        }

//        public class RecordsErrorLog { public string Shop { get; set; } public short CashDeskNumber { get; set; } public List<RecordErrorLog> ErrorLogs { get; set; } = new List<RecordErrorLog>(); }
//        public class RecordErrorLog { public string ErrorMessage { get; set; } public string MethodName { get; set; } public long NumDoc { get; set; } public string Description { get; set; } public DateTime DateTimeRecord { get; set; } }

//        private RecordsErrorLog ReadErrorLogsFromDatabase()
//        {
//            RecordsErrorLog recordsErrorLog = new RecordsErrorLog();
//            recordsErrorLog.Shop = MainStaticClass.Nick_Shop;
//            recordsErrorLog.CashDeskNumber = Convert.ToInt16(MainStaticClass.CashDeskNumber);

//            using (var connection = MainStaticClass.NpgsqlConn())
//            {
//                connection.Open();
//                string query = "SELECT error_message, date_time_record, num_doc, method_name, description FROM public.errors_log";
//                using (var command = new NpgsqlCommand(query, connection))
//                using (var reader = command.ExecuteReader())
//                {
//                    while (reader.Read())
//                    {
//                        var logError = new RecordErrorLog
//                        {
//                            ErrorMessage = reader["error_message"].ToString().Trim(),
//                            DateTimeRecord = reader.GetDateTime(reader.GetOrdinal("date_time_record")),
//                            NumDoc = reader.GetInt64(reader.GetOrdinal("num_doc")),
//                            MethodName = reader["method_name"].ToString().Trim(),
//                            Description = reader["description"].ToString().Trim()
//                        };
//                        recordsErrorLog.ErrorLogs.Add(logError);
//                    }
//                }
//            }
//            return recordsErrorLog;
//        }

//        private async Task<bool> UploadErrorLogsToServer(RecordsErrorLog recordsErrorLog)
//        {
//            string nick_shop = MainStaticClass.Nick_Shop.Trim();
//            string code_shop = MainStaticClass.Code_Shop.Trim();
//            if (string.IsNullOrEmpty(nick_shop) || string.IsNullOrEmpty(code_shop)) return false;

//            string count_day = CryptorEngine.get_count_day();
//            string key = nick_shop + count_day + code_shop;
//            string data = JsonConvert.SerializeObject(recordsErrorLog, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
//            string data_crypt = CryptorEngine.Encrypt(data, true, key);

//            //DS ds = MainStaticClass.get_ds();
//            DS ds = await ServiceLocator.DsAsync();
//            ds.Timeout = 20000;

//            // ✅ УБРАЛИ try-catch. Теперь, если сервер упадет (Timeout), исключение полетит в UploadErrorsLog
//            return ds.UploadErrorLogPortionJson(nick_shop, data_crypt, MainStaticClass.GetWorkSchema.ToString());
//        }

//        private void DeleteErrorLogsFromDatabase(RecordsErrorLog recordsErrorLog)
//        {
//            using (var connection = MainStaticClass.NpgsqlConn())
//            {
//                connection.Open();
//                foreach (var recordErrorLog in recordsErrorLog.ErrorLogs)
//                {
//                    string query = "DELETE FROM public.errors_log WHERE date_time_record = @DateTimeRecord";
//                    using (var command = new NpgsqlCommand(query, connection))
//                    {
//                        command.Parameters.AddWithValue("@DateTimeRecord", recordErrorLog.DateTimeRecord);
//                        command.ExecuteNonQuery();
//                    }
//                }
//            }
//        }

//        private void get_cdn_with_start() { CDN.CDN_List list = MainStaticClass.CDN_List; }

//        private async Task LoadCdnWithStartAsync(CancellationToken externalToken)
//        {
//            try
//            {
//                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(externalToken);
//                linkedCts.CancelAfter(TimeSpan.FromSeconds(60));
//                await Task.Run(() => get_cdn_with_start(), linkedCts.Token);
//            }
//            catch (OperationCanceledException) { Console.WriteLine("Загрузка CDN отменена (таймаут или закрытие окна)."); }
//            catch (Exception ex) { await MessageBoxHelper.Show($"При загрузке CDN произошла ошибка: {ex.Message}", "Загрузка CDN", this); }
//        }

//        private async Task CheckFilesAndFolders()
//        {
//            try
//            {
//                string startupPath = AppContext.BaseDirectory;
//                string folderPathPictures = Path.Combine(startupPath, "Pictures2");
//                await Task.Run(() =>
//                {
//                    if (!Directory.Exists(folderPathPictures))
//                    {
//                        Directory.CreateDirectory(folderPathPictures);
//                        Console.WriteLine($"Папка создана: {folderPathPictures}");
//                    }
//                    else { _ = ClearFolder(folderPathPictures); Console.WriteLine($"Папка очищена: {folderPathPictures}"); }
//                });
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Проверка/создание файлов и папок");
//                await Dispatcher.UIThread.InvokeAsync(async () => { await MessageBoxHelper.Show($"Ошибка при работе с папкой Pictures2: {ex.Message}", "Ошибка", this); });
//            }
//        }

//        private async Task ClearFolder(string folderPath)
//        {
//            try
//            {
//                foreach (string file in Directory.GetFiles(folderPath)) { try { File.Delete(file); } catch (Exception ex) { Console.WriteLine($"Не удалось удалить файл {file}: {ex.Message}"); } }
//                foreach (string subFolder in Directory.GetDirectories(folderPath)) { try { Directory.Delete(subFolder, true); } catch (Exception ex) { Console.WriteLine($"Не удалось удалить папку {subFolder}: {ex.Message}"); } }
//            }
//            catch (Exception ex) { throw new Exception($"Ошибка при очистке папки {folderPath}: {ex.Message}", ex); }
//        }

//        private async Task loadBonusClients()
//        {
//            await CheckCorectClients();
//            LoadDataWebService ld = new LoadDataWebService();
//            await Task.Run(() => ld.load_bonus_clients(false));
//        }

//        // ✅ Пункт 3 и 4: Исправленный метод
//        private async Task<int> check_system_taxation()
//        {
//            int result = 0;
//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
//            try
//            {
//                conn.Open();
//                string query = "SELECT system_taxation FROM constants";
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                result = Convert.ToInt16(command.ExecuteScalar());
//            }
//            catch (NpgsqlException ex)
//            {
//                // ✅ Пункт 4: Dispatcher и передача this
//                await Dispatcher.UIThread.InvokeAsync(async () =>
//                {
//                    await MessageBoxHelper.Show("Ошибка sql check_system_taxation " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
//                });
//            }
//            catch (Exception ex)
//            {
//                // ✅ Пункт 4: Dispatcher и передача this
//                await Dispatcher.UIThread.InvokeAsync(async () =>
//                {
//                    await MessageBoxHelper.Show("Общая ошибка check_system_taxation " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
//                });
//            }
//            finally
//            {
//                // ✅ Пункт 3: Убран дубликат проверки
//                if (conn.State == ConnectionState.Open)
//                {
//                    await conn.CloseAsync();
//                }
//            }
//            return result;
//        }

//        private void InitializeComponent()
//        {
//            AvaloniaXamlLoader.Load(this);
//        }
//    }
//}


using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Cash8Avalon.ViewModels;
using Newtonsoft.Json;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;


namespace Cash8Avalon
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer _unloadingTimer;
        private MainViewModel _viewModel;
        private bool _isReallyClosing = false;

        // ✅ Пункт 1: Флаг для защиты от доступа к уничтоженному UI
        private bool _isDisposed = false;

        private CancellationTokenSource _lifetimeCts;
        // ✅ ДОБАВЬТЕ ЭТО ПОЛЕ для защиты от повторного запуска
        private bool _isClosingInProgress = false;

        private bool _isGetUsersStarted = false;

        public MainWindow()
        {
            InitializeComponent();
            _lifetimeCts = new CancellationTokenSource();
            InitializeUnloadingTimer();

            _viewModel = new MainViewModel();
            DataContext = _viewModel;

            this.Closing += MainWindow_Closing;
            // ✅ Пункт 2: Подписываемся на событие закрытия для финальной очистки
            this.Closed += MainWindow_Closed;
        }

        /// <summary>
        /// Безопасный показ сообщения. Защита от гонки состояний при закрытии окна.
        /// </summary>
        private async Task ShowSafeMessage(string message, string title,
            MessageBoxButton buttons = MessageBoxButton.OK,
            MessageBoxType type = MessageBoxType.Info)
        {
            // 1. Проверка, что окно живое
            if (_isDisposed || !this.IsVisible) return;

            try
            {
                // 2. Передаем this как владельца (решает проблему фокуса)
                await MessageBoxHelper.Show(message, title, buttons, type, this);
            }
            catch (ObjectDisposedException)
            {
                // Игнорируем, если окно уничтожилось в момент показа
                Console.WriteLine("[UI] Попытка показать MessageBox на уничтоженном окне.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UI] Ошибка при показе MessageBox: {ex.Message}");
            }
        }

        // ✅ Пункт 2: Реализация метода финальной очистки        
        private void MainWindow_Closed(object? sender, EventArgs e)
        {
            Console.WriteLine("[MainWindow] Финальная очистка (Closed)");

            // Отписываемся, чтобы избежать повторных вызовов
            this.Closed -= MainWindow_Closed;
            // ✅ Закрываем соединение с ККТ АТОЛ
            // Вызываем СИНХРОННО и до остальной очистки: процесс не должен завершиться,
            // пока libfptr не освободил USB-устройство
            try
            {
                MainStaticClass.CloseFn(); // подставьте ваш класс, где живёт IFptr
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MainWindow] Ошибка закрытия ККТ: {ex.Message}");
            }

            // ✅ Очищаем DataContext для помощи GC
            this.DataContext = null;

            // Обнуляем ссылки для GC
            _viewModel = null;
            _lifetimeCts = null;
            _unloadingTimer = null;
            Environment.Exit(0);
            Console.WriteLine("[MainWindow] Все ресурсы освобождены");
        }

        //private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
        //{
        //    // ✅ 1. Защита от повторного нажатия (Решает проблему "цикла")
        //    if (_isClosingInProgress)
        //    {
        //        e.Cancel = true; // Отменяем попытку закрыть повторно, пока идет процесс
        //        return;
        //    }

        //    if (_isReallyClosing) return;

        //    // ✅ 2. Устанавливаем флаг и блокируем интерфейс сразу
        //    _isClosingInProgress = true;
        //    e.Cancel = true;
        //    this.IsEnabled = false; // Блокируем главное окно, чтобы пользователь не кликал по нему

        //    _unloadingTimer?.Stop();

        //    // 3. Окно ожидания — общий SplashProgress (та же заставка, что при старте программы)
        //    var waitSplash = new SplashProgress(new SplashProgressOptions
        //    {
        //        Title = "Завершение работы",
        //        HeaderText = "Завершение работы...",
        //        // ✅ Текст нейтральный, чтобы не пугать пользователя, если сеть отвалится
        //        InitialMessage = "Идёт отправка данных на сервер.\nПожалуйста, подождите...",
        //        AccentHex = "#2196F3",
        //        AccentBackgroundHex = "#E3F2FD",
        //        Decorations = WindowDecorations.BorderOnly,
        //        ShowShadow = false,
        //        ShowDoneState = false,
        //        ResultHoldMs = 0
        //    });

        //    // ✅ Показываем окно ожидания поверх заблокированного главного окна
        //    waitSplash.Show(this);

        //    var stopwatch = new Stopwatch();
        //    stopwatch.Start();

        //    // ✅ Закрываем остальные окна (Cash_check и т.д.)
        //    await Dispatcher.UIThread.InvokeAsync(() =>
        //    {
        //        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
        //        {
        //            // Закрываем все окна, кроме главного и окна ожидания
        //            var windowsToClose = desktopLifetime.Windows.Where(w => w != this && w != waitSplash.Window && w.IsVisible).ToList();
        //            foreach (var win in windowsToClose) { try { win.Close(); } catch { } }
        //        }
        //    }, DispatcherPriority.Background);

        //    // Даем время на закрытие дочерних окон
        //    await Task.Delay(100);

        //    // 4. ВЫГРУЗКА ДАННЫХ (с жестким таймаутом)
        //    try
        //    {
        //        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Начало выгрузки...");

        //        // ✅ Запускаем задачу выгрузки, НЕ ожидая её (нет await).
        //        // Используем _lifetimeCts.Token, чтобы можно было послать сигнал отмены.
        //        // 1. Создаем объект для передачи прогресса (обновляет текст в окне ожидания)
        //        var progress = waitSplash.CreateProgress();

        //        // 2. Передаем progress вторым аргументом!
        //        var unloadTask = PerformUnloadAsync(_lifetimeCts.Token, progress);

        //        // ✅ Запускаем таймер "нетерпения" (25 секунд)
        //        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(25));

        //        // ✅ Ждем: кто закончится первым? Задача или Таймер?
        //        var completedTask = await Task.WhenAny(unloadTask, timeoutTask);

        //        if (completedTask == timeoutTask)
        //        {
        //            // Сработал таймер! Прошло 25 секунд.
        //            Console.WriteLine($"⚠ Таймаут! Выгрузка не успела завершиться за 25 сек. Принудительное закрытие.");
        //            MainStaticClass.WriteRecordErrorLog("Таймаут выгрузки (25 сек). Приложение закрыто принудительно.", "MainWindow_Closing", 0, MainStaticClass.CashDeskNumber, "Timeout");

        //            // Просим задачу остановиться
        //            if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
        //            {
        //                _lifetimeCts.Cancel();
        //            }

        //            // ✅ ИСПРАВЛЕНИЕ: "Наблюдаем" за брошенной задачей, чтобы не потерять ошибку
        //            _ = unloadTask.ContinueWith(t =>
        //            {
        //                if (t.IsFaulted && t.Exception?.InnerException is not OperationCanceledException)
        //                {
        //                    Console.WriteLine($"[Background] Ошибка выгрузки: {t.Exception?.InnerException?.Message}");
        //                    MainStaticClass.WriteRecordErrorLog(t.Exception?.InnerException, 0, MainStaticClass.CashDeskNumber, "UnloadAsync (background)");
        //                }
        //            }, TaskScheduler.Default);
        //        }
        //        else
        //        {
        //            // Задача завершилась РАНЬШЕ таймера (успех или ошибка внутри задачи)
        //            // Теперь проверяем, не упала ли она с ошибкой
        //            try
        //            {
        //                await unloadTask; // Получаем результат (или исключение)
        //                Console.WriteLine($"✓ Выгрузка завершена успешно за {stopwatch.Elapsed.TotalSeconds:F1} сек");
        //            }
        //            catch (Exception ex)
        //            {
        //                Console.WriteLine($"✗ Ошибка выгрузки: {ex.Message}");
        //                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка выгрузки при закрытии приложения");
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        // Общая ошибка (например, при создании задач)
        //        Console.WriteLine($"✗ Критическая ошибка в блоке закрытия: {ex.Message}");
        //    }
        //    finally
        //    {
        //        // 5. Финальная очистка
        //        stopwatch.Stop();

        //        // Заставка закрывается вместе со своим таймером и анимацией
        //        waitSplash.CloseSplash();

        //        if (_unloadingTimer != null)
        //        {
        //            _unloadingTimer.Tick -= UnloadingTimer_Tick;
        //        }

        //        if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
        //        {
        //            _lifetimeCts.Cancel();
        //        }

        //        if (MainStaticClass.MainWindow == this)
        //        {
        //            MainStaticClass.MainWindow = null;
        //        }

        //        _isDisposed = true;

        //        _lifetimeCts?.Dispose();
        //    }

        //    // ✅ Снимаем обработчик и закрываем окно
        //    _isReallyClosing = true;
        //    this.Closing -= MainWindow_Closing;
        //    this.Close();
        //}

        private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
        {
            // ✅ 1. Защита от повторного нажатия (Решает проблему "цикла")
            if (_isClosingInProgress)
            {
                e.Cancel = true; // Отменяем попытку закрыть повторно, пока идет процесс
                return;
            }

            if (_isReallyClosing) return;

            // ✅ 2. Устанавливаем флаг и блокируем интерфейс сразу
            _isClosingInProgress = true;
            e.Cancel = true;
            this.IsEnabled = false; // Блокируем главное окно, чтобы пользователь не кликал по нему

            _unloadingTimer?.Stop();

            // 3. Окно ожидания — общий SplashProgress (та же заставка, что при старте программы)
            var waitSplash = new SplashProgress(new SplashProgressOptions
            {
                Title = "Завершение работы",
                HeaderText = "Завершение работы...",
                // ✅ Текст нейтральный, чтобы не пугать пользователя, если сеть отвалится
                InitialMessage = "Идёт отправка данных на сервер.\nПожалуйста, подождите...",
                AccentHex = "#2196F3",
                AccentBackgroundHex = "#E3F2FD",
                Decorations = Avalonia.Controls.WindowDecorations.BorderOnly,
                ShowShadow = false,
                ShowDoneState = false,
                ResultHoldMs = 0
            });

            // ✅ Показываем окно ожидания поверх заблокированного главного окна
            waitSplash.Show(this);

            var stopwatch = new Stopwatch();
            stopwatch.Start();

            // ✅ Закрываем остальные окна (Cash_check и т.д.)
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
                {
                    // Закрываем все окна, кроме главного и окна ожидания
                    var windowsToClose = desktopLifetime.Windows.Where(w => w != this && w != waitSplash.Window && w.IsVisible).ToList();
                    foreach (var win in windowsToClose) { try { win.Close(); } catch { } }
                }
            }, DispatcherPriority.Background);

            // Даем время на закрытие дочерних окон
            await Task.Delay(100);

            // 4. ВЫГРУЗКА ДАННЫХ (с жестким таймаутом)
            try
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Начало выгрузки...");

                // ✅ Запускаем задачу выгрузки, НЕ ожидая её (нет await).
                // Используем _lifetimeCts.Token, чтобы можно было послать сигнал отмены.
                // 1. Создаем объект для передачи прогресса (обновляет текст в окне ожидания)
                var progress = waitSplash.CreateProgress();

                // 2. Передаем progress вторым аргументом!
                var unloadTask = PerformUnloadAsync(_lifetimeCts.Token, progress);

                // ✅ Запускаем таймер "нетерпения" (25 секунд)
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(25));

                // ✅ Ждем: кто закончится первым? Задача или Таймер?
                var completedTask = await Task.WhenAny(unloadTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    // Сработал таймер! Прошло 25 секунд.
                    Console.WriteLine($"⚠ Таймаут! Выгрузка не успела завершиться за 25 сек. Принудительное закрытие.");
                    MainStaticClass.WriteRecordErrorLog("Таймаут выгрузки (25 сек). Приложение закрыто принудительно.", "MainWindow_Closing", 0, MainStaticClass.CashDeskNumber, "Timeout");

                    // Просим задачу остановиться
                    if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
                    {
                        _lifetimeCts.Cancel();
                    }

                    // ✅ ИСПРАВЛЕНИЕ: "Наблюдаем" за брошенной задачей, чтобы не потерять ошибку
                    _ = unloadTask.ContinueWith(t =>
                    {
                        if (t.IsFaulted && t.Exception?.InnerException is not OperationCanceledException)
                        {
                            Console.WriteLine($"[Background] Ошибка выгрузки: {t.Exception?.InnerException?.Message}");
                            MainStaticClass.WriteRecordErrorLog(t.Exception?.InnerException, 0, MainStaticClass.CashDeskNumber, "UnloadAsync (background)");
                        }
                    }, TaskScheduler.Default);
                }
                else
                {
                    // Задача завершилась РАНЬШЕ таймера (успех или ошибка внутри задачи)
                    // Теперь проверяем, не упала ли она с ошибкой
                    try
                    {
                        await unloadTask; // Получаем результат (или исключение)
                        Console.WriteLine($"✓ Выгрузка завершена успешно за {stopwatch.Elapsed.TotalSeconds:F1} сек");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"✗ Ошибка выгрузки: {ex.Message}");
                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка выгрузки при закрытии приложения");
                    }
                }
            }
            catch (Exception ex)
            {
                // Общая ошибка (например, при создании задач)
                Console.WriteLine($"✗ Критическая ошибка в блоке закрытия: {ex.Message}");
            }
            finally
            {
                // 5. Финальная очистка
                stopwatch.Stop();

                // Заставка закрывается вместе со своим таймером и анимацией
                waitSplash.CloseSplash();

                if (_unloadingTimer != null)
                {
                    _unloadingTimer.Tick -= UnloadingTimer_Tick;
                }

                if (_lifetimeCts != null && !_lifetimeCts.IsCancellationRequested)
                {
                    _lifetimeCts.Cancel();
                }

                if (MainStaticClass.MainWindow == this)
                {
                    MainStaticClass.MainWindow = null;
                }

                _isDisposed = true;

                _lifetimeCts?.Dispose();
            }

            // ✅ Снимаем обработчик и закрываем окно
            _isReallyClosing = true;
            this.Closing -= MainWindow_Closing;
            this.Close();
        }

        private void InitializeUnloadingTimer()
        {
            _unloadingTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(5)
            };
            _unloadingTimer.Tick += UnloadingTimer_Tick;
        }

        private void CreateDefaultSettingsFile(string filePath)
        {
            string defaultSettings = @"[ip адрес сервера]
                127.0.0.1
                [имя базы данных]
                Cash_Place
                [сервисный пароль]
                1
                [порт сервера]
                5432
                [пароль postgres]
                a123456789
                [пользователь postgres]
                postgres";

            MainStaticClass.EncryptData(filePath, defaultSettings);
        }

        /// <summary>
        /// Показывает окно обновления и возвращает результат
        /// </summary>
        /// <returns>True — обновление успешно, False — отменено/ошибка</returns>
        private async Task<bool> ShowUpdateWindowModalAsync(bool show_phone)
        {
            try
            {
                var updateWindow = new LoadProgramFromInternet
                {
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    show_phone = show_phone
                };

                // ✅ Всегда используем ShowDialog — окно уже показано
                bool result = await updateWindow.ShowDialog(this);
                Console.WriteLine($"[Update] Результат: {result}");
                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка при показе окна обновления: {ex.Message}");
                return false;
            }
        }

        public async Task UpdateChecksIfDateValidAsync()
        {

            // 1. Проверяем условие: если СЕГОДНЯ меньше 01.07.2026
            DateTime limitDate = new DateTime(2026, 7, 17);

            if (DateTime.Today >= limitDate)
            {
                Console.WriteLine("Текущая дата больше или равна 17.07.2026. Запрос не выполняется.");
                return;
            }

            // Дата в формате ISO (YYYY-MM-DD) — самый безопасный способ передачи даты в PostgreSQL
            DateTime targetDate = new DateTime(2026, 6, 25);

            string sqlQuery = @"
            UPDATE public.checks_header 
                SET is_sent = 0, 
                its_print_p = true 
            WHERE date_time_write >= @targetDate
                AND extra = true 
                AND its_print = true 
                AND its_print_p IS NULL";

            try
            {
                using (var connection = MainStaticClass.NpgsqlConn())
                {
                    await connection.OpenAsync();

                    using (var command = new NpgsqlCommand(sqlQuery, connection))
                    {
                        command.Parameters.AddWithValue("@targetDate", targetDate);

                        int rowsAffected = await command.ExecuteNonQueryAsync();
                        Console.WriteLine($"Запрос успешно выполнен. Обновлено строк: {rowsAffected}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при выполнении запроса: {ex.Message}");
                // Здесь можно добавить логирование ошибки
            }
        }


        // ============================================================
        // ЗАПУСК ПРИЛОЖЕНИЯ: КОНВЕЙЕР ШАГОВ
        // ============================================================
        // Каждый шаг — отдельный метод с одной ответственностью.
        // RunStartupPipelineAsync управляет порядком и досрочным прерыванием запуска.
        // ============================================================

        protected override async void OnOpened(EventArgs e)
        {
            MainStaticClass.MainWindow = this;

            try
            {
                await RunStartupPipelineAsync(e);
            }
            catch (Exception ex)
            {
                // ✅ Защита async void: необработанное исключение больше не уронит приложение
                Console.WriteLine($"✗ Критическая ошибка OnOpened: {ex.Message}");
                if (!_isDisposed)
                {
                    await Task.Delay(150);
                    await ShowSafeMessage($"✗ Критическая ошибка: {ex.Message}", "Старт программы", MessageBoxButton.OK, MessageBoxType.Error);
                    this.Close();
                }
            }
        }

        /// <summary>
        /// Последовательность шагов запуска. Любой шаг может прервать конвейер.
        /// Порядок и точки возврата сохранены 1:1 с прежним методом OnOpened.
        /// </summary>
        private async Task RunStartupPipelineAsync(EventArgs e)
        {
            // Шаг 1. Геометрия окна (максимизация, Linux-хак с Topmost)
            await ApplyWindowLayoutAsync();

            // Шаг 2. Проверка свободного места на диске
            await CheckDiskSpaceAsync();
            if (_isDisposed) return;

            // Шаг 3. Файл настроек и загрузка конфигурации
            await EnsureSettingsFileAsync();
            await LoadConfigurationAsync(e);
            if (_isDisposed) return;

            // Шаг 4. Проверка обновлений (false — запуск прерван: обновились или окно закрыто)
            if (!await CheckForUpdatesAsync()) return;

            // Шаг 5. Синхронизация пользователей
            string usersSyncStatus = await SyncUsersAsync();
            if (_isDisposed) return;

            // Шаг 6. Авторизация
            bool loginSuccess = await AuthorizeAsync(usersSyncStatus);
            if (_isDisposed) return;

            // Шаг 7. ⚡ СРАЗУ после ввода пароля открываем окно списка чеков.
            // В самом открытии — ни одного обращения к БД и ФН.
            // Все прежние проверки (заголовок, БД, ФН, меню) уходят в фоновую задачу.
            if (loginSuccess)
            {
                OpenChecksListFast();
                _ = RunDeferredPostLoginChecksAsync();
            }
            else
            {
                this.Close();
            }

            // Бывший Шаг 8 (синхронизация времени) перенесён в RunDeferredPostLoginChecksAsync,
            // чтобы UI-поток оставался свободным для отрисовки списка чеков.
        }

        /// <summary>
        /// Шаг 1. Размеры окна: максимизация + Linux-хак с Topmost.
        /// </summary>
        private async Task ApplyWindowLayoutAsync()
        {
            await Task.Delay(50);

            if (OperatingSystem.IsLinux())
            {
                this.WindowState = WindowState.Maximized;
                var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
                if (screen != null)
                {
                    this.Width = screen.WorkingArea.Width;
                    this.Height = screen.WorkingArea.Height;
                    this.Position = new PixelPoint(0, 0);
                }
                this.Topmost = true;
                await Task.Delay(50);
                this.Topmost = false;
            }
            else
            {
                this.WindowState = WindowState.Maximized;
            }
        }

        /// <summary>
        /// Шаг 2. Проверка свободного места на диске (универсально: Windows + Linux).
        /// </summary>
        private async Task CheckDiskSpaceAsync()
        {
            try
            {
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                // В Windows вернет "C:\", в Linux вернет "/"
                string rootPath = Path.GetPathRoot(basePath) ?? Path.DirectorySeparatorChar.ToString();

                var drive = new DriveInfo(rootPath);

                // 5 ГБ в байтах
                long minRequiredBytes = 5L * 1024 * 1024 * 1024;
                long freeBytes = drive.AvailableFreeSpace;

                if (freeBytes < minRequiredBytes)
                {
                    double freeGb = freeBytes / (1024.0 * 1024.0 * 1024.0);
                    string warningMsg = $"ВНИМАНИЕ!\n" +
                                        $"НАПИШИТЕ ЗАЯВКУ В ИТ ОТДЕЛ!\n" +
                                        $"На диске, где установлена программа ({rootPath}), критически мало свободного места.\n" +
                                        $"Осталось: {freeGb:F2} ГБ (Рекомендуемый минимум: 5 ГБ).\n\n" +
                                        $"Нехватка места может привести к повреждению базы данных, ошибкам записи логов и сбоям синхронизации!\n" +
                                        $"Пожалуйста, освободите место на диске.";

                    if (_isDisposed) return;
                    await Task.Delay(50);
                    await ShowSafeMessage(warningMsg, "Критически мало свободного места", MessageBoxButton.OK, MessageBoxType.Warning);
                }
                else
                {
                    double freeGb = freeBytes / (1024.0 * 1024.0 * 1024.0);
                    Console.WriteLine($"✓ Проверка диска пройдена. Свободно на {rootPath}: {freeGb:F2} ГБ");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WARNING] Не удалось проверить свободное место на диске: {ex.Message}");
            }
        }

        /// <summary>
        /// Шаг 3a. Если файла настроек нет — создаем дефолтный и предупреждаем пользователя.
        /// </summary>
        private async Task EnsureSettingsFileAsync()
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting.gaa");
            if (!File.Exists(configPath))
            {
                CreateDefaultSettingsFile(configPath);
                if (_isDisposed) return;
                await ShowSafeMessage($"Не обнаружен файл Setting.gaa...", "Проверка файлов настроек", MessageBoxButton.OK, MessageBoxType.Error);
                await Task.Delay(100);
            }
        }

        /// <summary>
        /// Шаг 3b. Загрузка конфигурации и начальное состояние меню.
        /// </summary>
        private async Task LoadConfigurationAsync(EventArgs e)
        {
            string configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Setting.gaa");

            Console.WriteLine($"Загружаем конфигурацию из: {configPath}");
            MainStaticClass.loadConfig(configPath);
            base.OnOpened(e);
            UpdateMenuVisibility(0);

            await Task.Delay(50);
        }

        /// <summary>
        /// Шаг 4. Проверка обновлений через окно-заставку.
        /// Возвращает false, если запуск нужно прервать (окно закрыто или обновление успешно установлено).
        /// </summary>
        private async Task<bool> CheckForUpdatesAsync()
        {
            bool hasUpdate = false;

            var options = new SplashProgressOptions
            {
                Title = "Проверка обновлений",
                InitialMessage = "Идёт проверка наличия обновлений на сервере.",
                AccentHex = "#4CAF50",
                AccentBackgroundHex = "#E8F5E9"
            };

            try
            {
                hasUpdate = await SplashProgress.RunAsync(this, options, async splash =>
                {
                    bool result = false;
                    try
                    {
                        result = await Task.Run(() => MainStaticClass.CheckNewVersionProgrammAsync());
                        splash.SetMessage(result ? "Доступно обновление!" : "Для вашей версии обновлений нет.");
                    }
                    catch
                    {
                        splash.SetMessage("Не удалось проверить обновления.");
                    }
                    return result;
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка обновлений: {ex.Message}");
            }

            if (_isDisposed) return false;

            if (hasUpdate)
            {
                bool updateSuccess = await ShowUpdateWindowModalAsync(false);
                if (updateSuccess) { this.Close(); return false; }
            }

            return true;
        }

        /// <summary>
        /// Шаг 5. Загрузка списка пользователей через окно-заставку.
        /// Возвращает статус для заголовка окна авторизации.
        /// </summary>
        private async Task<string> SyncUsersAsync()
        {
            string usersSyncStatus = "Статус синхронизации неизвестен";

            var options = new SplashProgressOptions
            {
                Title = "Синхронизация",
                InitialMessage = "Идёт загрузка списка пользователей...",
                AccentHex = "#4CAF50",
                AccentBackgroundHex = "#E8F5E9"
            };

            try
            {
                usersSyncStatus = await SplashProgress.RunAsync(this, options, async splash =>
                {
                    try
                    {
                        // Ждем результат
                        bool success = await Task.Run(() => GetUsers(_lifetimeCts.Token));

                        if (success)
                        {
                            usersSyncStatus = "Пользователи синхронизированы";
                            splash.SetMessage("Список пользователей успешно загружен!", "#000000");
                        }
                        else
                        {
                            usersSyncStatus = "Ошибка обновления пользователей";
                            splash.SetMessage("Не удалось загрузить пользователей. Подробности в логах.", "#D32F2F");
                        }

                        await UpdateChecksIfDateValidAsync();
                    }
                    catch (Exception ex)
                    {
                        splash.SetMessage("Критическая ошибка загрузки.", "#D32F2F");
                    }
                    return usersSyncStatus;
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка пользователей: {ex.Message}");
            }

            return usersSyncStatus;
        }

        /// <summary>
        /// Шаг 6. Окно авторизации. true — вход выполнен.
        /// </summary>
        private async Task<bool> AuthorizeAsync(string usersSyncStatus)
        {
            var loginWindow = new Interface_switching();

            // Статус из Шага 5 попадает в заголовок окна логина
            loginWindow.Title = usersSyncStatus;

            bool loginSuccess = false;
            loginWindow.AuthorizationSuccess += (s, password) => { loginSuccess = true; loginWindow.Close(); };
            loginWindow.AuthorizationCancel += (s, args) => { loginSuccess = false; loginWindow.Close(); };

            await loginWindow.ShowDialog(this); // Теперь фокус перехватится корректно!

            return loginSuccess;
        }

        /// <summary>
        /// Шаг 7a. ⚡ Мгновенное открытие списка чеков сразу после ввода пароля.
        /// Содержит ТОЛЬКО мгновенные операции: ни одного обращения к БД и ФН.
        /// Всё остальное (прежний Шаг 7) выполняется в фоне: RunDeferredPostLoginChecksAsync.
        /// </summary>
        private void OpenChecksListFast()
        {
            var sw = Stopwatch.StartNew();
            Console.WriteLine("[FAST-START] Пароль принят — открываем список чеков...");

            MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
            MainStaticClass.Last_Write_Check = DateTime.Now.AddSeconds(1);

            // Заголовок без обращений к БД и ФН — остаток допишется в фоне
            this.Title = "Касса   " + MainStaticClass.CashDeskNumber;
            this.Title += " | " + MainStaticClass.Nick_Shop;
            this.Title += " | " + MainStaticClass.version();

            UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
            _viewModel.OpenCashChecks();

            sw.Stop();
            Console.WriteLine($"[FAST-START] Список чеков открыт за {sw.ElapsedMilliseconds} мс после ввода пароля");
        }

        /// <summary>
        /// Шаг 7b. Все проверки прежнего RunPostLoginChecksAsync (заголовок, БД, ФН, меню),
        /// но ВЫПОЛНЯЕМЫЕ В ФОНЕ после того, как окно списка чеков уже открыто.
        /// Порядок и семантика проверок сохранены 1:1; фатальные ошибки (система
        /// налогообложения, версия ФН) по-прежнему закрывают кассу — просто позже,
        /// когда кассир уже видит список. Тяжёлые синхронные обращения к БД
        /// (check_system_taxation, last_date_download_tovars, очистка логов) вынесены
        /// в Task.Run, чтобы не подвешивать UI-поток.
        /// </summary>
        private async Task RunDeferredPostLoginChecksAsync()
        {
            var sw = Stopwatch.StartNew();
            try
            {
                Console.WriteLine("=== ВЫПОЛНЕНИЕ ПРОВЕРОК ПРИ СТАРТЕ (фоновые, окно списка уже открыто) ===");

                // ⚡ Версия драйвера Атол может подгружать библиотеку и обращаться к ФН —
                // выполняем строго вне UI-потока, иначе окно списка зависает сразу после появления.
                string version_program = await Task.Run(async () => await MainStaticClass.GetAtolDriverVersion());
                if (_isDisposed) return;

                // Дописываем в заголовок то, что требует БД/ФН (в оригинале это делалось ДО открытия окна).
                // last_date_download_tovars() — синхронный запрос к БД, поэтому в Task.Run.
                string titleSuffix = await Task.Run(() =>
                {
                    string suffix = " | " + LoadDataWebService.last_date_download_tovars().ToString("yyyy-MM-dd hh:mm:ss");
                    suffix += " | " + version_program;
                    return suffix;
                });
                Dispatcher.UIThread.Post(() =>
                {
                    if (_isDisposed) return;
                    this.Title += titleSuffix;
                });

                // Синхронные (conn.Open/ExecuteScalar) обращения к БД — в Task.Run, чтобы не блокировать UI
                MainStaticClass.SystemTaxation = await Task.Run(async () => await check_system_taxation());
                if (_isDisposed) return;

                bool constantsExist = await Task.Run(async () => await MainStaticClass.exist_table_name("constants"));
                if (_isDisposed) return;

                if (constantsExist)
                {
                    // ⚡ DB/DDL-проверки — вне UI-потока
                    await Task.Run(async () => await check_add_field());
                    await Task.Run(async () => await OrdersManager.UpdateWaitingOrdersDateAsync());

                    // Предзагрузка инвентаря — с паузой 1.5 с, чтобы не конкурировать
                    // с первичной загрузкой списка чеков за соединения/процессор
                    _ = PreloadInventoryAfterDelayAsync();

                    await Task.Run(async () => await UpdateUnloadingPeriod());

                    int intervalMinutes = await Task.Run(async () => await MainStaticClass.GetUnloadingInterval());
                    if (intervalMinutes > 0)
                    {
                        _unloadingTimer.Interval = TimeSpan.FromMinutes(intervalMinutes);
                        _unloadingTimer.Start();
                        Console.WriteLine($"✓ Таймер выгрузки запущен с интервалом {intervalMinutes} минут");
                    }

                    // Бывший Шаг 8 конвейера: фоновая синхронизация времени
                    if (intervalMinutes != 0)
                    {
                        StartBackgroundTimeSync();
                    }

                    if (MainStaticClass.CashDeskNumber != 9)
                    {
                        // ФН, дата/время, система налогообложения, версия ФН.
                        // false = фатальная ошибка (налогообложение/версия ФН) — окно закрывается.
                        if (!await CheckFiscalEquipmentAsync()) return;

                        // Фоновые загрузки (как раньше, fire-and-forget) — целиком вне UI-потока
                        _ = Task.Run(async () => await UploadPhoneClients());
                        _ = Task.Run(async () => await loadBonusClients());

                        if (string.IsNullOrEmpty(MainStaticClass.CDN_Token))
                        {
                            if (_isDisposed) return;
                            await Task.Delay(150);
                            await ShowSafeMessage("В этой кассе не заполнен токен маркировки!\r\nПРОДАЖА МАРКИРОВАННОГО ТОВАРА ОГРАНИЧЕНА!", "Проверка токена маркировки", MessageBoxButton.OK, MessageBoxType.Error);
                        }

                        // ⚡ Инициализация фискальной печати и проверка СНО — обращения к ФН,
                        // выполняем вне UI-потока, чтобы не подвешивать окно списка.
                        if (await Task.Run(async () => await MainStaticClass.PrintingUsingLibraries(this)) == 1)
                        {
                            PrintingUsingLibraries printingUsingLibraries = new PrintingUsingLibraries();
                            await Task.Run(async () => await printingUsingLibraries.CheckTaxationTypes(this));
                        }
                    }

                    _ = CheckFilesAndFolders();
                    Console.WriteLine("✓ ВСЕ ПРОВЕРКИ УСПЕШНО ВЫПОЛНЕНЫ");
                }
                else
                {
                    if (_isDisposed) return;
                    await Task.Delay(150);
                    await ShowSafeMessage("В этой бд нет таблицы constatnts, необходимо создать таблицы бд", "Проверка наличия таблицы", MessageBoxButton.OK, MessageBoxType.Error);
                }

                // Чистка старых логов (в оригинале — синхронно на UI-потоке; теперь в фоне)
                await Task.Run(() => MainStaticClass.delete_all_events_in_log(MainStaticClass.GetMinDateWorkLogs));

                UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Критическая ошибка: {ex.Message}");
                if (!_isDisposed)
                {
                    await Task.Delay(150);
                    await Dispatcher.UIThread.InvokeAsync(async () =>
                    {
                        await ShowSafeMessage($"✗ Критическая ошибка: {ex.Message}", "Старт программы", MessageBoxButton.OK, MessageBoxType.Error);
                        this.Close();
                    });
                }
            }
            finally
            {
                // ⚡ Стартовые проверки завершены в ЛЮБОМ исходе — разрешаем кассиру
                // создавать чеки (ProcessInsertKey дожидается этого сигнала перед обращением к ФН).
                SignalFiscalInitDone();

                sw.Stop();
                Console.WriteLine($"[FAST-START] Фоновые проверки после входа завершены за {sw.Elapsed.TotalSeconds:F1} с");
            }
        }

        /// <summary>
        /// Отложенная предзагрузка инвентаря (DictionaryProductData / DictionaryPriceGiftAction).
        /// Запускается с UI-потока после паузы, чтобы список чеков успел загрузиться первым.
        /// </summary>
        private async Task PreloadInventoryAfterDelayAsync()
        {
            try
            {
                await Task.Delay(1500); // продолжение вернётся на UI-поток
                if (_isDisposed) return;
                // ⚡ Словарь товаров наполняем целиком в фоне: продолжение после Task.Delay
                // возвращается на UI-поток, и синхронная "шапка" метода иначе выполнялась бы там.
                _ = Task.Run(async () => await InventoryManager.FillDictionaryProductDataAsync(this));
                _ = Task.Run(() => InventoryManager.DictionaryPriceGiftAction);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FAST-START] Предзагрузка инвентаря: {ex.Message}");
            }
        }

        // ⚡ ШЛЮЗ ФИСКАЛЬНОГО УСТРОЙСТВА ================================
        // Стартовые проверки ФН теперь идут в фоне ПОСЛЕ того, как список чеков уже виден.
        // Поэтому: (а) каждое обращение к ФН выполняется в Task.Run — медленный/отсутствующий
        // ФН не занимает UI-поток и интерфейс остаётся живым; (б) все обращения к ФН
        // сериализуются шлюзом FiscalDeviceGate, чтобы кассир не обратился к устройству
        // параллельно со стартовыми проверками (ProcessInsertKey ждёт SignalFiscalInitDone).
        public static readonly SemaphoreSlim FiscalDeviceGate = new SemaphoreSlim(1, 1);

        private static readonly TaskCompletionSource<bool> _fiscalInitTcs =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Резолвится, когда стартовые проверки ФН завершены (в любом исходе).</summary>
        public static Task<bool> WaitForFiscalInitAsync() => _fiscalInitTcs.Task;

        private static void SignalFiscalInitDone() => _fiscalInitTcs.TrySetResult(true);

        /// <summary>
        /// Проверки кассового оборудования (вызывается только когда CashDeskNumber != 9):
        /// статус смены ФН, дата/время ФН, система налогообложения, версия ФН.
        /// Возвращает false при фатальной проблеме — окно закрывается.
        /// Сами обращения к ФН выполняются в Task.Run и под шлюзом FiscalDeviceGate.
        /// </summary>
        private async Task<bool> CheckFiscalEquipmentAsync()
        {
            PrintingUsingLibraries printing = new PrintingUsingLibraries();

            await FiscalDeviceGate.WaitAsync();
            try
            {
                if (MainStaticClass.Use_Fiscall_Print)
                {
                    printing = new PrintingUsingLibraries();
                    // ⚡ Статус смены — обращение к ФН, выполняем вне UI-потока
                    await Task.Run(async () => await printing.getShiftStatus(this));
                }

                // Проверка времени с ФН. В оригинале — fire-and-forget без await; здесь ждём
                // завершения, чтобы обращения к ФН шли строго по очереди (под шлюзом).
                await Task.Run(async () => await MainStaticClass.validate_date_time_with_fn(3, this));

                if (MainStaticClass.SystemTaxation == 0)
                {
                    if (_isDisposed) return false;

                    // Даем UI потоку закончить отрисовку после окна логина
                    await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

                    await ShowSafeMessage(
                        "У вас не заполнена система налогообложения!\r\nСоздание и печать чеков невозможна!\r\nОБРАЩАЙТЕСЬ В БУХГАЛТЕРИЮ!",
                        "Проверка системы налогообложения",
                        MessageBoxButton.OK,
                        MessageBoxType.Error);

                    // ⚠️ ОШИБКА ФАТАЛЬНАЯ - дальше идти нельзя, закрываем кассу!
                    this.Close();
                    return false;
                }

                bool restart = false, error = false;
                // ⚡ Версия ФН — синхронное обращение к устройству, теперь вне UI-потока
                await Task.Run(() => MainStaticClass.check_version_fn(ref restart, ref error));
                if (!error && restart)
                {
                    if (_isDisposed) return false;
                    await Task.Delay(250);
                    await ShowSafeMessage("У вас неверно была установлена версия ФН, необходим перезапуск программы", "Проверка версии ФН", MessageBoxButton.OK, MessageBoxType.Error);
                    this.Close();
                    return false;
                }
            }
            finally
            {
                FiscalDeviceGate.Release();
            }

            return true;
        }

        /// <summary>
        /// Шаг 8. Фоновая синхронизация времени (запускается и забывается, ошибки наблюдаются).
        /// </summary>
        private void StartBackgroundTimeSync()
        {
            _ = InitializeTimeSyncAsync(_lifetimeCts.Token).ContinueWith(t =>
            {
                if (t.IsFaulted) Console.WriteLine($"[TimeSync] Критическая ошибка: {t.Exception?.Message}");
            });
        }

        /// <summary>
        /// Проверяет, что колонка "comment" в таблице "checks_header" имеет тип varchar(50).
        /// Возвращает true, если тип некорректен/отсутствует (и окно было закрыто). Возвращает false, если всё нормально.
        /// </summary>
        private async Task<bool> check_correct_type_column()
        {
            const string targetSchema = "public";
            const string targetTable = "checks_header";
            const string targetColumn = "comment";
            const string expectedType = "character varying";
            const int expectedMaxLength = 50;

            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
            {
                await conn.OpenAsync();

                string query = @"
            SELECT data_type, character_maximum_length
            FROM information_schema.columns
            WHERE table_schema = @schema
              AND table_name = @table
              AND column_name = @column";

                using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
                {
                    command.Parameters.AddWithValue("@schema", targetSchema);
                    command.Parameters.AddWithValue("@table", targetTable);
                    command.Parameters.AddWithValue("@column", targetColumn);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (!reader.HasRows)
                        {
                            // Колонка не найдена
                            Console.WriteLine($"Колонка {targetSchema}.{targetTable}.{targetColumn} не существует.");
                            SettingConnect sc = new SettingConnect();
                            await sc.AddField_Click(this);
                            this.Close();
                            return true; // ✅ Была ошибка, вызвали Close, возвращаем true
                        }

                        await reader.ReadAsync();
                        string currentType = reader.GetString(0);
                        int? currentLength = reader.IsDBNull(1) ? null : reader.GetInt32(1);

                        bool isCorrect = (currentType == expectedType && currentLength == expectedMaxLength);

                        if (!isCorrect)
                        {
                            //SettingConnect sc = new SettingConnect();
                            //await sc.AddField_Click(this);
                            //this.Close();
                            //return true; // ✅ Была ошибка, вызвали Close, возвращаем true
                            await RunMigrationsAndCloseAsync();
                            return true;
                        }

                        return false; // ✅ Все нормально, возвращаем false
                    }
                }
            }
        }


        private async Task<bool> check_exists_column()
        {
            using (var conn = MainStaticClass.NpgsqlConn())
            {
                try
                {
                    await conn.OpenAsync();
                    string query = "SELECT EXISTS(SELECT 1 FROM information_schema.columns WHERE table_schema = 'public' AND table_name = 'checks_table' AND column_name = 'is_added_to_order_on_cash');";

                    using (var command = new NpgsqlCommand(query, conn))
                    {
                        var result = await command.ExecuteScalarAsync();

                        if (result == null || !Convert.ToBoolean(result))
                        {
                            //SettingConnect sc = new SettingConnect();
                            //await sc.AddField_Click(this);
                            //this.Close();
                            //return true; // ✅ Вызвали Close, возвращаем true
                            await RunMigrationsAndCloseAsync();
                            return true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    //await Dispatcher.UIThread.InvokeAsync(() =>
                    await MessageBox.Show(ex.Message, "check_exists_column", this);
                }
            }
            return false; // ✅ Все нормально, возвращаем false
        }


        /// <summary>
        /// Выполняет async-работу на UI-потоке и дожидается её ПОЛНОГО завершения.
        /// Можно вызывать из любого потока (в т.ч. из Task.Run).
        /// Простой InvokeAsync здесь не годится: внутри делегата есть await,
        /// и InvokeAsync вернулся бы раньше, чем работа закончится.
        /// </summary>
        private static async Task RunOnUiAsync(Func<Task> uiWork)
        {
            var finished = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

            Dispatcher.UIThread.Post(async () =>
            {
                try
                {
                    await uiWork();
                    finished.SetResult(null);
                }
                catch (Exception ex)
                {
                    finished.SetException(ex);
                }
            }, DispatcherPriority.Normal);

            await finished.Task;
        }

        /// <summary>
        /// Запускает миграции (SettingConnect.AddField_Click) и закрывает главное окно.
        /// Вызывается из фоновых проверок, поэтому всё делается через RunOnUiAsync.
        /// После Close() сработает MainWindow_Closed → Environment.Exit(0), как и раньше.
        /// </summary>
        private async Task RunMigrationsAndCloseAsync()
        {
            await RunOnUiAsync(async () =>
            {
                if (_isDisposed) return;
                SettingConnect sc = new SettingConnect();
                await sc.AddField_Click(this); // список queries + append_column
                this.Close();
            });
        }

        //private async Task<bool> check_exists_table()
        //{
        //    using (var conn = MainStaticClass.NpgsqlConn())
        //    {
        //        try
        //        {
        //            await conn.OpenAsync();
        //            string query = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'client_usage');";

        //            using (var command = new NpgsqlCommand(query, conn))
        //            {
        //                var result = await command.ExecuteScalarAsync();

        //                if (result == null || !Convert.ToBoolean(result))
        //                {
        //                    SettingConnect sc = new SettingConnect();
        //                    await sc.AddField_Click(this);
        //                    this.Close();
        //                    return true; // ✅ Вызвали Close, возвращаем true
        //                }
        //            }
        //        }
        //        catch (Exception ex)
        //        {
        //            //await Dispatcher.UIThread.InvokeAsync(() =>
        //                MessageBox.Show(ex.Message, "check_exists_table", this);

        //        }
        //    }
        //    return false; // ✅ Все нормально, возвращаем false
        //}

        private async Task<bool> check_exists_table()
        {
            bool tableExists;
            using (var conn = MainStaticClass.NpgsqlConn())
            {
                try
                {
                    await conn.OpenAsync();
                    const string query = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='public' AND table_name='client_usage');";
                    using (var command = new NpgsqlCommand(query, conn))
                    {
                        var result = await command.ExecuteScalarAsync();
                        tableExists = (result != null && Convert.ToBoolean(result));
                    }
                }
                catch (Exception ex)
                {
                    string msg = ex.Message;
                    await Dispatcher.UIThread.InvokeAsync(() => MessageBox.Show(msg, "check_exists_table", this));
                    return false;
                }
            }

            // Таблица есть — реструктуризация не нужна.
            if (tableExists) return false;

            RestructureWindow? waitWindow = null;
            SettingConnect? sc = null;
            try
            {
                // 1) Окно со спиннером открываем строго на UI-потоке.
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    waitWindow = new RestructureWindow();
                    waitWindow.Show();
                    sc = new SettingConnect();
                });

                // Отчёт о ходе: приходит из фонового потока — передаём на UI-поток.
                var progress = new Action<int, int>((done, total) =>
                {
                    string text = "Выполняется запрос " + done.ToString() + " из " + total.ToString() + "…";
                    Dispatcher.UIThread.Post(() =>
                    {
                        if (waitWindow != null) waitWindow.SetStatus(text);
                    });
                });

                // 2) Миграции: внутри AddField_Click SQL выполняется в Task.Run (фоновый поток),
                //    поэтому спиннер крутится и интерфейс не залипает. silent=true — без лишних окон.
                await sc!.AddField_Click(null, progress, true);
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (waitWindow != null) waitWindow.ForceClose();
                    MessageBox.Show("Ошибка реструктуризации базы данных:\n" + msg, "Реструктуризация", this);
                    this.Close();
                });
                return true;
            }

            // 3) Успех: убираем спиннер, показываем итог, после ОК программа штатно закрывается.
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (waitWindow != null) waitWindow.ForceClose();
                MessageBox.Show("Реструктуризация базы данных успешно завершена.\n" +
                                "Программа будет закрыта.", "Реструктуризация завершена", this);
                this.Close();
            });

            return true;
        }

        ///// <summary>
        ///// Исправление старого типа автор в колонке и проверка наличия таблиц/колонок
        ///// </summary>
        private async Task check_add_field()
        {
            // Если метод вернул true (была проблема, окно закрывается), 
            // прерываем выполнение остальных проверок!
            if (await check_correct_type_column()) return;
            if (await check_exists_table()) return;
            if (await check_exists_column()) return;
        }

        private async Task InitializeTimeSyncAsync(CancellationToken token, int maxAttempts = 100, int timeoutSeconds = 15, int maxDelaySeconds = 600)
        {
            Console.WriteLine($"[TimeSync] Запуск инициализации (попыток: {maxAttempts}, таймаут: {timeoutSeconds}с)");

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                if (token.IsCancellationRequested)
                {
                    Console.WriteLine("[TimeSync] Отменено при закрытии окна.");
                    return;
                }

                try
                {
                    Console.WriteLine($"[TimeSync] Попытка {attempt} из {maxAttempts}...");
                    using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(token);
                    linkedCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
                    DateTime serverTime = await GetServerTimeOnStartupAsync(linkedCts.Token);
                    Console.WriteLine($"[TimeSync] ✅ УСПЕХ! Попытка {attempt}: {serverTime:HH:mm:ss}");
                    TimeSync.SetInitialTime(serverTime);
                    return;
                }
                catch (OperationCanceledException)
                {
                    if (token.IsCancellationRequested)
                    {
                        Console.WriteLine("[TimeSync] Отменено пользователем.");
                        return;
                    }
                    Console.WriteLine($"[TimeSync] Попытка {attempt}: таймаут ({timeoutSeconds}с)");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[TimeSync] Попытка {attempt}: ошибка - {ex.Message}");
                }

                if (attempt < maxAttempts)
                {
                    int delay = 1000 * Math.Min(attempt, maxDelaySeconds);
                    try { await Task.Delay(delay, token); }
                    catch (OperationCanceledException) { return; }
                }
            }
            Console.WriteLine($"[TimeSync] ⚠ Не удалось инициализировать после {maxAttempts} попыток");
        }

        private static async Task<DateTime> GetServerTimeOnStartupAsync(CancellationToken token)
        {
            return await Task.Run(() =>
            {
                DS ds = MainStaticClass.get_ds();
                ds.Timeout = 60000;
                token.ThrowIfCancellationRequested();
                var result = ds.GetDateTimeServer();
                token.ThrowIfCancellationRequested();
                return result;
            }, token);
        }

        public class Users { public List<User> list_users { get; set; } }
        public class User
        {
            public string shop { get; set; }
            public string user_id { get; set; }
            public string name { get; set; }
            public string rights { get; set; }
            public string password_m { get; set; }
            public string password_b { get; set; }
            public string fiscals_forbidden { get; set; }
        }

        //private async Task GetUsers(CancellationToken token)
        //{
        //    try
        //    {
        //        //System.Diagnostics.Debugger.Break();
        //        token.ThrowIfCancellationRequested();
        //        //DS ds = MainStaticClass.get_ds();
        //        DS ds = await ServiceLocator.DsAsync();

        //        ds.Timeout = 20000;
        //        string nick_shop = MainStaticClass.Nick_Shop.Trim();

        //        if (nick_shop.Length == 0)
        //        {
        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show(" Не удалось получить название магазина ", "Проверка названия магазина", this));
        //            return;
        //        }

        //        string code_shop = MainStaticClass.Code_Shop.Trim();
        //        if (code_shop.Length == 0)
        //        {
        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show(" Не удалось получить код магазина ", "Проверка кода магазина", this));
        //            return;
        //        }

        //        string count_day = CryptorEngine.get_count_day();
        //        string key = nick_shop + count_day + code_shop;
        //        string encrypt_string = CryptorEngine.Encrypt(nick_shop + "|" + code_shop, true, key);

        //        string answer = "";
        //        try
        //        {
        //            token.ThrowIfCancellationRequested();
        //            answer = ds.GetUsers(MainStaticClass.Nick_Shop, encrypt_string, "4");
        //        }                
        //        catch (System.Net.WebException ex)
        //        {
        //            HandleWebException(ex, "GetUsers");
        //            return;
        //        }
        //        catch (Exception ex)
        //        {
        //            if (token.IsCancellationRequested) return;
        //            await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли ошибки при получении пользователей от веб сервиса " + ex.Message + ".", "Синхронизация пользователей", this));
        //            return;
        //        }

        //        if (string.IsNullOrEmpty(answer)) return;
        //        token.ThrowIfCancellationRequested();

        //        string decrypt_string = CryptorEngine.Decrypt(answer, true, key);
        //        Users users = JsonConvert.DeserializeObject<Users>(decrypt_string);

        //        using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
        //        {
        //            NpgsqlTransaction? trans = null;
        //            try
        //            {
        //                conn.Open();
        //                trans = conn.BeginTransaction();

        //                // 1. Сброс прав (параметры не нужны, нет внешних данных)
        //                string query = "UPDATE users SET rights=13";
        //                using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
        //                {
        //                    command.Transaction = trans;
        //                    command.ExecuteNonQuery();
        //                }

        //                // 2. Цикл обновления пользователей
        //                foreach (User user in users.list_users)
        //                {
        //                    if (token.IsCancellationRequested) { trans.Rollback(); return; }

        //                    // ✅ ИСПРАВЛЕНО: Используем параметризованные запросы

        //                    // A. Удаление старой записи
        //                    string deleteQuery = "DELETE FROM public.users WHERE inn = @inn";
        //                    using (NpgsqlCommand cmdDelete = new NpgsqlCommand(deleteQuery, conn))
        //                    {
        //                        cmdDelete.Transaction = trans;
        //                        cmdDelete.Parameters.AddWithValue("@inn", user.user_id);
        //                        cmdDelete.ExecuteNonQuery();
        //                    }

        //                    // B. Вставка новой записи
        //                    string insertQuery = @"INSERT INTO users 
        //                        (code, name, rights, shop, password_m, password_b, inn, fiscals_forbidden) 
        //                        VALUES 
        //                        (@code, @name, @rights, @shop, @password_m, @password_b, @inn, @fiscals_forbidden)";

        //                    using (NpgsqlCommand cmdInsert = new NpgsqlCommand(insertQuery, conn))
        //                    {
        //                        cmdInsert.Transaction = trans;
        //                        cmdInsert.Parameters.AddWithValue("@code", user.user_id);
        //                        cmdInsert.Parameters.AddWithValue("@name", user.name); // ✅ Кавычки обрабатываются драйвером автоматически
        //                        cmdInsert.Parameters.AddWithValue("@rights", Convert.ToInt32(user.rights));
        //                        cmdInsert.Parameters.AddWithValue("@shop", user.shop);
        //                        cmdInsert.Parameters.AddWithValue("@password_m", user.password_m);
        //                        cmdInsert.Parameters.AddWithValue("@password_b", user.password_b);
        //                        cmdInsert.Parameters.AddWithValue("@inn", user.user_id);
        //                        cmdInsert.Parameters.AddWithValue("@fiscals_forbidden", Convert.ToBoolean(user.fiscals_forbidden));

        //                        cmdInsert.ExecuteNonQuery();
        //                    }
        //                }
        //                trans.Commit();
        //                Console.WriteLine("Пользователи успешно обновлены.");
        //            }
        //            catch (NpgsqlException ex)
        //            {
        //                if (trans != null) trans.Rollback();
        //                if (!token.IsCancellationRequested)
        //                    await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли ошибки sql при обновлении пользователей " + ex.Message, "Ошибки при обновлении пользователей", this));
        //            }
        //            catch (Exception ex)
        //            {
        //                if (trans != null) trans.Rollback();
        //                if (!token.IsCancellationRequested)
        //                    await Dispatcher.UIThread.InvokeAsync(() => MessageBoxHelper.Show("Произошли общие ошибки при обновлении пользователей " + ex.Message, "Ошибки при обновлении пользователей", this));
        //            }
        //        }
        //    }
        //    catch (OperationCanceledException) { Console.WriteLine("GetUsers: операция отменена."); }
        //    catch (Exception ex) { Console.WriteLine($"Критическая ошибка в GetUsers: {ex.Message}"); }
        //}

        // ✅ 1. Меняем возвращаемый тип на bool (true - успех, false - ошибка)
        private async Task<bool> GetUsers(CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();
                DS ds = await ServiceLocator.DsAsync();
                ds.Timeout = 20000;

                string nick_shop = MainStaticClass.Nick_Shop.Trim();
                if (nick_shop.Length == 0)
                    throw new InvalidOperationException("Не удалось получить название магазина");

                string code_shop = MainStaticClass.Code_Shop.Trim();
                if (code_shop.Length == 0)
                    throw new InvalidOperationException("Не удалось получить код магазина");

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop + count_day + code_shop;
                string encrypt_string = CryptorEngine.Encrypt(nick_shop + "|" + code_shop, true, key);

                string answer = "";
                try
                {
                    token.ThrowIfCancellationRequested();
                    answer = ds.GetUsers(MainStaticClass.Nick_Shop, encrypt_string, "4");
                }
                catch (System.Net.WebException ex)
                {
                    HandleWebException(ex, "GetUsers");
                    // ✅ 2. Не показываем MessageBox, а просто выбрасываем понятное исключение
                    throw new InvalidOperationException("Ошибка сети при получении пользователей", ex);
                }

                if (string.IsNullOrEmpty(answer))
                    throw new InvalidOperationException("Сервер вернул пустой ответ");

                token.ThrowIfCancellationRequested();

                string decrypt_string = CryptorEngine.Decrypt(answer, true, key);
                Users users = JsonConvert.DeserializeObject<Users>(decrypt_string);

                if (users == null || users.list_users == null)
                    throw new InvalidOperationException("Не удалось расшифровать список пользователей");

                // ✅ 3. Убираем вложенный try-catch для БД. Пусть ошибка летит в общий catch
                using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
                {
                    await conn.OpenAsync();
                    using (NpgsqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string query = "UPDATE users SET rights=13";
                            using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
                            {
                                command.Transaction = trans;
                                await command.ExecuteNonQueryAsync();
                            }

                            foreach (User user in users.list_users)
                            {
                                token.ThrowIfCancellationRequested();

                                string deleteQuery = "DELETE FROM public.users WHERE inn = @inn";
                                using (NpgsqlCommand cmdDelete = new NpgsqlCommand(deleteQuery, conn))
                                {
                                    cmdDelete.Transaction = trans;
                                    cmdDelete.Parameters.AddWithValue("@inn", user.user_id);
                                    await cmdDelete.ExecuteNonQueryAsync();
                                }

                                string insertQuery = @"INSERT INTO users 
                            (code, name, rights, shop, password_m, password_b, inn, fiscals_forbidden) 
                            VALUES (@code, @name, @rights, @shop, @password_m, @password_b, @inn, @fiscals_forbidden)";

                                using (NpgsqlCommand cmdInsert = new NpgsqlCommand(insertQuery, conn))
                                {
                                    cmdInsert.Transaction = trans;
                                    cmdInsert.Parameters.AddWithValue("@code", user.user_id);
                                    cmdInsert.Parameters.AddWithValue("@name", user.name);
                                    cmdInsert.Parameters.AddWithValue("@rights", Convert.ToInt32(user.rights));
                                    cmdInsert.Parameters.AddWithValue("@shop", user.shop);
                                    cmdInsert.Parameters.AddWithValue("@password_m", user.password_m);
                                    cmdInsert.Parameters.AddWithValue("@password_b", user.password_b);
                                    cmdInsert.Parameters.AddWithValue("@inn", user.user_id);
                                    cmdInsert.Parameters.AddWithValue("@fiscals_forbidden", Convert.ToBoolean(user.fiscals_forbidden));
                                    await cmdInsert.ExecuteNonQueryAsync();
                                }
                            }

                            await trans.CommitAsync();
                            Console.WriteLine("Пользователи успешно обновлены.");
                            return true; // ✅ Явный сигнал об успехе
                        }
                        catch
                        {
                            await trans.RollbackAsync();
                            throw; // ✅ Пробрасываем ошибку БД дальше
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                MainStaticClass.WriteRecordErrorLog("GetUsers: операция отменена.", "GetUsers", 0, MainStaticClass.CashDeskNumber, "Синхрон пользователей");
                Console.WriteLine("GetUsers: операция отменена.");
                return false; // Отмена - это не ошибка, но и не успех
            }
            catch (Exception ex)
            {
                // ✅ 4. Единая точка сбора ошибок. Логируем, НО НЕ ПОКАЗЫВАЕМ MessageBox!
                Console.WriteLine($"Ошибка в GetUsers: {ex.Message}");
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "GetUsers");
                return false; // ✅ Явный сигнал о провале
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.F12)
            {
                e.Handled = true;
                _ = ShowAuthorizationWindow();
            }
        }

        private async Task ShowAuthorizationWindow()
        {
            try
            {
                var loginWindow = new Interface_switching();
                bool loginSuccess = false;

                loginWindow.AuthorizationSuccess += (s, password) => { loginSuccess = true; loginWindow.Close(); };
                loginWindow.AuthorizationCancel += (s, args) => { loginSuccess = false; loginWindow.Close(); };

                await loginWindow.ShowDialog(this);

                if (loginSuccess)
                {
                    UpdateMenuVisibility(MainStaticClass.Code_right_of_user);
                    _viewModel.OpenCashChecks();
                }
                else { this.Close(); }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при показе окна авторизации: {ex.Message}");
                // ✅ ИСПРАВЛЕНО: Передаем this
                await MessageBoxHelper.Show($"Ошибка: {ex.Message}", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxType.Error, this);
            }
        }

        private void UpdateMenuVisibility(int userRights)
        {
            //var menu = MainMenu ?? this.FindControl<Menu>("MainMenu");
            //if (menu != null) menu.IsVisible = userRights != 2;
            var menu = this.FindControl<Menu>("MainMenu");
            if (menu != null)
            {
                // Логика:
                // 1. Если userRights == 0 (при старте) -> Скрываем (false)
                // 2. Если userRights == 2 (ограниченные права) -> Скрываем (false)
                // 3. Во всех остальных случаях -> Показываем (true)

                menu.IsVisible = userRights > 0 && userRights != 2;
            }
        }

        private async Task UpdateUnloadingPeriod()
        {
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                await conn.OpenAsync();
                string query = "UPDATE constants SET unloading_period = 4 WHERE unloading_period > 0";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                await command.ExecuteNonQueryAsync();
                Console.WriteLine("✓ Период выгрузки обновлен в БД");
            }
            catch (Exception ex)
            {
                // ✅ Проверка перед UI
                if (!_isDisposed)
                {
                    await MessageBoxHelper.Show($"Ошибка при проверке/установке значения периода выгрузки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                }
                Console.WriteLine($"✗ Общая ошибка в UpdateUnloadingPeriod: {ex.Message}");
            }
            finally
            {
                if (conn.State == ConnectionState.Open) await conn.CloseAsync();
            }
        }

        private async void UnloadingTimer_Tick(object? sender, EventArgs e)
        {
            // ✅ Добавили null вторым аргументом
            _ = PerformUnloadAsync(_lifetimeCts.Token, null).ContinueWith(t =>
            {
                if (t.Exception != null)
                {
                    MainStaticClass.WriteRecordErrorLog(t.Exception, 0, MainStaticClass.CashDeskNumber, "Ошибка периодической выгрузки");
                    Console.WriteLine($"✗ Ошибка в таймере: {t.Exception.Message}");
                }
            }, TaskScheduler.Default);
        }


        //private async Task PerformUnloadAsync(CancellationToken ct)
        //{
        //    await Task.Run(async () =>
        //    {
        //        try
        //        {
        //            Console.WriteLine($"=== Запуск выгрузки данных ({DateTime.Now:HH:mm:ss}) ===");
        //            MainStaticClass.SendOnlineStatus();
        //            ct.ThrowIfCancellationRequested();

        //            if (MainStaticClass.Last_Write_Check > MainStaticClass.Last_Send_Last_Successful_Sending)
        //            {
        //                await MainStaticClass.SendOnlineStatus();

        //                try { ct.ThrowIfCancellationRequested(); var sdsp = new SendDataOnSalesPortions(); sdsp.send_sales_data_Click(null, null); Console.WriteLine("✓ Данные о продажах отправлены"); }
        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки продаж"); Console.WriteLine($"✗ Продажи: {ex.Message}"); }

        //                try { ct.ThrowIfCancellationRequested(); UploadDeletedItems(); Console.WriteLine("✓ Удаленные элементы отправлены"); }
        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки удаленных элементов"); Console.WriteLine($"✗ Удаленные: {ex.Message}"); }


        //                try { ct.ThrowIfCancellationRequested(); UploadErrorsLog(); Console.WriteLine("✓ Логи ошибок отправлены"); }
        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки логов ошибок"); Console.WriteLine($"✗ Логи: {ex.Message}"); }

        //                try { ct.ThrowIfCancellationRequested(); sent_open_close_shop(); Console.WriteLine("✓ Данные о сменах отправлены"); }
        //                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки данных о сменах"); Console.WriteLine($"✗ Смены: {ex.Message}"); }

        //                MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
        //                Console.WriteLine("✓ Выгрузка завершена");
        //            }
        //            else { Console.WriteLine("⚠ Нет новых данных для выгрузки"); }
        //        }
        //        catch (OperationCanceledException)
        //        {
        //            Console.WriteLine("Выгрузка прервана по таймауту");
        //            MainStaticClass.WriteRecordErrorLog("Выгрузка прервана по таймауту", "PerformUnloadAsync", 0, MainStaticClass.CashDeskNumber, "CancellationToken");
        //            throw;
        //        }
        //        catch (Exception ex)
        //        {
        //            MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Непредвиденная ошибка в PerformUnloadAsync");
        //            Console.WriteLine($"✗ Критическая ошибка: {ex}");
        //            throw;
        //        }
        //    }, ct);
        //}

        // ✅ Добавили параметр IProgress<string> (стандартный паттерн C# для отчета о прогрессе)
        private async Task PerformUnloadAsync(CancellationToken ct, IProgress<string> progress)
        {
            await Task.Run(async () =>
            {
                try
                {
                    Console.WriteLine($"=== Запуск выгрузки данных ({DateTime.Now:HH:mm:ss}) ===");
                    progress?.Report("Отправка статуса кассы..."); // 0-й этап

                    await MainStaticClass.SendOnlineStatus();
                    ct.ThrowIfCancellationRequested();

                    if (MainStaticClass.Last_Write_Check > MainStaticClass.Last_Send_Last_Successful_Sending)
                    {
                        // Обновляем общий счетчик этапов
                        progress?.Report("Этап 1 из 4: Отправка чеков...");
                        try
                        {
                            ct.ThrowIfCancellationRequested();
                            var sdsp = new SendDataOnSalesPortions();
                            await sdsp.send_sales_data_Click(null, null);
                            Console.WriteLine("✓ Данные о продажах отправлены");
                        }
                        catch (Exception ex)
                        {
                            MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки продаж");
                            Console.WriteLine($"✗ Продажи: {ex.Message}");
                            // Можно добавить пометку об ошибке прямо в текст
                            progress?.Report("Этап 1 из 4: Ошибка отправки чеков");
                        }
                        // #if DEBUG
                        //                         if (System.Diagnostics.Debugger.IsAttached)
                        //                         {
                        //                             System.Diagnostics.Debugger.Break();
                        //                         }
                        // #endif
                        progress?.Report("Этап 2 из 4: Отправка удалений...");
                        try { ct.ThrowIfCancellationRequested(); await UploadDeletedItems(); Console.WriteLine("✓ Удаленные элементы отправлены"); }
                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки удаленных элементов"); Console.WriteLine($"✗ Удаленные: {ex.Message}"); progress?.Report("Этап 2 из 4: Ошибка удалений"); }
                        // #if DEBUG
                        //                         if (System.Diagnostics.Debugger.IsAttached)
                        //                         {
                        //                             System.Diagnostics.Debugger.Break();
                        //                         }
                        // #endif
                        // #if DEBUG
                        //                         if (System.Diagnostics.Debugger.IsAttached)
                        //                         {
                        //                             System.Diagnostics.Debugger.Break();
                        //                         }
                        // #endif
                        progress?.Report("Этап 3 из 4: Отправка логов ошибок...");
                        try { ct.ThrowIfCancellationRequested(); await UploadErrorsLog(); Console.WriteLine("✓ Логи ошибок отправлены"); }
                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки логов ошибок"); Console.WriteLine($"✗ Логи: {ex.Message}"); progress?.Report("Этап 3 из 4: Ошибка логов"); }
                        // #if DEBUG
                        //                         if (System.Diagnostics.Debugger.IsAttached)
                        //                         {
                        //                             System.Diagnostics.Debugger.Break();
                        //                         }
                        // #endif
                        progress?.Report("Этап 4 из 4: Отправка данных о сменах...");
                        try { ct.ThrowIfCancellationRequested(); await sent_open_close_shop(); Console.WriteLine("✓ Данные о сменах отправлены"); }
                        catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка отправки данных о сменах"); Console.WriteLine($"✗ Смены: {ex.Message}"); progress?.Report("Этап 4 из 4: Ошибка смен"); }

                        progress?.Report("✅ Все данные успешно отправлены!");
                        MainStaticClass.Last_Send_Last_Successful_Sending = DateTime.Now;
                        Console.WriteLine("✓ Выгрузка завершена");
                    }
                    else
                    {
                        progress?.Report("✅ Нет новых данных для выгрузки");
                        Console.WriteLine("⚠ Нет новых данных для выгрузки");
                    }
                }
                catch (OperationCanceledException)
                {
                    progress?.Report("⏱ Время ожидания истекло. Закрытие...");
                    Console.WriteLine("Выгрузка прервана по таймауту");
                    MainStaticClass.WriteRecordErrorLog("Выгрузка прервана по таймауту", "PerformUnloadAsync", 0, MainStaticClass.CashDeskNumber, "CancellationToken");
                    throw;
                }
                catch (Exception ex)
                {
                    progress?.Report("❌ Критическая ошибка при выгрузке");
                    MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Непредвиденная ошибка в PerformUnloadAsync");
                    Console.WriteLine($"✗ Критическая ошибка: {ex}");
                    throw;
                }
            }, ct);
        }

        public class PhoneClient
        {
            public string NumPhone { get; set; }
            public string ClientCode { get; set; }
        }

        public class PhonesClients : IDisposable
        {
            public string Version { get; set; }
            public string NickShop { get; set; }
            public string CodeShop { get; set; }
            public List<PhoneClient> ListPhoneClient { get; set; }

            void IDisposable.Dispose()
            {

            }
        }


        private async Task CheckCorectClients()
        {
            //#if DEBUG
            //            if (System.Diagnostics.Debugger.IsAttached)
            //            {
            //                System.Diagnostics.Debugger.Break();
            //            }
            //#endif

            ClientsCompareResult compareResult = await CheckClientsCountSync();

            switch (compareResult)
            {
                case ClientsCompareResult.Equals:
                    // Всё идеально, работаем спокойно
                    Console.WriteLine("Количество клиентов совпадает.");
                    break;

                case ClientsCompareResult.MinorDifference:
                    // Разница есть, но меньше 5000. Не паникуем, фоновую выгрузку не сбрасываем.
                    Console.WriteLine("Небольшая разница в клиентах, допустимо. Синхронизация продолжится в обычном режиме.");
                    break;

                case ClientsCompareResult.MajorDifference:
                    // Разница 5000 и более! Явный обрыв синхронизации.
                    Console.WriteLine("КРИТИЧЕСКАЯ РАЗНИЦА! Проверяем, был ли сброс за последние 3 суток...");

                    try
                    {
                        using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
                        {
                            await conn.OpenAsync();

                            // Атомарный запрос: сбросит дату выгрузки на 2000 год ТОЛЬКО если 
                            // последний сброс был БОЛЕЕ 3-х суток назад (или его вообще никогда не было).
                            string query = @"
                        UPDATE public.constants 
                        SET last_date_download_bonus_clients = @resetDate,
                            last_date_reset_bonus_clients = @nowDate
                        WHERE last_date_reset_bonus_clients IS NULL 
                           OR last_date_reset_bonus_clients < (CURRENT_TIMESTAMP - INTERVAL '3 days')";

                            using (NpgsqlCommand cmd = new NpgsqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@resetDate", new DateTime(2000, 1, 1));
                                cmd.Parameters.AddWithValue("@nowDate", DateTime.Now);

                                // ExecuteNonQuery вернет количество измененных строк
                                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                                if (rowsAffected > 0)
                                {
                                    // Строка обновилась, значит прошло больше 3-х суток. Мы сделали сброс!
                                    Console.WriteLine("Дата синхронизации УСПЕШНО сброшена на 01.01.2000. При следующем цикле пойдет полная выгрузка.");

                                    // Если нужно, чтобы полная выгрузка началась прямо сейчас же, раскомментируйте:
                                    // await load_bonus_clients_internal(false); 
                                }
                                else
                                {
                                    // Строка НЕ обновилась (rowsAffected == 0). 
                                    // Это значит, что в колонке last_date_reset_bonus_clients стоит дата свежее, чем 3 дня назад.
                                    Console.WriteLine("Сброс даты синхронизации УЖЕ ВЫПОЛНЯЛСЯ за последние 3 суток. Повторный сброс отменен.");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка при сбросе даты синхронизации клиентов");
                    }
                    break;

                case ClientsCompareResult.Error:
                    // Сеть отвалилась или БД упала. Ничего не делаем, попробуем в следующий раз.
                    Console.WriteLine("Не удалось сверить количество. Пропуск.");
                    break;
            }
        }

        public class CountResult
        {
            public int count { get; set; }
        }

        private async Task<ClientsCompareResult> CheckClientsCountSync()
        {
            int localCount = 0;
            int serverCount = -1;

            // === ШАГ 1: Получаем количество из ЛОКАЛЬНОЙ базы ===
            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
            {
                try
                {
                    await conn.OpenAsync();
                    string query = "SELECT COUNT(1) FROM clients WHERE code <> ''";
                    using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
                    {
                        object result = await command.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            localCount = Convert.ToInt32(result);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "CheckClientsCountSync (Локальная БД)");
                    return ClientsCompareResult.Error;
                }
            }

            if (!MainStaticClass.service_is_worker()) return ClientsCompareResult.Error;

            string nick_shop = MainStaticClass.Nick_Shop.Trim();
            string code_shop = MainStaticClass.Code_Shop.Trim();
            if (string.IsNullOrWhiteSpace(nick_shop) || string.IsNullOrWhiteSpace(code_shop)) return ClientsCompareResult.Error;

            // === ШАГ 2: Запрос к серверу ===
            try
            {
                DS ds = await ServiceLocator.DsAsync();
                ds.Timeout = 20000;

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop + count_day + code_shop;
                string payload = $"{nick_shop}|{DateTime.Now.Ticks}|{code_shop}";
                string encrypt_string = CryptorEngine.Encrypt(payload, true, key);

                string answer = ds.GetDiscountClientsCount(nick_shop, encrypt_string, "4");

                if (answer == "-1")
                {
                    MainStaticClass.WriteRecordErrorLog("Сервер вернул -1", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "");
                    return ClientsCompareResult.Error;
                }

                string decrypt_answer = CryptorEngine.Decrypt(answer, true, key);
                dynamic serverData = JsonConvert.DeserializeObject(decrypt_answer);

                if (serverData != null && serverData.count != null)
                {
                    serverCount = (int)serverData.count;
                }
                else
                {
                    return ClientsCompareResult.Error;
                }

                // === ШАГ 3: СРАВНЕНИЕ С УЧЕТОМ ПОРОГА ===

                // Допустимая разница. Если расхождение больше этого значения - это проблема.
                // Настройте это число под ваши реалии (например, 100 или 500)
                const int CRITICAL_THRESHOLD = 5000;

                // Считаем разницу по модулю (неважно, локальных больше или серверных)
                int difference = Math.Abs(localCount - serverCount);

                Console.WriteLine($"[СВЕРКА КЛИЕНТОВ] Локально: {localCount} | Сервер: {serverCount} | Разница: {difference}");

                if (difference == 0)
                {
                    return ClientsCompareResult.Equals;
                }
                else if (difference <= CRITICAL_THRESHOLD)
                {
                    // Разница есть, но она в пределах нормы (например, 20 человек)
                    MainStaticClass.WriteRecordErrorLog($"Незначительная рассинхронизация клиентов. Локально: {localCount}, Сервер: {serverCount}", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "ВНИМАНИЕ");
                    return ClientsCompareResult.MinorDifference;
                }
                else
                {
                    // Разница критическая (например, 1000 человек)
                    MainStaticClass.WriteRecordErrorLog($"КРИТИЧЕСКАЯ рассинхронизация клиентов! Локально: {localCount}, Сервер: {serverCount}", "CheckClientsCountSync", 0, MainStaticClass.CashDeskNumber, "ОШИБКА СИНХРОНИЗАЦИИ");
                    return ClientsCompareResult.MajorDifference;
                }
            }
            catch (System.Net.WebException ex)
            {
                HandleWebException(ex, "CheckClientsCountSync");
                return ClientsCompareResult.Error;
            }
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "CheckClientsCountSync (Ошибка при сверке)");
                return ClientsCompareResult.Error;
            }
        }

        public enum ClientsCompareResult
        {
            Equals,          // Идеальное совпадение (или разница = 0)
            MinorDifference, // Небольшая разница (в пределах допуска, не страшно)
            MajorDifference, // Критическая разница (явная проблема, нужен перезалив)
            Error            // Техническая ошибка (упала БД, нет сети и т.д.)
        }

        private async Task UploadPhoneClients()
        {
            //StringBuilder sb = new StringBuilder();
            PhonesClients phonesClients = new PhonesClients();
            phonesClients.CodeShop = MainStaticClass.Code_Shop;
            phonesClients.NickShop = MainStaticClass.Nick_Shop;
            phonesClients.ListPhoneClient = new List<PhoneClient>();

            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();

            try
            {
                conn.Open();
                string query = " SELECT barcode, phone  FROM temp_phone_clients; ";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    PhoneClient phoneClient = new PhoneClient();
                    phoneClient.NumPhone = reader["phone"].ToString().Trim();
                    phoneClient.ClientCode = reader["barcode"].ToString();
                    phonesClients.ListPhoneClient.Add(phoneClient);
                }
                reader.Close();
                reader.Dispose();

                if (phonesClients.ListPhoneClient.Count == 0)
                {
                    return;
                }

                if (!MainStaticClass.service_is_worker())
                {
                    //MessageBox.Show("Веб сервис недоступен");
                    return;
                }

                DS ds = await ServiceLocator.DsAsync();
                ds.Timeout = 20000;

                //Получить параметра для запроса на сервер 
                string nick_shop = MainStaticClass.Nick_Shop.Trim();
                if (nick_shop.Trim().Length == 0)
                {
                    //MessageBox.Show(" Не удалось получить название магазина ");
                    return;
                }

                string code_shop = MainStaticClass.Code_Shop.Trim();
                if (code_shop.Trim().Length == 0)
                {
                    //MessageBox.Show(" Не удалось получить код магазина ");
                    return;
                }

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop.Trim() + count_day.Trim() + code_shop.Trim();
                string data = JsonConvert.SerializeObject(phonesClients, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                string encrypt_string = CryptorEngine.Encrypt(data, true, key);
                //string answer = ds.UploadPhoneClients(nick_shop, encrypt_string,MainStaticClass.GetWorkSchema.ToString());
                string answer = ds.UploadPhoneClients(nick_shop, encrypt_string, "4");
                if (answer == "1")
                {
                    query = "DELETE FROM temp_phone_clients";
                    command = new NpgsqlCommand(query, conn);
                    command.ExecuteNonQuery();
                    command.Dispose();
                }
                else
                {
                    //MessageBox.Show("Произошли ошибки на сервере при передаче телефонов клиентов");
                    MainStaticClass.WriteRecordErrorLog("Произошли ошибки на сервере при передаче телефонов клиентов", "UploadPhoneClients", 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию о телефонах клиентов");
                }
                conn.Close();
            }
            catch (System.Net.WebException ex)
            {
                HandleWebException(ex, "UploadPhoneClients");
            }
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию о телефонах клиентов");
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }
        }

        // Вспомогательные классы OpenCloseShop, DeletedItem, RecordsErrorLog оставляем без изменений
        // ...
        class OpenCloseShop { public DateTime? Open { get; set; } public DateTime? Close { get; set; } public DateTime Date { get; set; } public bool ItsSent { get; set; } }

        private async Task sent_open_close_shop()
        {
            // Получаем данные из БД
            List<OpenCloseShop> closeShops = await get_open_close_shop();

            if (closeShops.Count == 0) return;

            try
            {
                //DS ds = MainStaticClass.get_ds();
                DS ds = await ServiceLocator.DsAsync();
                ds.Timeout = 20000;

                string nick_shop = MainStaticClass.Nick_Shop.Trim();
                if (string.IsNullOrEmpty(nick_shop)) return;

                string code_shop = MainStaticClass.Code_Shop.Trim();
                if (string.IsNullOrEmpty(code_shop)) return;

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop + count_day + code_shop;

                string data = JsonConvert.SerializeObject(closeShops, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                string data_crypt = CryptorEngine.Encrypt(data, true, key);

                // Вызов веб-метода
                bool result = ds.UploadOpeningClosingShops(nick_shop, data_crypt, "4");

                if (result)
                {
                    MarkShopsAsSent(closeShops);
                }
            }
            catch (System.Net.WebException ex)
            {
                HandleWebException(ex, "sent_open_close_shop");
            }
            // 2. Ловим остальные ошибки (JSON, БД при записи и т.д.)
            catch (Exception ex)
            {
                // Кэш веб-сервиса НЕ сбрасываем, так как проблема скорее всего не в сети
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "sent_open_close_shop");
            }
        }

        private void MarkShopsAsSent(List<OpenCloseShop> shops)
        {
            if (shops == null || shops.Count == 0) return;
            using (var conn = MainStaticClass.NpgsqlConn())
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var shop in shops)
                        {
                            string updateQuery = "UPDATE public.open_close_shop SET its_sent = true WHERE date = @date";
                            using (var cmd = new NpgsqlCommand(updateQuery, conn, transaction))
                            {
                                cmd.Parameters.AddWithValue("@date", shop.Date.Date);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Ошибка при обновлении its_sent");
                    }
                }
            }
        }

        private async Task<List<OpenCloseShop>> get_open_close_shop()
        {
            List<OpenCloseShop> openCloseShops = new List<OpenCloseShop>();
            using (var conn = MainStaticClass.NpgsqlConn())
            {
                try
                {
                    conn.Open();
                    string query = "SELECT open, close, date, its_sent FROM public.open_close_shop WHERE its_sent = false;";
                    using (var command = new NpgsqlCommand(query, conn))
                    using (var reader = command.ExecuteReader())
                    {
                        int openOrdinal = reader.GetOrdinal("open");
                        int closeOrdinal = reader.GetOrdinal("close");
                        int dateOrdinal = reader.GetOrdinal("date");
                        int itsSentOrdinal = reader.GetOrdinal("its_sent");
                        while (reader.Read())
                        {
                            var openCloseShop = new OpenCloseShop
                            {
                                Open = reader.IsDBNull(openOrdinal) ? (DateTime?)null : reader.GetDateTime(openOrdinal),
                                Close = reader.IsDBNull(closeOrdinal) ? (DateTime?)null : reader.GetDateTime(closeOrdinal),
                                Date = reader.GetDateTime(dateOrdinal),
                                ItsSent = reader.GetBoolean(itsSentOrdinal)
                            };
                            openCloseShops.Add(openCloseShop);
                        }
                    }
                }
                catch (NpgsqlException ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Отправка даты открытия/закрытия магазина"); }
                catch (Exception ex) { MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Отправка даты открытия/закрытия магазина"); }
            }
            return openCloseShops;
        }

        /// <summary>
        /// Централизованная обработка ошибок сети.
        /// Сбрасывает кэш DNS при таймауте или недоступности сервера.
        /// </summary>
        private void HandleWebException(System.Net.WebException ex, string context)
        {
            if (ex.Status == System.Net.WebExceptionStatus.Timeout ||
                ex.Status == System.Net.WebExceptionStatus.ConnectFailure)
            {
                Console.WriteLine($"[WebService] {context}: Ошибка сети ({ex.Status}). Сброс кэша DNS...");
                MainStaticClass.ResetDsCache();
            }
            else
            {
                // Для ошибок протокола (404, 500) кэш не сбрасываем, просто пишем лог
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, $"{context} (WebException: {ex.Status})");
            }
        }

        public class DeletedItem
        {
            public string num_doc { get; set; }
            public string num_cash { get; set; }
            public string date_time_start { get; set; }
            public string date_time_action { get; set; }
            public string tovar { get; set; }
            public string quantity { get; set; }
            public string type_of_operation { get; set; }
            public string guid { get; set; }
            public string autor { get; set; }
            public string reason { get; set; }
        }

        public class DeletedItems : IDisposable
        {
            public string Version { get; set; }
            public string NickShop { get; set; }
            public string CodeShop { get; set; }
            public List<DeletedItem> ListDeletedItem { get; set; }
            void IDisposable.Dispose() { }
        }

        private async Task UploadDeletedItems()
        {
            DeletedItems deletedItems = new DeletedItems();
            deletedItems.CodeShop = MainStaticClass.Code_Shop;
            deletedItems.NickShop = MainStaticClass.Nick_Shop;
            deletedItems.ListDeletedItem = new List<DeletedItem>();
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();

            try
            {
                conn.Open();
                string query = "SELECT num_doc, num_cash, date_time_start, date_time_action, tovar, quantity, type_of_operation,guid,reason FROM deleted_items;";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    DeletedItem deletedItem = new DeletedItem();
                    deletedItem.num_doc = reader["num_doc"].ToString();
                    deletedItem.num_cash = reader["num_cash"].ToString();
                    deletedItem.date_time_start = reader["date_time_start"].ToString();
                    deletedItem.date_time_action = reader["date_time_action"].ToString();
                    deletedItem.tovar = reader["tovar"].ToString();
                    deletedItem.quantity = reader["quantity"].ToString();
                    deletedItem.type_of_operation = reader["type_of_operation"].ToString();
                    deletedItem.guid = reader["guid"].ToString();
                    deletedItem.autor = MainStaticClass.CashOperatorInn;
                    deletedItem.reason = reader["reason"].ToString();
                    deletedItems.ListDeletedItem.Add(deletedItem);
                }
                reader.Close();
                reader.Dispose();

                if (deletedItems.ListDeletedItem.Count == 0) return;

                if (!MainStaticClass.service_is_worker()) return;

                //DS ds = MainStaticClass.get_ds();
                DS ds = await ServiceLocator.DsAsync();
                ds.Timeout = 20000;

                string nick_shop = MainStaticClass.Nick_Shop.Trim();
                if (nick_shop.Trim().Length == 0) { Console.WriteLine("Не удалось получить название магазина (UploadDeletedItems)"); return; }

                string code_shop = MainStaticClass.Code_Shop.Trim();
                if (code_shop.Trim().Length == 0) { Console.WriteLine("Не удалось получить код магазина (UploadDeletedItems)"); return; }

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop.Trim() + count_day.Trim() + code_shop.Trim();
                string data = JsonConvert.SerializeObject(deletedItems, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
                string encrypt_string = CryptorEngine.Encrypt(data, true, key);
                string answer = ds.UploadDeletedItems(nick_shop, encrypt_string, MainStaticClass.GetWorkSchema.ToString());

                if (answer == "1")
                {
                    query = "DELETE FROM deleted_items";
                    command = new NpgsqlCommand(query, conn);
                    command.ExecuteNonQuery();
                }
                else { MainStaticClass.WriteRecordErrorLog("Произошли ошибки при передаче удаленных строк", "UploadDeletedItems", 0, MainStaticClass.CashDeskNumber, "не удалось передать информацию об удаленных строках"); }
                command.Dispose();
                conn.Close();
            }
            catch (System.Net.WebException ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "UploadDeletedItems");
                HandleWebException(ex, "UploadDeletedItems");
            }
            // 2. Ловим остальные ошибки (JSON, БД при записи и т.д.)
            catch (Exception ex)
            {
                // Кэш веб-сервиса НЕ сбрасываем, так как проблема скорее всего не в сети
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "UploadDeletedItems");
            }
            finally { if (conn.State == ConnectionState.Open) conn.Close(); }
        }

        private async Task UploadErrorsLog()
        {
            try
            {
                var recordsErrorLog = ReadErrorLogsFromDatabase();
                if (recordsErrorLog.ErrorLogs.Count > 0)
                {
                    bool uploadResult = await UploadErrorLogsToServer(recordsErrorLog);
                    if (uploadResult) DeleteErrorLogsFromDatabase(recordsErrorLog);
                }
            }
            catch (System.Net.WebException ex)
            {
                HandleWebException(ex, "UploadErrorsLog");
            }
            // 2. Остальные ошибки (БД, JSON)
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Произошла ошибка при загрузке логов ошибок");
            }
        }

        public class RecordsErrorLog { public string Shop { get; set; } public short CashDeskNumber { get; set; } public List<RecordErrorLog> ErrorLogs { get; set; } = new List<RecordErrorLog>(); }
        public class RecordErrorLog { public string ErrorMessage { get; set; } public string MethodName { get; set; } public long NumDoc { get; set; } public string Description { get; set; } public DateTime DateTimeRecord { get; set; } }

        private RecordsErrorLog ReadErrorLogsFromDatabase()
        {
            RecordsErrorLog recordsErrorLog = new RecordsErrorLog();
            recordsErrorLog.Shop = MainStaticClass.Nick_Shop;
            recordsErrorLog.CashDeskNumber = Convert.ToInt16(MainStaticClass.CashDeskNumber);

            using (var connection = MainStaticClass.NpgsqlConn())
            {
                connection.Open();
                string query = "SELECT error_message, date_time_record, num_doc, method_name, description FROM public.errors_log";
                using (var command = new NpgsqlCommand(query, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var logError = new RecordErrorLog
                        {
                            ErrorMessage = reader["error_message"].ToString().Trim(),
                            DateTimeRecord = reader.GetDateTime(reader.GetOrdinal("date_time_record")),
                            NumDoc = reader.GetInt64(reader.GetOrdinal("num_doc")),
                            MethodName = reader["method_name"].ToString().Trim(),
                            Description = reader["description"].ToString().Trim()
                        };
                        recordsErrorLog.ErrorLogs.Add(logError);
                    }
                }
            }
            return recordsErrorLog;
        }

        private async Task<bool> UploadErrorLogsToServer(RecordsErrorLog recordsErrorLog)
        {
            string nick_shop = MainStaticClass.Nick_Shop.Trim();
            string code_shop = MainStaticClass.Code_Shop.Trim();
            if (string.IsNullOrEmpty(nick_shop) || string.IsNullOrEmpty(code_shop)) return false;

            string count_day = CryptorEngine.get_count_day();
            string key = nick_shop + count_day + code_shop;
            string data = JsonConvert.SerializeObject(recordsErrorLog, Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
            string data_crypt = CryptorEngine.Encrypt(data, true, key);

            //DS ds = MainStaticClass.get_ds();
            DS ds = await ServiceLocator.DsAsync();
            ds.Timeout = 20000;

            // ✅ УБРАЛИ try-catch. Теперь, если сервер упадет (Timeout), исключение полетит в UploadErrorsLog
            return ds.UploadErrorLogPortionJson(nick_shop, data_crypt, MainStaticClass.GetWorkSchema.ToString());
        }

        private void DeleteErrorLogsFromDatabase(RecordsErrorLog recordsErrorLog)
        {
            using (var connection = MainStaticClass.NpgsqlConn())
            {
                connection.Open();
                foreach (var recordErrorLog in recordsErrorLog.ErrorLogs)
                {
                    string query = "DELETE FROM public.errors_log WHERE date_time_record = @DateTimeRecord";
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@DateTimeRecord", recordErrorLog.DateTimeRecord);
                        command.ExecuteNonQuery();
                    }
                }
            }
        }

        private async Task CheckFilesAndFolders()
        {
            try
            {
                string startupPath = AppContext.BaseDirectory;
                string folderPathPictures = Path.Combine(startupPath, "Pictures2");
                await Task.Run(() =>
                {
                    if (!Directory.Exists(folderPathPictures))
                    {
                        Directory.CreateDirectory(folderPathPictures);
                        Console.WriteLine($"Папка создана: {folderPathPictures}");
                    }
                    else { _ = ClearFolder(folderPathPictures); Console.WriteLine($"Папка очищена: {folderPathPictures}"); }
                });
            }
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Проверка/создание файлов и папок");
                await Dispatcher.UIThread.InvokeAsync(async () => { await MessageBoxHelper.Show($"Ошибка при работе с папкой Pictures2: {ex.Message}", "Ошибка", this); });
            }
        }

        private async Task ClearFolder(string folderPath)
        {
            try
            {
                foreach (string file in Directory.GetFiles(folderPath)) { try { File.Delete(file); } catch (Exception ex) { Console.WriteLine($"Не удалось удалить файл {file}: {ex.Message}"); } }
                foreach (string subFolder in Directory.GetDirectories(folderPath)) { try { Directory.Delete(subFolder, true); } catch (Exception ex) { Console.WriteLine($"Не удалось удалить папку {subFolder}: {ex.Message}"); } }
            }
            catch (Exception ex) { throw new Exception($"Ошибка при очистке папки {folderPath}: {ex.Message}", ex); }
        }

        private async Task loadBonusClients()
        {
            Console.WriteLine("[CLIENTS] === Запуск фоновой загрузки клиентов ===");
            try
            {
                await CheckCorectClients();

                // LoadDataWebService - это Window (Avalonia): создавать его в фоновом потоке нельзя.
                // Конструктор падал, исключение проглатывалось fire-and-forget Task'ом, и
                // load_bonus_clients не вызывался ВООБЩЕ (точка останова не срабатывала).
                // Синхронизация клиентов теперь идёт через статический метод БЕЗ создания окна.
                await LoadDataWebService.load_bonus_clients_static(false);

                Console.WriteLine("[CLIENTS] === Фоновая загрузка клиентов завершена ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CLIENTS] !!! НЕОБРАБОТАННАЯ ОШИБКА фоновой загрузки клиентов: {ex}");
            }
        }

        // ✅ Пункт 3 и 4: Исправленный метод
        private async Task<int> check_system_taxation()
        {
            int result = 0;
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            try
            {
                conn.Open();
                string query = "SELECT system_taxation FROM constants";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                result = Convert.ToInt16(command.ExecuteScalar());
            }
            catch (NpgsqlException ex)
            {
                // ✅ Пункт 4: Dispatcher и передача this
                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show("Ошибка sql check_system_taxation " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
            catch (Exception ex)
            {
                // ✅ Пункт 4: Dispatcher и передача this
                await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    await MessageBoxHelper.Show("Общая ошибка check_system_taxation " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                });
            }
            finally
            {
                // ✅ Пункт 3: Убран дубликат проверки
                if (conn.State == ConnectionState.Open)
                {
                    await conn.CloseAsync();
                }
            }
            return result;
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }
    }
}
