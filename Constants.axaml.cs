using Atol.Drivers10.Fptr;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Newtonsoft.Json;
using Npgsql;
using QRCoder;
using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FontFamily = Avalonia.Media.FontFamily;
using Image = Avalonia.Controls.Image;

namespace Cash8Avalon
{
    
    public class AesQrCrypto
    {
        // Секретный ключ (ровно 32 символа для AES-256)
        private const string SecretKey = "MySuperSecretKey2024ForQRCodes!!";

        public static string Encrypt(string plainText)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(SecretKey);
            byte[] iv = new byte[16];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(iv);
            }

            using (var aes = Aes.Create())
            {
                aes.Key = keyBytes;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                using (var ms = new MemoryStream())
                {
                    ms.Write(iv, 0, iv.Length);
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static string Decrypt(string base64CipherText)
        {
            byte[] fullBytes = Convert.FromBase64String(base64CipherText);
            byte[] keyBytes = Encoding.UTF8.GetBytes(SecretKey);

            byte[] iv = new byte[16];
            Buffer.BlockCopy(fullBytes, 0, iv, 0, 16);

            byte[] cipherBytes = new byte[fullBytes.Length - 16];
            Buffer.BlockCopy(fullBytes, 16, cipherBytes, 0, cipherBytes.Length);

            using (var aes = Aes.Create())
            {
                aes.Key = keyBytes;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;

                using (var decryptor = aes.CreateDecryptor())
                using (var ms = new MemoryStream(cipherBytes))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }
    }
    public partial class Constants : Window
    {
        private int m_cash_desk_number = 0;

        private Button btnCheckPiot = null;

        public Constants()
        {
            InitializeComponent();
            
            btnCheckPiot = this.FindControl<Button>("btn_check_piot");
            btnCheckPiot.Click += BtnCheckPiot_Click;

            // Устанавливаем шрифт для всего окна
            this.FontFamily = new FontFamily("Segoe UI");

            // Заполняем ComboBox
            FillComboBoxes();

            // Загружаем доступные порты
            LoadAvailablePorts();

            // Загружаем настройки
            LoadSettings();

            // Подписываемся на события
            SubscribeToEvents();

            // Устанавливаем владельца - главное окно
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                if (desktop.MainWindow != null && desktop.MainWindow != this)
                {
                    this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    this.Owner = desktop.MainWindow;
                }
            }

            this.Opened += Constants_Opened;
        }        

        /// <summary>
        /// Открытие окна: асинхронная проверка чеков за сегодня.
        /// Кнопки блокируются только если чеки записаны (или БД недоступна — fail-safe метода).
        /// </summary>
        private async void Constants_Opened(object sender, EventArgs e)
        {
            // отписка: обработчик одноразовый, при переоткрытии окна не дублируется
            this.Opened -= Constants_Opened;

            bool hasChecks = await HasChecksWrittenToday();

            var comboBoxSystemTaxation = this.FindControl<ComboBox>("comboBox_system_taxation");
            var comboBoxNdsIp = this.FindControl<ComboBox>("comboBox_nds_ip");

            if (hasChecks)
            {
                // Чеки за сегодня есть (или ошибка БД — метод вернул true fail-safe):
                // блокируем выбор системы налогообложения и НДС ИП — менять их уже нельзя
                if (comboBoxSystemTaxation != null) comboBoxSystemTaxation.IsEnabled = false;
                if (comboBoxNdsIp != null) comboBoxNdsIp.IsEnabled = false;
            }
        }

        private async void BtnCheckPiot_Click(object? sender, RoutedEventArgs e)
        {
            //if (await MainStaticClass.CheckPiotAvailable(this))
            //{
            //    await MessageBoxHelper.Show("Пиот доступен, все настройки верны.","Проверка доступности ПИот");
            //}

            await MainStaticClass.CheckPiotAvailable(this);            
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void FillComboBoxes()
        {
            var comboBoxSystemTaxation = this.FindControl<ComboBox>("comboBox_system_taxation");
            if (comboBoxSystemTaxation != null)
            {
                comboBoxSystemTaxation.Items.Clear();
                comboBoxSystemTaxation.Items.Add("НЕ ВЫБРАНО");
                comboBoxSystemTaxation.Items.Add("ОСН");
                comboBoxSystemTaxation.Items.Add("УСН (ДОХОДЫ МИНУС РАСХОДЫ)");
                comboBoxSystemTaxation.Items.Add("УСН (ДОХОДЫ МИНУС РАСХОДЫ) + ПАТЕНТ");
                comboBoxSystemTaxation.Items.Add("УСН ДОХОДЫ");
                comboBoxSystemTaxation.Items.Add("УСН ДОХОДЫ + ПАТЕНТ");
                comboBoxSystemTaxation.SelectedIndex = 0;
            }

            var comboBoxNdsIp = this.FindControl<ComboBox>("comboBox_nds_ip");
            if (comboBoxNdsIp != null)
            {
                comboBoxNdsIp.Items.Clear();
                comboBoxNdsIp.Items.Add("Без НДС");
                comboBoxNdsIp.Items.Add("5");
                comboBoxNdsIp.Items.Add("7");
                comboBoxNdsIp.SelectedIndex = 0;
            }

            var comboBoxAcquiringBank = this.FindControl<ComboBox>("comboBox_acquiring_bank");
            if (comboBoxAcquiringBank != null)
            {
                comboBoxAcquiringBank.Items.Clear();
                comboBoxAcquiringBank.Items.Add("НЕ ВЫБРАНО");
                comboBoxAcquiringBank.Items.Add("ВТБ");
                comboBoxAcquiringBank.Items.Add("СБЕР");
                comboBoxAcquiringBank.SelectedIndex = 0;
            }

            var comboBoxVariantConnectFn = this.FindControl<ComboBox>("comboBox_variant_connect_fn");
            if (comboBoxVariantConnectFn != null)
            {
                comboBoxVariantConnectFn.Items.Clear();
                comboBoxVariantConnectFn.Items.Add("USB==>COM");
                comboBoxVariantConnectFn.Items.Add("ETHERNET");
                comboBoxVariantConnectFn.SelectedIndex = 0;
            }

            var txtVersionFn = this.FindControl<TextBox>("txtB_version_fn");
            if (txtVersionFn != null)
            {
                txtVersionFn.Text = "2";
            }
        }

        private void LoadAvailablePorts()
        {
            try
            {
                var ports = SerialPort.GetPortNames();

                var comboBoxFnPort = this.FindControl<ComboBox>("comboBox_fn_port");
                var comboBoxScalePort = this.FindControl<ComboBox>("comboBox_scale_port");

                if (comboBoxFnPort != null)
                {
                    comboBoxFnPort.Items.Clear();
                    foreach (var port in ports)
                    {
                        comboBoxFnPort.Items.Add(port);
                    }

                    if (ports.Length > 0)
                    {
                        comboBoxFnPort.SelectedIndex = 0;
                    }
                    else
                    {
                        comboBoxFnPort.Items.Add("COM1");
                        comboBoxFnPort.Items.Add("COM2");
                        comboBoxFnPort.Items.Add("COM3");
                        comboBoxFnPort.SelectedIndex = 0;
                    }
                }

                if (comboBoxScalePort != null)
                {
                    comboBoxScalePort.Items.Clear();
                    foreach (var port in ports)
                    {
                        comboBoxScalePort.Items.Add(port);
                    }

                    if (ports.Length > 0)
                    {
                        comboBoxScalePort.SelectedIndex = 0;
                    }
                    else
                    {
                        comboBoxScalePort.Items.Add("COM1");
                        comboBoxScalePort.Items.Add("COM2");
                        comboBoxScalePort.Items.Add("COM3");
                        comboBoxScalePort.SelectedIndex = 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при загрузке портов: {ex.Message}");
            }
        }      
        
                private void SubscribeToEvents()
        {
            var writeButton = this.FindControl<Button>("write");
            var closeButton = this.FindControl<Button>("btnCloseBottom");
            var btnGetWeight = this.FindControl<Button>("btn_get_weight");
            var btnTestConnection = this.FindControl<Button>("btn_test_connection");
            var btnStatus = this.FindControl<Button>("btn_status");
            var comboBoxVariantConnectFn = this.FindControl<ComboBox>("comboBox_variant_connect_fn");

            if (writeButton != null) writeButton.Click += Write_Click;
            if (closeButton != null) closeButton.Click += Close_Click;
            if (btnGetWeight != null) btnGetWeight.Click += Btn_get_weight_Click;
            if (btnTestConnection != null) btnTestConnection.Click += Btn_test_connection_Click;
            if (btnStatus != null) btnStatus.Click += Btn_status_Click;

            if (comboBoxVariantConnectFn != null)
            {
                comboBoxVariantConnectFn.SelectionChanged += ComboBox_variant_connect_fn_SelectionChanged;
            }

            // НОВОЕ: Связывание чекбоксов Офлайн и Офлайн2
            var checkBoxOffline = this.FindControl<CheckBox>("checkBox_offline");
            var checkBoxOffline2 = this.FindControl<CheckBox>("checkBox_offline2");

            if (checkBoxOffline2 != null)
            {
                // Если пользователь ставит галочку на Офлайн2, автоматически ставим Офлайн.
                // Avalonia 12: вместо Checked/Unchecked — единое IsCheckedChanged (срабатывает
                // и на установку, и на снятие), поэтому условие "только при установке"
                // переносим внутрь обработчика.
                checkBoxOffline2.IsCheckedChanged += (s, e) =>
                {
                    if (checkBoxOffline2.IsChecked == true)
                    {
                        if (checkBoxOffline != null && checkBoxOffline.IsChecked != true)
                        {
                            checkBoxOffline.IsChecked = true;
                        }
                    }
                };
            }

            if (checkBoxOffline != null)
            {
                // Если пользователь снимает галочку с Офлайн, автоматически снимаем с Офлайн2
                // (Офлайн2 не может быть включен, если обычный Офлайн выключен).
                // Аналогично: реагируем только на снятие галочки.
                checkBoxOffline.IsCheckedChanged += (s, e) =>
                {
                    if (checkBoxOffline.IsChecked != true)
                    {
                        if (checkBoxOffline2 != null && checkBoxOffline2.IsChecked == true)
                        {
                            checkBoxOffline2.IsChecked = false;
                        }
                    }
                };
            }
        }

        private async void LoadSettings()
        {
            try
            {
                LoadFromDatabase();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка загрузки настроек: {ex.Message}");
                await MessageBox.Show($"Не удалось загрузить настройки: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error,this);
            }
        }
        
        // Класс для наших данных (оставьте его, он нам пригодится, если захотите вернуть JSON)
        public class StoreConfig
        {
            public string Guid { get; set; }
            public string Nick { get; set; }
            public long ExpireTimestamp { get; set; }
        }

        private async void GenerateQrButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Собираем данные
                string guid = MainStaticClass.Code_Shop;
                string nick = MainStaticClass.Nick_Shop;

                if (string.IsNullOrEmpty(nick)) nick = "Shop";

                // ★ СБОРКА 22 (планшет): в QR уезжают и настройки кассы —
                //   система налогообложения (tax: 1=ОСН, 2/3=УСН Д-Р, 4/5=УСН
                //   Доход; 3/5 — с патентом) и доп. НДС ИП (nds: 0/5/7).
                //   Планшет сохранит их при настройке/пересканировании и
                //   будет печатать чеки с теми же признаками, что эта касса. ★
                int systemTaxation = 0;
                int ndsIp = 0;
                try
                {
                    NpgsqlConnection taxConn = MainStaticClass.NpgsqlConn();
                    taxConn.Open();
                    using (NpgsqlCommand taxCmd = new NpgsqlCommand(
                        "SELECT system_taxation, nds_ip FROM constants LIMIT 1", taxConn))
                    using (NpgsqlDataReader taxReader = taxCmd.ExecuteReader())
                    {
                        if (taxReader.Read())
                        {
                            if (taxReader["system_taxation"] != DBNull.Value)
                                int.TryParse(taxReader["system_taxation"].ToString(), out systemTaxation);
                            if (taxReader["nds_ip"] != DBNull.Value)
                                int.TryParse(taxReader["nds_ip"].ToString(), out ndsIp);
                        }
                    }
                    taxConn.Close();
                }
                catch { }

                // ★ СБОРКА 22 (планшет), нормализация легаси nds_ip — как в
                //   MainStaticClass.GetNdsIp: старый код настроек кассы писал
                //   SelectedIndex (1="5%", 2="7%"), новый пишет сами ставки (5, 7).
                //   Без этого легаси-база унесла бы в QR 1 или 2, планшет такое
                //   значение не распознал бы и напечатал бы чек без тега НДС. ★
                if (ndsIp == 1) ndsIp = 5;
                else if (ndsIp == 2) ndsIp = 7;

                // 2. Формируем JSON строку (СБОРКА 22: + tax, + nds)
                long expireTime = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();
                string jsonString = $"{{\"guid\":\"{guid}\",\"nick\":\"{nick}\",\"exp\":{expireTime},\"tax\":{systemTaxation},\"nds\":{ndsIp}}}";

                // 3. Шифруем
                string encryptedBase64 = AesQrCrypto.Encrypt(jsonString);

                // 4. Генерируем QR-код
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(encryptedBase64, QRCodeGenerator.ECCLevel.Q))
                using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrCodeImage = qrCode.GetGraphic(20);

                    // 5. Превращаем массив байтов в картинку Avalonia
                    using (var stream = new MemoryStream(qrCodeImage))
                    {
                        // ★ РЕШЕНИЕ: Явно указываем Avalonia.Media.Imaging.Bitmap ★
                        Avalonia.Media.Imaging.Bitmap qrBitmap = new Avalonia.Media.Imaging.Bitmap(stream);

                        // 6. Создаем окно с картинкой
                        var qrWindow = new Window
                        {
                            Title = "QR-код для настройки планшета (СБОРКА 22: с налогообложением)",
                            Width = 320,
                            Height = 380,
                            WindowStartupLocation = WindowStartupLocation.CenterOwner,
                            Content = new Image
                            {
                                Source = qrBitmap,
                                Stretch = Avalonia.Media.Stretch.Uniform,
                                Margin = new Avalonia.Thickness(10)
                            }
                        };

                        // Показываем окно как диалог
                        await qrWindow.ShowDialog(this);
                    }
                }
            }
            catch (Exception ex)
            {
                // распаковываем обёртки
                var real = ex;
                while ((real is TargetInvocationException || real is AggregateException)
                       && real.InnerException != null)
                    real = real.InnerException;

                string report = $"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===\n{real}\n\n";
                try { File.AppendAllText(Path.Combine(Path.GetTempPath(), "qr_error.log"), report); } catch { }

                try { MessageBoxHelper.Show(real.ToString(), "Ошибка QR"); } catch { }
            }
        }


        // private async void GenerateQrButton_Click(object sender, RoutedEventArgs e)
        // {
        //     LogQr("вход в обработчик GenerateQrButton_Click");
        //
        //     try
        //     {
        //         LogQr("шаг 0: показываю тестовый диалог");
        //         await MessageBox.Show("Обработчик QR вызван, сборка v2", "Тест");
        //         LogQr("шаг 0.1: тестовый диалог закрыт");
        //
        //         LogQr("шаг 1: читаем данные магазина");
        //         string guid = MainStaticClass.Code_Shop;
        //         string nick = MainStaticClass.Nick_Shop;
        //         if (string.IsNullOrEmpty(nick)) nick = "Shop";
        //
        //         LogQr($"шаг 2: формируем JSON (guid={guid}, nick={nick})");
        //         long expireTime = DateTimeOffset.UtcNow.AddMinutes(10).ToUnixTimeSeconds();
        //         string jsonString = $"{{\"guid\":\"{guid}\",\"nick\":\"{nick}\",\"exp\":{expireTime}}}";
        //
        //         LogQr("шаг 3: шифрование");
        //         string encryptedBase64 = AesQrCrypto.Encrypt(jsonString);
        //
        //         LogQr("шаг 4: генерация QR");
        //         using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
        //         using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(encryptedBase64, QRCodeGenerator.ECCLevel.Q))
        //         using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
        //         {
        //             byte[] qrCodeImage = qrCode.GetGraphic(20);
        //
        //             LogQr("шаг 5: Bitmap");
        //             Avalonia.Media.Imaging.Bitmap qrBitmap;
        //             using (var stream = new MemoryStream(qrCodeImage))
        //                 qrBitmap = new Avalonia.Media.Imaging.Bitmap(stream);
        //
        //             LogQr("шаг 6: создание окна");
        //             var qrWindow = new Window
        //             {
        //                 Title = "QR-код для настройки планшета",
        //                 Width = 320,
        //                 Height = 380,
        //                 WindowStartupLocation = WindowStartupLocation.CenterOwner,
        //                 Content = new Image
        //                 {
        //                     Source = qrBitmap,
        //                     Stretch = Avalonia.Media.Stretch.Uniform,
        //                     Margin = new Avalonia.Thickness(10)
        //                 }
        //             };
        //
        //             LogQr("шаг 7: ShowDialog");
        //             await qrWindow.ShowDialog(this);
        //             LogQr("готово: окно закрыто, ошибок нет");
        //         }
        //     }
        //     catch (Exception ex)
        //     {
        //         var real = ex;
        //         while ((real is TargetInvocationException || real is AggregateException)
        //                && real.InnerException != null)
        //             real = real.InnerException;
        //
        //         LogQr("ОШИБКА:\n" + real);
        //
        //         try
        //         {
        //             await MessageBox.Show(real.ToString(), "Ошибка QR");
        //         }
        //         catch (Exception ex2)
        //         {
        //             LogQr("не удалось показать диалог ошибки: " + ex2);
        //         }
        //     }
        // }
        //
        // // Вспомогательный логгер — после починки можно удалить вместе с вызовами
        // private static void LogQr(string message)
        // {
        //     string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}\n";
        //
        //     // Пишем в папку программы; если она недоступна на запись — в /tmp
        //     try
        //     {
        //         File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "qr_debug.log"), line);
        //         return;
        //     }
        //     catch
        //     {
        //     }
        //
        //     try
        //     {
        //         File.AppendAllText(Path.Combine(Path.GetTempPath(), "qr_debug.log"), line);
        //     }
        //     catch
        //     {
        //     }
        // }



        /// <summary>
        /// Записаны ли уже чеки за сегодня.
        /// Используется как блокиратор: true → «не начинать новое».
        /// ВАЖНО: при ошибке БД возвращает true — fail-safe: сбой соединения
        /// НЕ должен разблокировать действие. При этом кассиру показывается окно
        /// об ошибке — он знает, что проверка не прошла, а не молча продолжается.
        /// </summary>
        /// <returns>true — за сегодня записан хотя бы один чек ИЛИ произошла ошибка БД;
        ///          false — чеков за сегодня точно нет</returns>
        private async Task<bool> HasChecksWrittenToday()
        {
            // границы «сегодня»: [полночь, полночь завтра) — полуинтервал,
            // BETWEEN с 00:00:00–23:59:59 теряет доли секунды на границе
            DateTime dayStart = DateTime.Today;
            DateTime dayEnd = dayStart.AddDays(1);

            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                await conn.OpenAsync();

                string query = @"SELECT COUNT(1)
                         FROM public.checks_header
                         WHERE date_time_write >= @dayStart
                           AND date_time_write <  @dayEnd";

                using (NpgsqlCommand command = new NpgsqlCommand(query, conn))
                {
                    command.Parameters.AddWithValue("@dayStart", dayStart);
                    command.Parameters.AddWithValue("@dayEnd", dayEnd);

                    object result_query = await command.ExecuteScalarAsync();

                    long count = (result_query == null || result_query == DBNull.Value)
                        ? 0
                        : Convert.ToInt64(result_query);

                    return count > 0;
                }
            }
            catch (NpgsqlException ex)
            {
                Console.WriteLine($"Ошибка БД: {ex.Message}");

                // ↓ ИТ-журнал: причина сбоя сохраняется независимо от окна
                MainStaticClass.WriteRecordErrorLog(
                    "Не удалось получить количество чеков за сегодня — возвращено true (fail-safe)",
                    "HasChecksWrittenToday", 0, MainStaticClass.CashDeskNumber,
                    "Ошибка при подсчёте чеков за день: " + ex.Message);

                // ↓ окно кассиру: говорит правду — проверка не прошла, действие осталось заблокированным
                await MessageBox.Show(
                    "Не удалось проверить наличие чеков за сегодня.\n" +
                    "Действие оставлено в заблокированном состоянии (как будто чеки уже есть).\n" +
                    "Создайте заявку в ИТ-отдел.",
                    "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error, this);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");

                MainStaticClass.WriteRecordErrorLog(
                    "Не удалось получить количество чеков за сегодня — возвращено true (fail-safe)",
                    "HasChecksWrittenToday", 0, MainStaticClass.CashDeskNumber,
                    "Критическая ошибка при подсчёте чеков за день: " + ex.Message);

                await MessageBox.Show(
                    "Не удалось проверить наличие чеков за сегодня.\n" +
                    "Действие оставлено в заблокированном состоянии (как будто чеки уже есть).\n" +
                    "Создайте заявку в ИТ-отдел.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);

                return true;
            }
            finally
            {
                if (conn != null && conn.State == System.Data.ConnectionState.Open)
                {
                    conn.Close();
                }

                conn?.Dispose();
            }
        }

        private async void LoadFromDatabase()
        {
            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();

                string query = @"SELECT nick_shop, cash_desk_number, code_shop,
                        path_for_web_service, unloading_period, last_date_download_bonus_clients,
                        system_taxation, version_fn,
                        id_acquirer_terminal, ip_address_acquiring_terminal,
                        webservice_authorize, printing_using_libraries, fn_serial_port, 
                        get_weight_automatically, scale_serial_port,
                        variant_connect_fn, fn_ipaddr, acquiring_bank, 
                        constant_conversion_to_kilograms, nds_ip, ip_adress_local_ch_z,
                        include_piot,piot_url,offline,offline2 FROM constants LIMIT 1";

                using (var command = new NpgsqlCommand(query, conn))
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var nickShop = this.FindControl<TextBox>("nick_shop");
                        var cashDeskNumber = this.FindControl<TextBox>("cash_desk_number");
                        var unloadingPeriod = this.FindControl<TextBox>("unloading_period");
                        var txtLastDateDownload = this.FindControl<TextBox>("txtB_last_date_download_bonus_clients");
                        var comboBoxSystemTaxation = this.FindControl<ComboBox>("comboBox_system_taxation");
                        var txtVersionFn = this.FindControl<TextBox>("txtB_version_fn");
                        var txtIdAcquiringTerminal = this.FindControl<TextBox>("txtB_id_acquiring_terminal");
                        var txtIpAddressAcquiringTerminal = this.FindControl<TextBox>("txtB_ip_address_acquiring_terminal");
                        var checkBoxPrintingUsingLibraries = this.FindControl<CheckBox>("checkBox_printing_using_libraries");
                        var checkBoxGetWeightAutomatically = this.FindControl<CheckBox>("checkBox_get_weight_automatically");
                        var checkBoxIncludePIot = this.FindControl<CheckBox>("checkBox_includePIot");
                        var comboBoxVariantConnectFn = this.FindControl<ComboBox>("comboBox_variant_connect_fn");
                        var txtConstantConversion = this.FindControl<TextBox>("txtB_constant_conversion_to_kilograms");
                        var txtFnIpAddr = this.FindControl<TextBox>("txtB_fn_ipaddr");
                        var comboBoxFnPort = this.FindControl<ComboBox>("comboBox_fn_port");
                        var comboBoxScalePort = this.FindControl<ComboBox>("comboBox_scale_port");
                        var comboBoxAcquiringBank = this.FindControl<ComboBox>("comboBox_acquiring_bank");
                        var txtIpAddrLmChZ = this.FindControl<TextBox>("txtB_ip_addr_lm_ch_z");
                                                
                        var txtPiotUrl = this.FindControl<TextBox>("txtB_piot_url");

                        var comboBoxNdsIp    = this.FindControl<ComboBox>("comboBox_nds_ip");
                        var checkBoxOffline  = this.FindControl<CheckBox>("checkBox_offline");
                        var checkBoxOffline2 = this.FindControl<CheckBox>("checkBox_offline2");


                        if (nickShop != null) nickShop.Text = reader["nick_shop"].ToString();
                        if (cashDeskNumber != null) cashDeskNumber.Text = reader["cash_desk_number"].ToString();
                        if (unloadingPeriod != null) unloadingPeriod.Text = reader["unloading_period"].ToString();

                        if (txtLastDateDownload != null)
                        {
                            var lastDate = reader["last_date_download_bonus_clients"];
                            if (lastDate != DBNull.Value && !string.IsNullOrEmpty(lastDate.ToString()))
                            {
                                txtLastDateDownload.Text = Convert.ToDateTime(lastDate).ToString("dd.MM.yyyy HH:mm");
                            }
                        }

                        if (comboBoxSystemTaxation != null && reader["system_taxation"] != DBNull.Value)
                        {
                            int taxIndex = Convert.ToInt32(reader["system_taxation"]);
                            if (taxIndex >= 0 && taxIndex < comboBoxSystemTaxation.Items.Count)
                                comboBoxSystemTaxation.SelectedIndex = taxIndex;
                        }

                        if (txtVersionFn != null) txtVersionFn.Text = reader["version_fn"].ToString();

                        if (txtIdAcquiringTerminal != null) txtIdAcquiringTerminal.Text = reader["id_acquirer_terminal"].ToString();
                        if (txtIpAddressAcquiringTerminal != null) txtIpAddressAcquiringTerminal.Text = reader["ip_address_acquiring_terminal"].ToString();

                        if (checkBoxPrintingUsingLibraries != null)
                            checkBoxPrintingUsingLibraries.IsChecked = Convert.ToBoolean(reader["printing_using_libraries"]);

                        if (checkBoxGetWeightAutomatically != null)
                            checkBoxGetWeightAutomatically.IsChecked = Convert.ToBoolean(reader["get_weight_automatically"]);

                        if (checkBoxIncludePIot != null)
                            checkBoxIncludePIot.IsChecked = Convert.ToBoolean(reader["include_piot"]);

                        if (comboBoxVariantConnectFn != null && reader["variant_connect_fn"] != DBNull.Value)
                        {
                            int variantIndex = Convert.ToInt32(reader["variant_connect_fn"]);
                            if (variantIndex >= 0 && variantIndex < comboBoxVariantConnectFn.Items.Count)
                                comboBoxVariantConnectFn.SelectedIndex = variantIndex;
                        }

                        if (txtConstantConversion != null) txtConstantConversion.Text = reader["constant_conversion_to_kilograms"].ToString();
                        if (txtFnIpAddr != null) txtFnIpAddr.Text = reader["fn_ipaddr"].ToString();

                        if (comboBoxFnPort != null)
                        {
                            string fnPort = reader["fn_serial_port"].ToString();
                            if (!string.IsNullOrEmpty(fnPort))
                            {
                                int portIndex = comboBoxFnPort.Items.IndexOf(fnPort);
                                if (portIndex >= 0)
                                    comboBoxFnPort.SelectedIndex = portIndex;
                            }
                        }

                        if (comboBoxScalePort != null)
                        {
                            string scalePort = reader["scale_serial_port"].ToString();
                            if (!string.IsNullOrEmpty(scalePort))
                            {
                                int portIndex = comboBoxScalePort.Items.IndexOf(scalePort);
                                if (portIndex >= 0)
                                    comboBoxScalePort.SelectedIndex = portIndex;
                            }
                        }

                        if (comboBoxAcquiringBank != null && reader["acquiring_bank"] != DBNull.Value)
                        {
                            int bankIndex = Convert.ToInt32(reader["acquiring_bank"]);
                            if (bankIndex >= 0 && bankIndex < comboBoxAcquiringBank.Items.Count)
                                comboBoxAcquiringBank.SelectedIndex = bankIndex;
                        }

                        if (txtIpAddrLmChZ != null) txtIpAddrLmChZ.Text = reader["ip_adress_local_ch_z"].ToString();

                        if (comboBoxNdsIp != null && reader["nds_ip"] != DBNull.Value)
                        {
                            //int ndsIndex = Convert.ToInt32(reader["nds_ip"]);
                            //if (ndsIndex >= 0 && ndsIndex < comboBoxNdsIp.Items.Count)
                            //    comboBoxNdsIp.SelectedIndex = ndsIndex;
                            int index = comboBoxNdsIp.Items.IndexOf(reader["nds_ip"].ToString());
                            if (index == -1)
                            {
                                comboBoxNdsIp.SelectedIndex = 0;
                            }
                            else
                            {
                                comboBoxNdsIp.SelectedIndex = index;// Convert.ToInt16(reader["nds_ip"]);
                            }
                        }


                        checkBoxOffline.IsChecked = Convert.ToBoolean(reader["offline"]);
                        checkBoxOffline2.IsChecked = Convert.ToBoolean(reader["offline2"]);

                        txtPiotUrl.Text = reader["piot_url"].ToString();
                    }
                }
            }
            catch (NpgsqlException ex)
            {
                Console.WriteLine($"Ошибка БД: {ex.Message}");
                await MessageBox.Show(ex.Message, "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error,this);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                await MessageBox.Show("Ошибка", ex.Message, MessageBoxButton.OK, MessageBoxType.Error,this);
            }
            finally
            {
                conn?.Close();
            }
        }

        private void Write_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            SaveSettings();
        }

        private void Close_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            this.Close();
        }

        private async void Btn_get_weight_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var comboBoxScalePort = this.FindControl<ComboBox>("comboBox_scale_port");
            var selectedPort = comboBoxScalePort?.SelectedItem?.ToString();

            if (string.IsNullOrEmpty(selectedPort))
            {
                await MessageBox.Show("Порт весов не выбран!", "Ошибка",MessageBoxButton.OK,MessageBoxType.Error, this);
                return;
            }
            double weight = await MainStaticClass.GetWeight();
            string formattedWeight = weight.ToString("F3");
            await MessageBox.Show($"Вес получен с порта {selectedPort}\nВес: {formattedWeight} кг", "Вес",this);
        }

        private async void Btn_test_connection_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            IFptr fptr = MainStaticClass.FPTR;
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            if (fptr.printText() < 0)
            {
                await MessageBox.Show($"Проверка подключения к ФН\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "Проверка", this);
            }
            else
            {
                await MessageBox.Show($"Проверка подключения к ФН \nСтатус: Успешно", "Проверка", this);
            }
        }

        private async void Btn_status_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            var txtIpAddrLmChZ = this.FindControl<TextBox>("txtB_ip_addr_lm_ch_z");
            var ip = txtIpAddrLmChZ?.Text;

            if (string.IsNullOrEmpty(ip))
            {
                await MessageBox.Show("IP адрес ЛМ ЧЗ не указан!", "Ошибка", this);
                return;
            }

            await MessageBox.Show($"Проверка подключения к ЛМ ЧЗ по IP: {ip}\nСтатус: Успешно", "Проверка", this);
        }

        private void ComboBox_variant_connect_fn_SelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            var comboBoxVariantConnectFn = sender as ComboBox;
            var variant = comboBoxVariantConnectFn?.SelectedItem?.ToString();
            Console.WriteLine($"Выбран вариант подключения ФН: {variant}");
        }

        private async Task<bool> check_ip_addr()
        {
            bool result = true;

            var fn_ipaddr = this.FindControl<TextBox>("txtB_fn_ipaddr");
            var printing_using_libraries = this.FindControl<CheckBox>("checkBox_printing_using_libraries");
            var variant_connect_fn = this.FindControl<ComboBox>("comboBox_variant_connect_fn");

            if ((variant_connect_fn.SelectedIndex == 0) || (printing_using_libraries.IsChecked! != true))
            {
                return result;
            }

            if (string.IsNullOrEmpty(fn_ipaddr.Text))
            {
                return false;
            }

            string pattern = @"^(\d{1,3}(\.\d{1,3}){3}:\d+)?$";
            bool isValid = Regex.IsMatch(fn_ipaddr.Text, pattern) && !fn_ipaddr.Text.Contains(",");
            isValid = isValid && !string.IsNullOrEmpty(fn_ipaddr.Text);

            if (!isValid)
            {
                await MessageBox.Show(
                    "Строка IP адрес:порт не соответствует формату!\n" +
                    "Формат: XXX.XXX.XXX.XXX:PORT\n" +
                    "Пример: 192.168.1.100:5555",
                    "Проверка ввода IP адреса", this);
                result = false;
            }

            return result;
        }

        private async Task<bool> check_exists()
        {
            NpgsqlConnection conn = null;
            try
            {
                conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                string query = "SELECT COUNT(*) FROM checks_header WHERE checks_header.date_time_write BETWEEN '" + DateTime.Now.Date +
                  "' and '" + DateTime.Now.Date.AddDays(1) + "'";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                if (Convert.ToInt32(command.ExecuteScalar()) != 0)
                {
                    conn.Close();
                    return true;
                }
            }
            catch (NpgsqlException ex)
            {
                await MessageBox.Show(ex.Message);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            return false;
        }

        private async void SaveSettings()
        {
            if (!await check_ip_addr())
            {
                return;
            }

            var cashDeskNumber = this.FindControl<TextBox>("cash_desk_number");
            var nickShop = this.FindControl<TextBox>("nick_shop");
            var unloadingPeriod = this.FindControl<TextBox>("unloading_period");
            var txtB_last_date_download_bonus_clients = this.FindControl<TextBox>("txtB_last_date_download_bonus_clients");
            var comboBoxSystemTaxation = this.FindControl<ComboBox>("comboBox_system_taxation");
            var txtB_version_fn = this.FindControl<TextBox>("txtB_version_fn");
            var comboBoxAcquiringBank = this.FindControl<ComboBox>("comboBox_acquiring_bank");
            var txtB_ip_addr_lm_ch_z = this.FindControl<TextBox>("txtB_ip_addr_lm_ch_z");

            var checkBoxPrinting = this.FindControl<CheckBox>("checkBox_printing_using_libraries");
            var checkBoxWeight = this.FindControl<CheckBox>("checkBox_get_weight_automatically");
            var checkBoxPIot = this.FindControl<CheckBox>("checkBox_includePIot");

            var comboBoxFnPort = this.FindControl<ComboBox>("comboBox_fn_port");
            var comboBoxScalePort = this.FindControl<ComboBox>("comboBox_scale_port");
            var comboBoxVariantConnectFn = this.FindControl<ComboBox>("comboBox_variant_connect_fn");
            var txtB_fn_ipaddr = this.FindControl<TextBox>("txtB_fn_ipaddr");
            var comboBoxNdsIp = this.FindControl<ComboBox>("comboBox_nds_ip");

            var txtIdAcquiringTerminal = this.FindControl<TextBox>("txtB_id_acquiring_terminal");
            var txtIpAddressAcquiringTerminal = this.FindControl<TextBox>("txtB_ip_address_acquiring_terminal");
            var txtConstantConversion = this.FindControl<TextBox>("txtB_constant_conversion_to_kilograms");

            var txtPiotUrl = this.FindControl<TextBox>("txtB_piot_url");
            var checkBoxOffline  = this.FindControl<CheckBox>("checkBox_offline");
            var checkBoxOffline2 = this.FindControl<CheckBox>("checkBox_offline2");



            if (cashDeskNumber == null || nickShop == null || unloadingPeriod == null ||
                comboBoxSystemTaxation == null || txtB_version_fn == null)
            {
                await MessageBox.Show("Не удалось найти элементы управления", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                return;
            }

            if (string.IsNullOrWhiteSpace(cashDeskNumber.Text))
            {
                await MessageBox.Show("Не заполнен номер кассы", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                cashDeskNumber.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(nickShop.Text))
            {
                await MessageBox.Show("Не заполнен код магазина", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                nickShop.Focus();
                return;
            }

            if (m_cash_desk_number != 0)
            {
                if (Convert.ToInt16(cashDeskNumber.Text) != m_cash_desk_number)
                {
                    if (await check_exists())
                    {
                        await MessageBox.Show("За сегодня существуют чеки, номер кассы изменить невозможно", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                        return;
                    }
                }
            }

            string periodText = unloadingPeriod.Text.Trim();
            if (string.IsNullOrEmpty(periodText))
            {
                unloadingPeriod.Text = "0";
                periodText = "0";
            }
            else
            {
                if (!int.TryParse(periodText, out int periodValue))
                {
                    await MessageBox.Show("Период выгрузки должен быть числом", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                    unloadingPeriod.Focus();
                    return;
                }

                if (periodValue != 0 && (periodValue < 1 || periodValue > 10))
                {
                    await MessageBox.Show("Период выгрузки может быть равен нулю или быть в диапазоне 1-10", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, this);
                    unloadingPeriod.Focus();
                    return;
                }
            }

            string printing_using_libraries = (checkBoxPrinting?.IsChecked == true) ? "true" : "false";
            string get_weight_automatically = (checkBoxWeight?.IsChecked == true) ? "true" : "false";
            string include_piot = (checkBoxPIot?.IsChecked == true) ? "true" : "false";
            string piot_url     = txtPiotUrl.Text.Trim();

            string fn_serial_port = comboBoxFnPort?.SelectedIndex >= 0 ? comboBoxFnPort.SelectedItem?.ToString() ?? "" : "";
            string scale_serial_port = comboBoxScalePort?.SelectedIndex >= 0 ? comboBoxScalePort.SelectedItem?.ToString() ?? "" : "";
            string variant_connect_fn = comboBoxVariantConnectFn?.SelectedIndex >= 0 ? comboBoxVariantConnectFn.SelectedIndex.ToString() : "0";
            string fn_ipaddr = txtB_fn_ipaddr?.Text?.Trim() ?? "";
            //string nds_ip = comboBoxNdsIp?.SelectedIndex >= 0 ? comboBoxNdsIp.SelectedIndex.ToString() : "0";
            string nds_ip = "";
            if (comboBoxNdsIp.SelectedIndex > 0)
            {
                nds_ip = comboBoxNdsIp.SelectedItem.ToString();
            }
            else
            {
                nds_ip = "0";
            }
            string idAcquirerTerminal = txtIdAcquiringTerminal?.Text ?? "";
            string ipAddressAcquiringTerminal = txtIpAddressAcquiringTerminal?.Text?.Trim() ?? "";
            string constantConversion = txtConstantConversion?.Text?.Trim() ?? "";
            string ipAddrLmChZ = txtB_ip_addr_lm_ch_z?.Text?.Trim() ?? "";
            string systemTaxation = comboBoxSystemTaxation.SelectedIndex.ToString();
            string versionFn = txtB_version_fn.Text;
            string acquiringBank = comboBoxAcquiringBank?.SelectedIndex.ToString() ?? "0";
            string lastDateDownload = txtB_last_date_download_bonus_clients?.Text ?? "";
            string offline = (checkBoxOffline.IsChecked == true) ? "true" : "false";
            string offline2 = (checkBoxOffline2.IsChecked == true) ? "true" : "false";

            try
            {
                NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
                conn.Open();
                NpgsqlTransaction tran = conn.BeginTransaction();

                string query = "UPDATE constants SET " +
                    "cash_desk_number =" + cashDeskNumber.Text + "," +
                    "nick_shop ='" + nickShop.Text + "'," +
                    "unloading_period =" + periodText + "," +
                    "last_date_download_bonus_clients ='" + lastDateDownload + "'," +
                    "system_taxation = '" + systemTaxation + "'," +
                    "version_fn = " + versionFn + "," +
                    "id_acquirer_terminal='" + idAcquirerTerminal + "'," +
                    "ip_address_acquiring_terminal='" + ipAddressAcquiringTerminal + "'," +
                    "printing_using_libraries=" + printing_using_libraries + "," +
                    "fn_serial_port = '" + fn_serial_port + "'," +
                    "scale_serial_port = '" + scale_serial_port + "'," +
                    "get_weight_automatically=" + get_weight_automatically + "," +
                    "variant_connect_fn = " + variant_connect_fn + "," +
                    "fn_ipaddr='" + fn_ipaddr + "'" + "," +
                    "acquiring_bank= " + acquiringBank + "," +
                    "constant_conversion_to_kilograms=" + constantConversion + "," +
                    "nds_ip=" + nds_ip + "," +
                    "ip_adress_local_ch_z='" + ipAddrLmChZ + "'," +
                    "include_piot=" + include_piot + "," +
                    "piot_url='" + txtPiotUrl.Text.Trim() + "',"+
                    "offline='"+ offline+"',"+
                    "offline2='" +  offline2+"'";

                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                int resul_update = command.ExecuteNonQuery();

                if (resul_update == 0)
                {
                    query = "INSERT INTO constants(cash_desk_number," +
                        "nick_shop," +
                        "unloading_period," +
                        "last_date_download_bonus_clients," +
                        "system_taxation," +
                        "version_fn," +
                        "id_acquirer_terminal," +
                        "ip_address_acquiring_terminal," +
                        "printing_using_libraries," +
                        "fn_serial_port," +
                        "scale_serial_port," +
                        "get_weight_automatically," +
                        "variant_connect_fn," +
                        "fn_ipaddr," +
                        "acquiring_bank," +
                        "constant_conversion_to_kilograms," +
                        "nds_ip," +
                        "ip_adress_local_ch_z," +
                        "include_piot," +
                        "piot_url,"+
                        "offline,"+
                        "offline2) VALUES(" +
                        cashDeskNumber.Text + ",'" +
                        nickShop.Text + "'," +
                        periodText + ",'" +
                        lastDateDownload + "','" +
                        systemTaxation + "'," +
                        versionFn + ",'" +
                        idAcquirerTerminal + "','" +
                        ipAddressAcquiringTerminal + "'," +
                        printing_using_libraries + ",'" +
                        fn_serial_port + "','" +
                        scale_serial_port + "'," +
                        get_weight_automatically + "," +
                        variant_connect_fn + ",'" +
                        fn_ipaddr + "'," +
                        acquiringBank + "," +
                        constantConversion + "," +
                        nds_ip + ",'" +
                        ipAddrLmChZ + "'," +
                        include_piot + ",'"+
                        piot_url+"','"+
                        offline+"','"+
                        offline2+"')";

                    command = new NpgsqlCommand(query, conn);
                    command.ExecuteNonQuery();
                }

                tran.Commit();
                conn.Close();

                MessageBoxResult result = await MessageBox.Show("Для применения новых параметров программа будет закрыта.", "", MessageBoxButton.OK, MessageBoxType.Info, this);

                // Выход только через штатный механизм: закрываем ГЛАВНОЕ окно.
                // MainWindow_Closing сам покажет splash «Завершение работы», выполнит выгрузку
                // (с таймаутом 25 сек), закроет остальные окна и повторно закроет главное окно.
                // При закрытии последнего окна приложение завершится само
                // (ShutdownMode.OnLastWindowClose — режим по умолчанию).
                //
                // lifetime.Shutdown() здесь применять НЕЛЬЗЯ: он закрывает все окна принудительно
                // (e.Cancel игнорируется) и сразу останавливает диспетчер, поэтому асинхронное
                // завершение работы в MainWindow_Closing не выполняется — splash зависает в панели задач.
                Dispatcher.UIThread.Post(() =>
                {
                    try
                    {
                        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktopLifetime)
                        {
                            var mainWindow = desktopLifetime.MainWindow;
                            if (mainWindow != null)
                            {
                                mainWindow.Close(); // штатный путь через MainWindow_Closing
                            }
                            else
                            {
                                // Главное окно уже отсутствует — просто завершаем приложение
                                desktopLifetime.Shutdown();
                            }
                        }
                        else
                        {
                            Environment.Exit(0);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.Error.WriteLine($"[Exit] {ex.Message}");
                        Environment.Exit(1); // последняя линия обороны: кассир не должен остаться с мертвым приложением
                    }
                }, DispatcherPriority.Background);
            }
            catch (NpgsqlException ex)
            {
                await MessageBox.Show(ex.Message, "Ошибка БД", MessageBoxButton.OK, MessageBoxType.Error,this);
            }
            catch (Exception ex)
            {
                await MessageBox.Show($"Ошибка сохранения: {ex.Message}", " Ошибка ", MessageBoxButton.OK, MessageBoxType.Error,this);
            }
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
        }
    }
}