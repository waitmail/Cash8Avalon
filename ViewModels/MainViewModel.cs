// using Avalonia.Controls;
// using System;
// using System.Collections.Generic;
// using System.ComponentModel;
// using System.Runtime.CompilerServices;
// using System.Threading.Tasks;
// using System.Windows.Input;
//
// namespace Cash8Avalon.ViewModels
// {
//     public class MainViewModel : INotifyPropertyChanged
//     {
//         private string _statusMessage = "Готово";
//         public string StatusMessage
//         {
//             get => _statusMessage;
//             set
//             {
//                 if (_statusMessage != value)
//                 {
//                     _statusMessage = value;
//                     OnPropertyChanged();
//                 }
//             }
//         }
//
//         private Control _currentContent;
//         public Control CurrentContent
//         {
//             get => _currentContent;
//             set
//             {
//                 if (_currentContent != value)
//                 {
//                     _currentContent = value;
//                     OnPropertyChanged();
//                 }
//             }
//         }
//
//         // Хранилище открытых окон
//         private readonly Dictionary<Type, Window> _openWindows = new();
//
//         // Флаг для UserControl
//         private bool _isReceiptsOpen = false;
//
//         // === КОМАНДЫ ===
//         public ICommand OpenConstantsCommand { get; }
//         public ICommand OpenFiscalPrinterCommand { get; }
//         public ICommand ExitCommand { get; }
//         public ICommand OpenReceiptsCommand { get; }
//         public ICommand OpenCashChecksCommand { get; }
//         public ICommand CloseContentCommand { get; }
//         public ICommand OpenSettingConnectCommand { get; }
//         public ICommand OpenInternetDataLoadCommand { get; }
//         public ICommand OpenProgramInfoCommand { get; }
//         public ICommand OpenLoadProgramFromInternetCommand { get; }
//
//         public MainViewModel()
//         {
//             // ✅ ИСПОЛЬЗУЕМ AsyncRelayCommand для окон, которые открываются через ShowDialog
//             OpenConstantsCommand = new AsyncRelayCommand(OpenConstants, () => CanOpenWindow<Constants>());
//             OpenFiscalPrinterCommand = new AsyncRelayCommand(OpenFiscalPrinter, () => CanOpenWindow<FPTK22>());
//             OpenInternetDataLoadCommand = new AsyncRelayCommand(OpenInternetDataLoad, () => CanOpenWindow<LoadDataWebService>());
//             OpenSettingConnectCommand = new AsyncRelayCommand(OpenSettingConnect, () => CanOpenWindow<SettingConnect>());
//             OpenProgramInfoCommand = new AsyncRelayCommand(OpenProgramInfo, () => CanOpenWindow<ProgramInfo>());
//             OpenLoadProgramFromInternetCommand = new AsyncRelayCommand(OpenLoadProgramFromInternet, () => CanOpenWindow<LoadProgramFromInternet>());
//
//             // Синхронные команды остаются с обычным RelayCommand
//             ExitCommand = new RelayCommand(ExitApplication);
//             OpenReceiptsCommand = new RelayCommand(OpenReceipts);
//             OpenCashChecksCommand = new RelayCommand(OpenCashChecks);
//             CloseContentCommand = new RelayCommand(CloseCurrentContent);
//         }
//
//         private bool CanOpenWindow<T>() where T : Window
//         {
//             return !_openWindows.ContainsKey(typeof(T));
//         }
//
//         // ✅ МЕТОД СТАЛ АСИНХРОННЫМ И ИСПОЛЬЗУЕТ ShowDialog
//         private async Task<T> OpenWindow<T>(string operationName) where T : Window, new()
//         {
//             try
//             {
//                 StatusMessage = $"Открытие {operationName}...";
//
//                 if (_openWindows.TryGetValue(typeof(T), out var existingWindow) && existingWindow != null)
//                 {
//                     existingWindow.Activate();
//                     existingWindow.WindowState = WindowState.Normal;
//                     StatusMessage = $"{operationName} уже открыто";
//                     return (T)existingWindow;
//                 }
//
//                 var window = new T();
//                 _openWindows[typeof(T)] = window;
//                 window.ShowInTaskbar = true; // Показываем в панели задач
//
//                 // Обработка закрытия
//                 window.Closed += (s, e) =>
//                 {
//                     _openWindows.Remove(typeof(T));
//                     StatusMessage = "Готово";
//                     RefreshAllCommands();
//                 };
//
//                 // ✅ БЛОКИРУЕМ КНОПКИ МЕНЮ СРАЗУ (чтобы не нажали дважды)
//                 RefreshAllCommands();
//
//                 var mainWindow = MainStaticClass.MainWindow;
//                 if (mainWindow != null && mainWindow.IsVisible)
//                 {
//                     // ✅ ShowDialog автоматически устанавливает Owner и держит окно поверх!
//                     await window.ShowDialog(mainWindow);
//                 }
//                 else
//                 {
//                     window.Show(); // Fallback
//                 }
//
//                 StatusMessage = $"{operationName} закрыто";
//                 return window;
//             }
//             catch (Exception ex)
//             {
//                 Console.WriteLine($"✗ Ошибка открытия {operationName}: {ex.Message}");
//                 StatusMessage = $"Ошибка: {ex.Message}";
//                 _openWindows.Remove(typeof(T));
//                 return null;
//             }
//             finally
//             {
//                 RefreshAllCommands();
//             }
//         }
//
//         private void RefreshAllCommands()
//         {
//             (OpenConstantsCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//             (OpenFiscalPrinterCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//             (OpenInternetDataLoadCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//             (OpenSettingConnectCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//             (OpenProgramInfoCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//             (OpenLoadProgramFromInternetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
//         }
//
//         public void OpenCashChecks()
//         {
//             OpenReceipts();
//         }
//
//         // ✅ Методы стали возвращать Task для совместимости с AsyncRelayCommand
//         private async Task OpenConstants() => await OpenWindow<Constants>("Настройки");
//         private async Task OpenFiscalPrinter() => await OpenWindow<FPTK22>("Настройка ФП");
//         private async Task OpenInternetDataLoad() => await OpenWindow<LoadDataWebService>("загрузки данных");
//         private async Task OpenSettingConnect() => await OpenWindow<SettingConnect>("параметры БД");
//         private async Task OpenProgramInfo() => await OpenWindow<ProgramInfo>("О программе");
//         private async Task OpenLoadProgramFromInternet() => await OpenWindow<LoadProgramFromInternet>("Обновление");
//
//         // === ЛОГИКА ДЛЯ USERCONTROL (остается синхронной) ===
//         private void OpenReceipts()
//         {
//             if (_isReceiptsOpen)
//             {
//                 CurrentContent = null;
//                 _isReceiptsOpen = false;
//             }
//
//             try
//             {
//                 _isReceiptsOpen = true;
//                 StatusMessage = "Открытие кассовых чеков...";
//
//                 var cashChecksControl = new Cash_checks();
//                 cashChecksControl.RequestClose += (s, e) =>
//                 {
//                     _isReceiptsOpen = false;
//                     CloseCurrentContent();
//                 };
//
//                 CurrentContent = cashChecksControl;
//                 StatusMessage = "Кассовые чеки открыты";
//             }
//             catch (Exception ex)
//             {
//                 _isReceiptsOpen = false;
//                 Console.WriteLine($"✗ Ошибка открытия чеков: {ex.Message}");
//                 StatusMessage = $"Ошибка: {ex.Message}";
//             }
//         }
//
//         private void CloseCurrentContent()
//         {
//             CurrentContent = null;
//             StatusMessage = "Готово";
//         }
//
//         private void ExitApplication()
//         {
//             Environment.Exit(0);
//         }
//
//         public event PropertyChangedEventHandler? PropertyChanged;
//         protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
//         {
//             PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
//         }
//     }
//
//     public interface IClosableControl
//     {
//         event EventHandler RequestClose;
//     }
//
//     // ✅ СТАНДАРТНЫЙ RelayCommand (для синхронных команд)
//     public class RelayCommand : ICommand
//     {
//         private readonly Action _execute;
//         private readonly Func<bool>? _canExecute;
//
//         public event EventHandler? CanExecuteChanged;
//
//         public RelayCommand(Action execute, Func<bool>? canExecute = null)
//         {
//             _execute = execute ?? throw new ArgumentNullException(nameof(execute));
//             _canExecute = canExecute;
//         }
//
//         public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
//         public void Execute(object? parameter) => _execute();
//         public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
//     }
//
//     // ✅ НОВЫЙ AsyncRelayCommand (для асинхронных команд с ShowDialog)
//     public class AsyncRelayCommand : ICommand
//     {
//         private readonly Func<Task> _execute;
//         private readonly Func<bool>? _canExecute;
//         private bool _isExecuting;
//
//         public event EventHandler? CanExecuteChanged;
//
//         public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
//         {
//             _execute = execute ?? throw new ArgumentNullException(nameof(execute));
//             _canExecute = canExecute;
//         }
//
//         public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke() ?? true);
//
//         public async void Execute(object? parameter)
//         {
//             if (!_isExecuting)
//             {
//                 _isExecuting = true;
//                 try
//                 {
//                     await _execute();
//                 }
//                 finally
//                 {
//                     _isExecuting = false;
//                     RaiseCanExecuteChanged();
//                 }
//             }
//         }
//
//         public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
//     }
// }

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Cash8Avalon.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private string _statusMessage = "Готово";
        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                if (_statusMessage != value)
                {
                    _statusMessage = value;
                    OnPropertyChanged();
                }
            }
        }

        private Control _currentContent;
        public Control CurrentContent
        {
            get => _currentContent;
            set
            {
                if (_currentContent != value)
                {
                    _currentContent = value;
                    OnPropertyChanged();
                    // Для биндинга IsVisible="{Binding !HasContent}" (заглушка
                    // «ничего не открыто»): уведомляем и о вычисляемом свойстве
                    OnPropertyChanged(nameof(HasContent));
                }
            }
        }

        // Вычисляемое свойство для заглушки: true — какой-то контент открыт
        public bool HasContent => CurrentContent != null;

        // Хранилище открытых окон
        private readonly Dictionary<Type, Window> _openWindows = new();

        // Флаг для UserControl
        private bool _isReceiptsOpen = false;

        // === КОМАНДЫ ===
        public ICommand OpenConstantsCommand { get; }
        public ICommand OpenFiscalPrinterCommand { get; }
        public ICommand ExitCommand { get; }
        public ICommand OpenReceiptsCommand { get; }
        public ICommand OpenCashChecksCommand { get; }
        public ICommand CloseContentCommand { get; }
        public ICommand OpenSettingConnectCommand { get; }
        public ICommand OpenInternetDataLoadCommand { get; }
        public ICommand OpenProgramInfoCommand { get; }
        public ICommand OpenLoadProgramFromInternetCommand { get; }

        public MainViewModel()
        {
            // ✅ ИСПОЛЬЗУЕМ AsyncRelayCommand для окон, которые открываются через ShowDialog
            OpenConstantsCommand = new AsyncRelayCommand(OpenConstants, () => CanOpenWindow<Constants>());
            OpenFiscalPrinterCommand = new AsyncRelayCommand(OpenFiscalPrinter, () => CanOpenWindow<FPTK22>());
            OpenInternetDataLoadCommand = new AsyncRelayCommand(OpenInternetDataLoad, () => CanOpenWindow<LoadDataWebService>());
            OpenSettingConnectCommand = new AsyncRelayCommand(OpenSettingConnect, () => CanOpenWindow<SettingConnect>());
            OpenProgramInfoCommand = new AsyncRelayCommand(OpenProgramInfo, () => CanOpenWindow<ProgramInfo>());
            OpenLoadProgramFromInternetCommand = new AsyncRelayCommand(OpenLoadProgramFromInternet, () => CanOpenWindow<LoadProgramFromInternet>());

            // Синхронные команды остаются с обычным RelayCommand
            ExitCommand = new RelayCommand(ExitApplication);
            OpenReceiptsCommand = new RelayCommand(OpenReceipts);
            OpenCashChecksCommand = new RelayCommand(OpenCashChecks);
            CloseContentCommand = new RelayCommand(CloseCurrentContent);
        }

        private bool CanOpenWindow<T>() where T : Window
        {
            return !_openWindows.ContainsKey(typeof(T));
        }

        // ✅ МЕТОД СТАЛ АСИНХРОННЫМ И ИСПОЛЬЗУЕТ ShowDialog
        private async Task<T> OpenWindow<T>(string operationName) where T : Window, new()
        {
            try
            {
                StatusMessage = $"Открытие {operationName}...";

                if (_openWindows.TryGetValue(typeof(T), out var existingWindow) && existingWindow != null)
                {
                    existingWindow.Activate();
                    existingWindow.WindowState = WindowState.Normal;
                    StatusMessage = $"{operationName} уже открыто";
                    return (T)existingWindow;
                }

                var window = new T();
                _openWindows[typeof(T)] = window;
                window.ShowInTaskbar = true; // Показываем в панели задач

                // Обработка закрытия
                window.Closed += (s, e) =>
                {
                    _openWindows.Remove(typeof(T));
                    StatusMessage = "Готово";
                    RefreshAllCommands();
                };

                // ✅ БЛОКИРУЕМ КНОПКИ МЕНЮ СРАЗУ (чтобы не нажали дважды)
                RefreshAllCommands();

                var mainWindow = MainStaticClass.MainWindow;
                if (mainWindow != null && mainWindow.IsVisible)
                {
                    // ✅ ShowDialog автоматически устанавливает Owner и держит окно поверх!
                    await window.ShowDialog(mainWindow);
                }
                else
                {
                    window.Show(); // Fallback
                }

                StatusMessage = $"{operationName} закрыто";
                return window;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ошибка открытия {operationName}: {ex.Message}");
                StatusMessage = $"Ошибка: {ex.Message}";
                _openWindows.Remove(typeof(T));
                return null;
            }
            finally
            {
                RefreshAllCommands();
            }
        }

        private void RefreshAllCommands()
        {
            (OpenConstantsCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (OpenFiscalPrinterCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (OpenInternetDataLoadCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (OpenSettingConnectCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (OpenProgramInfoCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            (OpenLoadProgramFromInternetCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        }

        public void OpenCashChecks()
        {
            OpenReceipts();
        }

        // ✅ Методы стали возвращать Task для совместимости с AsyncRelayCommand
        private async Task OpenConstants() => await OpenWindow<Constants>("Настройки");
        private async Task OpenFiscalPrinter() => await OpenWindow<FPTK22>("Настройка ФП");
        private async Task OpenInternetDataLoad() => await OpenWindow<LoadDataWebService>("загрузки данных");
        private async Task OpenSettingConnect() => await OpenWindow<SettingConnect>("параметры БД");
        private async Task OpenProgramInfo() => await OpenWindow<ProgramInfo>("О программе");
        private async Task OpenLoadProgramFromInternet() => await OpenWindow<LoadProgramFromInternet>("Обновление");

        // === ЛОГИКА ДЛЯ USERCONTROL (остается синхронной) ===
        private void OpenReceipts()
        {
            if (_isReceiptsOpen)
            {
                CurrentContent = null;
                _isReceiptsOpen = false;
            }

            try
            {
                _isReceiptsOpen = true;
                StatusMessage = "Открытие кассовых чеков...";

                var cashChecksControl = new Cash_checks();
                cashChecksControl.RequestClose += (s, e) =>
                {
                    _isReceiptsOpen = false;
                    CloseCurrentContent();
                };

                CurrentContent = cashChecksControl;
                StatusMessage = "Кассовые чеки открыты";
            }
            catch (Exception ex)
            {
                _isReceiptsOpen = false;
                Console.WriteLine($"✗ Ошибка открытия чеков: {ex.Message}");
                StatusMessage = $"Ошибка: {ex.Message}";
            }
        }

        private void CloseCurrentContent()
        {
            CurrentContent = null;
            StatusMessage = "Готово";
        }

        private void ExitApplication()
        {
            // Штатный выход: закрываем ГЛАВНОЕ окно. Сработает MainWindow_Closing:
            // splash «Завершение работы» → выгрузка данных на сервер (таймаут 25 сек)
            // → закрытие остальных окон → приложение завершится само
            // (ShutdownMode.OnLastWindowClose по умолчанию).
            //
            // Environment.Exit(0) здесь применять НЕЛЬЗЯ: он убивает процесс мгновенно,
            // минуя выгрузку данных, аккуратное закрытие ФН и все Closing-обработчики.
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime
                && desktopLifetime.MainWindow != null)
            {
                desktopLifetime.MainWindow.Close();
            }
            else
            {
                // Запасной вариант: главного окна уже нет — просто завершаем процесс
                Environment.Exit(0);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public interface IClosableControl
    {
        event EventHandler RequestClose;
    }

    // ✅ СТАНДАРТНЫЙ RelayCommand (для синхронных команд)
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public event EventHandler? CanExecuteChanged;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) => _execute();
        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    // ✅ НОВЫЙ AsyncRelayCommand (для асинхронных команд с ShowDialog)
    public class AsyncRelayCommand : ICommand
    {
        private readonly Func<Task> _execute;
        private readonly Func<bool>? _canExecute;
        private bool _isExecuting;

        public event EventHandler? CanExecuteChanged;

        public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke() ?? true);

        public async void Execute(object? parameter)
        {
            if (!_isExecuting)
            {
                _isExecuting = true;
                try
                {
                    await _execute();
                }
                finally
                {
                    _isExecuting = false;
                    RaiseCanExecuteChanged();
                }
            }
        }

        public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}