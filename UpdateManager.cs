using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Cash8Avalon
{
    public static class UpdateManager
    {
        public static string UpdateFolderPath => Path.Combine(AppContext.BaseDirectory, "Update");
        public static string NewDllInUpdatePath => Path.Combine(AppContext.BaseDirectory, "Update", "Cash8Avalon.dll");
        public static string VersionFilePath => Path.Combine(AppContext.BaseDirectory, "Update", "version.txt");
        public static string ApplyAttemptMarkerPath => Path.Combine(AppContext.BaseDirectory, "Update", "apply_attempt.txt");

        /// <summary>
        /// Возвращает версию скачанного файла обновления.
        /// Пустая строка — если version.txt нет ИЛИ сам DLL отсутствует/пуст (защита от фантомного кэша).
        /// </summary>
        public static string GetDownloadedVersion()
        {
            try
            {
                var dll = new FileInfo(NewDllInUpdatePath);
                if (!dll.Exists || dll.Length == 0)
                    return string.Empty; // version.txt без DLL — кэшу верить нельзя

                if (File.Exists(VersionFilePath))
                    return File.ReadAllText(VersionFilePath).Trim();
            }
            catch { }
            return string.Empty;
        }

        /// <summary>Удаляет кэш обновления целиком: DLL, version.txt и маркер попытки применения.</summary>
        public static void ClearCachedUpdate()
        {
            try { if (File.Exists(NewDllInUpdatePath)) File.Delete(NewDllInUpdatePath); } catch { }
            try { if (File.Exists(VersionFilePath)) File.Delete(VersionFilePath); } catch { }
            try { if (File.Exists(ApplyAttemptMarkerPath)) File.Delete(ApplyAttemptMarkerPath); } catch { }
        }

        /// <summary>Запоминает, что ради этой версии мы уже закрывали приложение для применения обновления.</summary>
        public static void MarkApplyAttempt(string version)
        {
            try { File.WriteAllText(ApplyAttemptMarkerPath, version); } catch { }
        }

        /// <summary>true — если мы уже закрывали приложение ради ЭТОЙ версии, а она всё ещё не применилась.</summary>
        public static bool IsApplyAttemptedFor(string version)
        {
            try
            {
                return File.Exists(ApplyAttemptMarkerPath) &&
                       File.ReadAllText(ApplyAttemptMarkerPath).Trim() == version;
            }
            catch { return false; }
        }

        /// <summary>Снимает маркер попытки (вызывается, когда обновление реально применилось).</summary>
        public static void ClearApplyAttempt()
        {
            try { if (File.Exists(ApplyAttemptMarkerPath)) File.Delete(ApplyAttemptMarkerPath); } catch { }
        }

        /// <summary>
        /// Скачивает и сохраняет обновление.
        /// </summary>
        /// <param name="progress">Для отчета о статусе (можно передать null для фонового режима)</param>
        /// <param name="cancellationToken">Токен отмены</param>
        /// <returns>True - скачано новое или уже скачано и ожидает перезапуска; False - ошибки/нет обновления</returns>
        public static async Task<bool> DownloadAndSaveUpdateAsync(IProgress<string>? progress = null, CancellationToken cancellationToken = default)
        {
            try
            {
                progress?.Report("Проверка веб-сервиса...");
                if (!MainStaticClass.service_is_worker())
                {
                    progress?.Report("Веб-сервис недоступен");
                    return false;
                }

                var ds = MainStaticClass.get_ds();
                ds.Timeout = 100000;

                string nick_shop = MainStaticClass.Nick_Shop.Trim();
                if (string.IsNullOrEmpty(nick_shop)) { progress?.Report("Не указан ник магазина"); return false; }

                string code_shop = MainStaticClass.Code_Shop.Trim();
                if (string.IsNullOrEmpty(code_shop)) { progress?.Report("Не указан код магазина"); return false; }

                string count_day = CryptorEngine.get_count_day();
                string key = nick_shop + count_day + code_shop;
                string local_version = MainStaticClass.version();

                // Версия уже скачанного файла (если есть). Фантомный кэш (version.txt без DLL) отсекается внутри
                string cached_version = GetDownloadedVersion();

                // Если в папке Update уже есть файл — отправляем серверу ЕГО версию,
                // чтобы сервер понял, что эта версия у нас уже есть, и не прислал файл повторно
                string version_to_send = !string.IsNullOrEmpty(cached_version) ? cached_version : local_version;
                string data = code_shop + "|" + version_to_send + "|" + code_shop;

                string encrypted_data = CryptorEngine.Encrypt(data, true, key);

                progress?.Report("Запрос файла обновления с сервера...");
                string encrypted_response = await Task.Run(() =>
                    ds.GetUpdateProgramAvalon(nick_shop, encrypted_data, MainStaticClass.GetWorkSchema.ToString()),
                    cancellationToken
                );

                if (string.IsNullOrEmpty(encrypted_response)) { progress?.Report("Пустой ответ от сервера"); return false; }

                string decrypted_response = CryptorEngine.Decrypt(encrypted_response, true, key);
                string[] parts = decrypted_response.Split('|', 2);

                if (parts.Length < 2) { progress?.Report("Ошибка формата ответа от сервера"); return false; }

                string server_version = parts[0];
                string base64_file = parts[1];

                if (!long.TryParse(local_version, out var local_ver) || !long.TryParse(server_version, out var server_ver))
                {
                    progress?.Report("Неверный формат версии");
                    MainStaticClass.WriteRecordErrorLog(
                        $"Неверный формат версии: local={local_version}, server={server_version}",
                        "UpdateManager.DownloadAndSaveUpdateAsync", 0, MainStaticClass.CashDeskNumber, "Update.VersionFormat");
                    return false;
                }

                // Эта версия уже скачана и ждёт перезапуска — повторно не качаем
                if (!string.IsNullOrEmpty(cached_version) && long.TryParse(cached_version, out var cached_ver))
                {
                    if (server_ver <= cached_ver)
                    {
                        var dll = new FileInfo(NewDllInUpdatePath);
                        if (dll.Exists && dll.Length > 0)
                        {
                            progress?.Report("Эта версия уже скачана и ожидает перезапуска.");
                            return true;
                        }

                        // version.txt был, а DLL нет — фантомный кэш, сбрасываем и качаем заново
                        ClearCachedUpdate();
                        progress?.Report("Файл обновления не найден, повторная загрузка...");
                    }
                }

                if (server_ver <= local_ver)
                {
                    // Локальная версия догнала серверную — обновление применилось, снимаем маркер попытки
                    ClearApplyAttempt();
                    progress?.Report("Уже установлена последняя версия");
                    return false;
                }

                byte[] file_bytes;
                try
                {
                    file_bytes = Convert.FromBase64String(base64_file);
                }
                catch (FormatException)
                {
                    progress?.Report("Повреждённые данные обновления");
                    MainStaticClass.WriteRecordErrorLog(
                        "Повреждённые данные обновления (ошибка base64)",
                        "UpdateManager.DownloadAndSaveUpdateAsync", 0, MainStaticClass.CashDeskNumber, "Update.Base64");
                    return false;
                }

                if (file_bytes.Length < 1024) { progress?.Report("Файл обновления слишком мал"); return false; }

                progress?.Report("Сохранение файла...");
                bool save_success = await SaveUpdateToFolderAsync(file_bytes, server_version, cancellationToken);
                if (!save_success) { progress?.Report("Не удалось сохранить обновление"); return false; }

                progress?.Report("Обновление успешно загружено.");
                return true;
            }
            catch (OperationCanceledException)
            {
                Debug.WriteLine("[UpdateManager] Operation canceled");
                progress?.Report("Операция отменена");
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UpdateManager] Error: {ex}");
                progress?.Report($"Ошибка: {ex.Message}");
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Update.Download");
                return false;
            }
        }

        /// <summary>
        /// Атомарное сохранение: пишем во временное имя (.part), валидируем,
        /// и только потом даём файлу боевое имя, которое видит стартовый скрипт.
        /// </summary>
        private static async Task<bool> SaveUpdateToFolderAsync(byte[] file_bytes, string server_version, CancellationToken cancellationToken)
        {
            string partPath = NewDllInUpdatePath + ".part";
            try
            {
                Directory.CreateDirectory(UpdateFolderPath);

                // Очистка старых файлов (в т.ч. мусорных .part и маркера прошлой попытки применения)
                try
                {
                    foreach (var file in Directory.GetFiles(UpdateFolderPath))
                        File.Delete(file);
                }
                catch { /* игнорируем ошибки удаления старых файлов */ }

                // 1. Пишем во временное имя: обрыв загрузки не оставит "полудолл" с боевым именем
                await File.WriteAllBytesAsync(partPath, file_bytes, cancellationToken);

                // 2. Валидируем содержимое ДО того, как файл получит боевое имя
                System.Reflection.AssemblyName.GetAssemblyName(partPath);

                // 3. Версию сохраняем ДО rename
                await File.WriteAllTextAsync(VersionFilePath, server_version, cancellationToken);

                // 4. Только теперь атомарно получаем боевое имя
                if (File.Exists(NewDllInUpdatePath))
                    File.Delete(NewDllInUpdatePath);
                File.Move(partPath, NewDllInUpdatePath);

                return new FileInfo(NewDllInUpdatePath).Length == file_bytes.Length;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UpdateManager] Save error: {ex.Message}");
                try { File.Delete(partPath); } catch { }
                MainStaticClass.WriteRecordErrorLog(ex, 0, MainStaticClass.CashDeskNumber, "Update.Save");
                return false;
            }
        }

        /// <summary>
        /// Закрывает приложение (для применения обновления)
        /// </summary>
        public static async Task RestartApplicationAsync()
        {
            await Task.Delay(300);
            try
            {
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    desktop.Shutdown();
                else
                    Environment.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[UpdateManager] Restart error: {ex.Message}");
                Environment.Exit(0);
            }
        }
    }
}