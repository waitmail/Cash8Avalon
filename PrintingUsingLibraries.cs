//using Atol.Drivers10.Fptr;
//using Avalonia.Controls;
//using Avalonia.Threading;
//using Cash8Avalon;
//using Npgsql;
//using System;
//using System.Collections.Generic;
//using System.ComponentModel.DataAnnotations;
//using System.Data;
//using System.Drawing;
//using System.IO;
//using System.Linq;
//using System.Threading.Tasks;
//using static Cash8Avalon.Cash_check;
//using static Cash8Avalon.LoadDataWebService;



////using System.Windows.Forms;
//using AtolConstants = Atol.Drivers10.Fptr.Constants;


//namespace Cash8Avalon
//{
//    class PrintingUsingLibraries
//    {
//        private static readonly HashSet<string> _currentlyPrintingDocs = new HashSet<string>();

//        public void print_last_document()
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_LAST_DOCUMENT);
//            fptr.report();
//            //if (MainStaticClass.GetVariantConnectFN == 1)
//            //{
//            //    fptr.close();
//            //}
//        }

//        public string get_version()
//        {
//            string result = "";
//            IFptr fptr = MainStaticClass.FPTR;
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            result = fptr.version();
//            return result;
//        }

//        public async Task<bool> validate_date_time_with_fn(int minutes, Window owner)
//        {
//            bool result = true;
//            IFptr fptr = MainStaticClass.FPTR;

//            // "Магическое число" - максимальный порог, при котором мы еще доверяем компьютеру
//            // и разрешаем автокорректировку. Если расхождение больше (например, села батарейка
//            // на материнской плате и комп думает, что 2010 год) - время в ФР НЕ трогаем!
//            const double MAX_ALLOWED_AUTOCORRECT_MINUTES = 15.0;

//            // 1. Безопасное подключение
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//                if (fptr.errorCode() != 0)
//                {
//                    if (owner != null)
//                        await MessageBoxHelper.Show("Не удалось подключиться к ФР:\r\n" + fptr.errorDescription(),
//                            "Ошибка связи с ФР", owner);
//                    return false;
//                }
//            }

//            // 2. Получение времени из ФР
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_DATE_TIME);
//            fptr.queryData();

//            if (fptr.errorCode() != 0)
//            {
//                if (owner != null)
//                    await MessageBoxHelper.Show(
//                        "При проверке даты и времени в ФН произошла ошибка\r\n" + fptr.errorDescription(),
//                        "Проверка даты и времени в фн", owner);
//                return false;
//            }

//            DateTime dateTime = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_DATE_TIME);

//            // ВАЖНО: Используем TotalMinutes, чтобы учитывались и часы, и годы!
//            double minutes_fr = Math.Abs((dateTime - DateTime.Now).TotalMinutes);

//            // 3. Если расхождение СЛИШКОМ БОЛЬШОЕ (больше 15 минут / часов / лет)
//            if (minutes_fr > MAX_ALLOWED_AUTOCORRECT_MINUTES)
//            {
//                MainStaticClass.write_event_in_log(
//                    $"КРИТИЧЕСКОЕ расхождение времени ФР и ПК: {minutes_fr:F1} мин. Автокоррекция ОТМЕНЕНА (вероятно сбой времени на ПК)!",
//                    "ФР", "0");

//                if (owner != null)
//                {
//                    await MessageBoxHelper.Show(
//                        $"У ВАС ОТЛИЧАЕТСЯ ВРЕМЯ МЕЖДУ КОМПЬЮТЕРОМ И ФИСКАЛЬНЫМ РЕГИСТРАТОРОМ НА {minutes_fr:F1} МИНУТ(Ы)!\r\n" +
//                        "ВРЕМЯ АВТОМАТИЧЕСКИ НЕ ИСПРАВЛЕНО (возможно, сбилось время на компьютере).\r\n" +
//                        "ОБЯЗАТЕЛЬНО ОБРАТИТЕСЬ В ИТ-ОТДЕЛ.\r\n\r\n" +
//                        "После отправки заявки вы можете продолжить работу в обычном режиме.",
//                        "ВНИМАНИЕ! Расхождение времени", owner);
//                }

//                return result; // Разрешаем работать, но время в ФР не трогали
//            }

//            // 4. Если расхождение НЕБОЛЬШОЕ (от параметра minutes до 15 минут)
//            if (minutes_fr > minutes)
//            {
//                // Проверяем состояние смены
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHIFT_STATE);
//                fptr.queryData();

//                if (fptr.errorCode() != 0)
//                {
//                    if (owner != null)
//                        await MessageBoxHelper.Show(
//                            "Не удалось получить состояние смены ФР:\r\n" + fptr.errorDescription(), "Ошибка ФР",
//                            owner);
//                    return false;
//                }

//                uint shiftState = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_SHIFT_STATE);

//                // 4.1. Смена ЗАКРЫТА — Автоматическая корректировка
//                if (shiftState == AtolConstants.LIBFPTR_SS_CLOSED)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATE_TIME, DateTime.Now);
//                    fptr.writeDateTime();

//                    if (fptr.errorCode() == 0)
//                    {
//                        MainStaticClass.write_event_in_log(
//                            $"Время на ФР автоматически скорректировано. Рассинхрон был: {minutes_fr:F1} мин.", "ФР",
//                            "0");
//                        return result;
//                    }
//                    else
//                    {
//                        MainStaticClass.write_event_in_log(
//                            $"ОШИБКА автокорректировки времени ФР: {fptr.errorDescription()}", "ФР ОШИБКА", "0");
//                        if (owner != null)
//                            await MessageBoxHelper.Show(
//                                "Не удалось автоматически скорректировать время на ФР:\r\n" + fptr.errorDescription(),
//                                "Ошибка ФР", owner);
//                        return false;
//                    }
//                }
//                // 4.2. Смена ОТКРЫТА — Предупреждение кассира
//                else
//                {
//                    MainStaticClass.write_event_in_log(
//                        $"Расхождение времени ФР и ПК: {minutes_fr:F1} мин. Смена открыта, автокоррекция невозможна.",
//                        "ФР", "0");

//                    if (owner != null)
//                    {
//                        await MessageBoxHelper.Show(
//                            $"Время в ФР отличается на {minutes_fr:F1} минут.\r\n\r\n" +
//                            "Закройте смену, перезайдите в кассовую программу и, если необходимо, снова откройте смену.\r\n\r\n" +
//                            "(Время скорректируется автоматически при закрытой смене)",
//                            "Расхождение времени ФР", owner);
//                    }

//                    return result;
//                }
//            }

//            // 5. Если расхождение МЕНЕЕ параметра minutes - всё в порядке, ничего не делаем
//            return result;
//        }

//        public DateTime[] getLicenseStatus(Window owner)
//        {
//            try
//            {
//                IFptr fptr = MainStaticClass.FPTR;
//                if (fptr == null)
//                    return new DateTime[] { DateTime.MinValue, DateTime.MinValue };

//                if (!fptr.isOpened())
//                    fptr.open();

//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_LICENSE_ACTIVATED);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_LICENSE_NUMBER, 17);
//                fptr.queryData();

//                bool entered = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_LICENSE_ENTERED);
//                DateTime dateFrom = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_LICENSE_VALID_FROM);
//                DateTime dateUntil = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_LICENSE_VALID_UNTIL);

//                if (!entered)
//                {
//                    dateFrom = DateTime.MinValue;
//                    dateUntil = DateTime.MinValue;
//                }

//                return new DateTime[] { dateFrom, dateUntil };
//            }
//            catch (Exception ex)
//            {
//                // Логирование ошибки (например, с использованием NLog или другого логгера)
//                // Log.Error(ex, "Ошибка при получении статуса лицензии");                
//                return new DateTime[] { DateTime.MinValue, DateTime.MinValue };
//            }
//        }

//        public async Task getShiftStatus(Window owner)
//        {
//            //Console.WriteLine("Перед проверкой системы налогообложения старт");
//            IFptr fptr = MainStaticClass.FPTR;            
//            if (!fptr.isOpened())
//            {                
//                fptr.open();                
//            }
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHIFT_STATE);
//            fptr.queryData();
//            uint state = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_SHIFT_STATE);

//            if (state == AtolConstants.LIBFPTR_SS_EXPIRED)
//            {                
//                if (owner != null)
//                {
//                    await MessageBox.Show(" Период открытой смены превысил 24 часа!\r\nСмена будет закрыта автоматически!\r\n" +
//                        "В ИТ-отдел звонить не надо, если хотите кому-нибудь позвонить., звоните в бухгалтерию", "Проверка длительности смены",owner);
//                    reportZ(owner);
//                }             
//            }            
//        }

//        public async Task<string> getFiscallInfo()
//        {
//            string fn_info = "";

//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }

//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_VALIDITY_DAYS);
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATE_TIME, DateTime.Now);
//            fptr.fnQueryData();
//            uint daysRemain = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_FN_DAYS_REMAIN);
//            fn_info = "Ресурс ФН " + daysRemain.ToString() + " дней ";
//            if (fptr.errorCode() != 0)
//            {
//                fn_info += "\r\n" + fptr.errorDescription();
//                await MessageBox.Show("При получении иформации об ФН произошла ошибка \r\n"+fptr.errorDescription(), "getFiscallInfo", MessageBoxButton.OK, MessageBoxType.Error,
//                    MainStaticClass.MainWindow);
//            }

//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_FN_INFO);
//            fptr.fnQueryData();

//            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_NEED_REPLACEMENT))
//            {
//                fn_info += "\r\n" + "Требуется срочная замена ФН !!!";
//            }
//            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_RESOURCE_EXHAUSTED))
//            {
//                fn_info += "\r\n" + "Исчерпан ресурс ФН !!!";
//            }
//            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_MEMORY_OVERFLOW))
//            {
//                fn_info += "\r\n" + "Память ФН переполнена !!!";
//            }
//            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_OFD_TIMEOUT))
//            {
//                fn_info += "\r\n" + "Превышено время ожидания ответа от ОФД !!!";
//            }
//            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_CRITICAL_ERROR))
//            {
//                fn_info += "\r\n" + "Критическая ошибка ФН !!!";
//            }

//            //fptr.close();
//            //if (MainStaticClass.GetVariantConnectFN == 1)
//            //{
//            //    fptr.close();
//            //}

//            return fn_info;
//        }

//        public async Task<string> ofdExchangeStatus()
//        {
//            string result = "0";

//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            //fptr.isOpened

//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_OFD_EXCHANGE_STATUS);
//            fptr.fnQueryData();

//            uint exchangeStatus = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_OFD_EXCHANGE_STATUS);
//            uint unsentCount = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_DOCUMENTS_COUNT);
//            if (unsentCount > 0)
//            {
//                DateTime dateTime = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_DATE_TIME);
//                result = "В ОФД Не отправлено документов " + unsentCount.ToString() + "\r\n" +
//                               " начиная с даты " + dateTime.ToString("yyyy-MM-dd HH:mm:ss");

//            }

//            if (fptr.errorCode() != 0)
//            {
//                result += "\r\n"+fptr.errorDescription();
//                await MessageBox.Show("При получении статуса обмена с офд произошла ошибка \r\n"+fptr.errorDescription(), "ofdExchangeStatus", MessageBoxButton.OK, MessageBoxType.Error,
//                    MainStaticClass.MainWindow);
//            }

//            return result;
//        }

//        public async Task<string> getCasheSumm()
//        {
//            string result = "";
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();

//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_CASH_SUM);
//            fptr.queryData();
//            double cashSum = fptr.getParamDouble(AtolConstants.LIBFPTR_PARAM_SUM);
//            if (fptr.errorCode() != 0)
//            {
//                await MessageBoxHelper.Show("При получении суммы наличных в кассе произошла ошибка  \r\n" + fptr.errorDescription(),"getCasheSumm",MessageBoxButton.OK,MessageBoxType.Error,MainStaticClass.MainWindow);
//            }           

//            result = cashSum.ToString().Replace(",", ".");
//            return result;
//        }

//        public void cashOutcome(double sumCashOut)
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, sumCashOut);

//            if (fptr.cashOutcome() != 0)
//            {
//                MessageBoxHelper.Show("Ошибка при инкасации  " + fptr.errorDescription());//.GetAwaiter().GetResult();
//            }
//            //fptr.close();
//            //if (MainStaticClass.GetVariantConnectFN == 1)
//            //{
//            //    fptr.close();
//            //}
//        }

//        public void cashIncome(double sumCashIn)
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, sumCashIn);
//            if (fptr.cashIncome() != 0)
//            {
//                MessageBoxHelper.Show("Ошибка при внесении  " + fptr.errorDescription());
//            }           
//        }

//        #pragma warning disable CA1822
//        public async void reportX()
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_X);
//            if (fptr.report() != 0)
//            {
//                await MessageBoxHelper.Show(string.Format("Ошибка при X отчете.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
//                    "Ошибка при X отчете", MessageBoxButton.OK, MessageBoxType.Error,MainStaticClass.MainWindow);
//            }
//            //fptr.close();
//            //if (MainStaticClass.GetVariantConnectFN == 1)
//            //{
//            //    fptr.close();
//            //}
//        }

//        public async void reportZ(Window owner=null)
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            //setConnectSetting(fptr);
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }
//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_CLOSE_SHIFT);
//            if (fptr.report() != 0)
//            {
//                if (owner != null)
//                {
//                    await MessageBoxHelper.Show(string.Format("Ошибка при закрытии смены.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
//                        "Ошибка закрытия смены", MessageBoxButton.OK, MessageBoxType.Error,owner);
//                }
//            }
//            //if (MainStaticClass.GetVariantConnectFN == 1)
//            //{
//            //    fptr.close();
//            //}
//            //fptr.close();
//        }

//        private void print_terminal_check(IFptr fptr, Cash_check check)
//        {
//            if (check.recharge_note != "")
//            {
//                fptr.beginNonfiscalDocument();
//                string s = check.recharge_note.Replace("0xDF^^", "");
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                fptr.printText();
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
//                fptr.endNonfiscalDocument();
//                check.recharge_note = "";
//            }
//        }

//        private async Task print_fiscal_advertisement(IFptr fptr)
//        {
//            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
//            string s = ""; //int length = 0;
//            string hex_string = "";
//            bool first_string = true;
//            bool text_available = false;
//            try
//            {
//                conn.Open();
//                string query = "SELECT advertisement_text, picture,num_str  FROM advertisement order by num_str";
//                NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                NpgsqlDataReader reader = command.ExecuteReader();
//                while (reader.Read())
//                {
//                    s = reader["advertisement_text"].ToString();
//                    hex_string = reader["picture"].ToString();
//                    if (s != "")
//                    {
//                        text_available = true;
//                        if (first_string)
//                        {
//                            first_string = false;
//                            s = " * -*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*";
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);//печатать в конце чека
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                            fptr.printText();
//                        }

//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                        fptr.printText();
//                    }
//                    else if (hex_string != "")
//                    {
//                        byte[] byteArray = Convert.FromBase64String(hex_string);

//                        // Запись массива байтов в новый файл            
//                        //string outputFilePath = Application.StartupPath + "\\Pictures2\\B" + reader["num_str"].ToString() + "_picture.png";//Префикс A  у файла значит что это акционный документ
//                        string outputFilePath = Path.Combine(Environment.CurrentDirectory, "Pictures2", "B" + reader["num_str"].ToString() + "_picture.png");

//                        if (!System.IO.File.Exists(outputFilePath))
//                        {
//                            System.IO.File.WriteAllBytes(outputFilePath, byteArray);
//                        }

//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, outputFilePath);
//                        fptr.printPicture();
//                    }
//                }
//                if ((!first_string) && (text_available))
//                {
//                    s = " * -*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*";
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                    fptr.printText();
//                }
//                reader.Close();
//                conn.Close();
//            }
//            catch (NpgsqlException ex)
//            {
//                await MessageBoxHelper.Show("Ошибки при выводе рекламного текста " + ex.Message);
//            }
//            catch (Exception ex)
//            {
//                await MessageBoxHelper.Show("Ошибки при выводе рекламного текста " + ex.Message);
//            }
//            finally
//            {
//                if (conn.State == ConnectionState.Open)
//                {
//                    conn.Close();
//                }
//            }

//        }



//        ///// <summary>
//        ///// Печать чека продажи/возврата (единый чек)
//        ///// </summary>
//        ///// <param name="check">Объект чека</param>
//        ///// <returns>true - печать успешна, false - произошла ошибка</returns>
//        ///// <summary>
//        ///// Печать чека продажи/возврата (единый чек)
//        ///// </summary>
//        public async Task<bool> print_sell_2_or_return_sell(Cash_check check)
//        {
//            // 1. Глобальная проверка объекта чека
//            if (check == null)
//            {
//                MainStaticClass.write_event_in_log($"[print_sell_2_or_return_sell] CRITICAL: check object is NULL!", "PrintError", "0");
//                return false;
//            }

//            string docKey = check.numdoc.ToString();
//            bool alreadyPrinting;

//            // ═══════════════════════════════════════════════════
//            // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
//            // ═══════════════════════════════════════════════════
//            lock (_currentlyPrintingDocs)
//            {
//                alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
//                if (!alreadyPrinting)
//                {
//                    _currentlyPrintingDocs.Add(docKey);
//                }
//            }

//            if (alreadyPrinting)
//            {
//                MainStaticClass.write_event_in_log(
//                    $"[ГВАРД] Попытка повторной печати документа {docKey}! Заблокировано.",
//                    "PrintGuard", docKey);

//                await MessageBoxHelper.Show(
//                    "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
//                    "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
//                return false;
//            }

//            try
//            {
//                // ═══════════════════════════════════════════════════
//                // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
//                // ═══════════════════════════════════════════════════
//                if (await check.ItcPrinted())
//                {
//                    MainStaticClass.write_event_in_log(
//                        $"[ГВАРД] Чек {docKey} уже распечатан (its_print=true в БД)! Повторная печать отменена, возвращаем успех.",
//                        "PrintGuard", docKey);

//                    await MessageBoxHelper.Show(
//                        "Этот чек УЖЕ БЫЛ РАСПЕЧАТАН ранее.",
//                        "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);

//                    return true; // Возвращаем TRUE! Чек напечатан, цель выполнена.
//                }

//                bool error = false;

//                IFptr fptr = MainStaticClass.FPTR;
//                if (!fptr.isOpened())
//                {
//                    fptr.open();
//                }

//                if (!await MainStaticClass.GetOfflineAsync())
//                {
//                    // Логика проверки маркировки для возвратов/коррекций
//                    if (check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
//                    {
//                        ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

//                        fptr.clearMarkingCodeValidationResult();
//                        check.cdn_markers_result_check.Clear();
//                        foreach (ProductItem productItem in check._productsData)
//                        {
//                            if (productItem.Mark.Trim().Length > 14)
//                            {
//                                string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
//                                string tovarCode = productItem.Code.ToString().Trim();
//                                productData = await InventoryManager.FindProductAsync(tovarCode, check);
//                                if (productData.IsEmpty())
//                                {
//                                    await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode,
//                                        "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
//                                    error = true;
//                                    break;
//                                }

//                                if (productData.IsCDNCheck())
//                                {
//                                    bool cdnOk = MainStaticClass.IncludedPiot
//                                        ? await MainStaticClass.piot_cdn_check(productData, marking_code, check)
//                                        : await MainStaticClass.cdn_check(productData, marking_code, check);
//                                    if (!cdnOk)
//                                    {
//                                        error = true;
//                                    }
//                                }

//                                bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(),
//                                    check.cdn_markers_result_check, check.CheckType.SelectedIndex);
//                                if (!result_check_mark)
//                                {
//                                    error = true;
//                                }
//                            }
//                        }
//                    }
//                }

//                if (error)
//                {
//                    return false;
//                }

//                fptr.setParam(1021, MainStaticClass.Cash_Operator);
//                fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//                fptr.operatorLogin();

//                print_terminal_check(fptr, check);

//                // Открытие чека
//                //if (check.check_type.SelectedIndex == 0)
//                //{
//                //    await get_actions_num_doc(check);
//                //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//                //}
//                // Открытие чека
//                // Открытие чека
//                if (check.CheckType.SelectedIndex == 0)
//                {
//                    // ✅ Печатаем картинки. Если там ошибка 155 (неверный формат), 
//                    // она просто запишется в лог, ФР очистит буфер, и пойдет дальше.
//                    await get_actions_num_doc(check);

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//                }
//                else if (check.CheckType.SelectedIndex == 1)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
//                }
//                else if (check.CheckType.SelectedIndex == 2)
//                {
//                    fptr.setParam(1178, check.sale_date);
//                    fptr.setParam(1179, "0");
//                    fptr.utilFormTlv();

//                    byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                    fptr.setParam(1174, correctionInfo);

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

//                    if (check.tax_order == "")
//                    {
//                        fptr.setParam(1173, 0);
//                    }
//                    else
//                    {
//                        fptr.setParam(1173, 1);
//                    }
//                }

//                if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
//                {
//                    fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
//                }

//                bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
//                bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);

//                if (hasInn && hasName)
//                {
//                    fptr.setParam(1228, check.txtB_inn.Text.Trim());
//                    fptr.setParam(1227, check.txtB_name.Text.Trim());
//                }

//                if (MainStaticClass.SystemTaxation == 1)
//                {
//                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_OSN);
//                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 1 LIBFPTR_TT_OSN", "print_sell_2_or_return_sell", check.numdoc.ToString());
//                }
//                else if (MainStaticClass.SystemTaxation == 2)
//                {
//                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
//                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 2 LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_or_return_sell", check.numdoc.ToString());
//                }
//                else if (MainStaticClass.SystemTaxation == 4)
//                {
//                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
//                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 4 LIBFPTR_TT_USN_INCOME", "print_sell_2_or_return_sell", check.numdoc.ToString());
//                }

//                if (fptr.openReceipt() != 0)
//                {
//                    int errorCode = fptr.errorCode();
//                    string errorDesc = fptr.errorDescription();

//                    await MessageBoxHelper.Show(
//                        string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", errorCode, errorDesc),
//                        "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);

//                    MainStaticClass.WriteRecordErrorLog(
//                        $"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}",
//                        "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber,
//                        "Ошибка при открытии чека");

//                    // ✅ Обработка кода 82 (документ открыт)
//                    if (errorCode == 82)
//                    {
//                        fptr.cancelReceipt();
//                        await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    }
//                    // ✅ Обработка кода 44 (нет бумаги) — просто отменяем, ФР сам продолжит когда появится бумага
//                    else if (errorCode == 44)
//                    {
//                        try { fptr.cancelReceipt(); } catch { }
//                        await MessageBoxHelper.Show("В фискальном регистраторе НЕТ БУМАГИ.\nВставьте бумагу и попробуйте снова.", "Нет бумаги", MessageBoxButton.OK, MessageBoxType.Warning, check);
//                    }

//                    return false;
//                }

//                int ndsIp = await MainStaticClass.GetNdsIp(check); 

//                foreach (ProductItem productItem in check._productsData)
//                {
//                    if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
//                    {
//                        if (productItem.Mark.Trim().Length <= 14)
//                        {
//                            fptr.setParam(1212, 32);
//                        }
//                        else
//                        {
//                            string mark = productItem.Mark.Trim().Replace("vasya2021", "'");

//                            Cash_check.Requisite1260 requisite1260;

//                            if (check.verifyCDN.TryGetValue(mark, out requisite1260))
//                            {
//                                fptr.setParam(1262, requisite1260.req1262);
//                                fptr.setParam(1263, requisite1260.req1263);
//                                fptr.setParam(1264, requisite1260.req1264);
//                                fptr.setParam(1265, requisite1260.req1265);
//                                fptr.utilFormTlv();
//                                byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                                fptr.setParam(1260, industryInfo);
//                            }

//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//                            if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2))
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//                            }
//                            else if (check.CheckType.SelectedIndex == 1)
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
//                            }
//                            uint result_check = 0;
//                            if (check.cdn_markers_result_check.ContainsKey(mark))
//                            {
//                                result_check = check.cdn_markers_result_check[mark];
//                            }
//                            else
//                            {
//                                await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка по маркировке", MessageBoxButton.OK, MessageBoxType.Error, check);
//                            }

//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
//                        }
//                    }
//                    else
//                    {
//                        fptr.setParam(1212, 2);
//                    }

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
//                    if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
//                    {
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
//                    }
//                    else
//                    {
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
//                    }
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));
//                    int stavka_nds = MainStaticClass.get_tovar_nds(productItem.Code.ToString().Trim());

//                    if (MainStaticClass.SystemTaxation == 1)
//                    {
//                        if (stavka_nds == 0)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT0);
//                        }
//                        else if (stavka_nds == 10)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT10);
//                        }
//                        else if (stavka_nds == 18)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT20);
//                        }
//                        else if (stavka_nds == 20)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT22 : AtolConstants.LIBFPTR_TAX_VAT20);
//                        }
//                        else if (stavka_nds == 22)
//                        {
//                            if (productItem.IsSertificate)
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
//                            }
//                            else
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT22);
//                            }
//                        }
//                        else
//                        {
//                            await MessageBoxHelper.Show("Неизвестная ставка ндс", "Проверка ставки ндс", MessageBoxButton.OK, MessageBoxType.Error, check);
//                            error = true;
//                        }
//                        //if (productItem.IsSertificate)
//                        //{
//                        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
//                        //}
//                    }
//                    else
//                    {
//                        if (ndsIp == 0)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
//                        }
//                        else if (ndsIp == 5)
//                        {
//                            if (productItem.IsSertificate)
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT105);
//                            }
//                            else
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
//                            }
//                        }
//                        else if (ndsIp == 7)
//                        {
//                            if (productItem.IsSertificate)
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT107);
//                            }
//                            else
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);    
//                            }
//                        }
//                    }

//                    if (check.CheckType.SelectedIndex == 0)
//                    {
//                        if (productItem.IsSertificate)//if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))//(productItem.IsSertificate) не работает для красных чеков 
//                        {
//                            fptr.setParam(1214, 3);
//                        }
//                        else
//                        {
//                            fptr.setParam(1214, 4);
//                        }
//                    }

//                    fptr.registration();
//                    if (fptr.errorCode() > 0)
//                    {
//                        await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                        error = true;
//                        fptr.cancelReceipt();
//                        break;
//                    }
//                }

//                if (error) return false;

//                decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)checkTotalSum);
//                fptr.receiptTotal();

//                double[] get_result_payment = await MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString(), check);
//                decimal cashFromDb = Convert.ToDecimal(get_result_payment[0]);
//                decimal cardFromDb = Convert.ToDecimal(get_result_payment[1]);
//                decimal certFromDb = Convert.ToDecimal(get_result_payment[2]);

//                if (check.LastPaymentSnapshot != null)
//                {
//                    if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
//                    {
//                        await MessageBoxHelper.Show("Ошибка целостности данных!\nСумма чека не совпадает с данными оплаты.\nПечать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        fptr.cancelReceipt();
//                        return false;
//                    }

//                    bool isCashValid = Math.Abs(check.LastPaymentSnapshot.CashMoney - cashFromDb) < 0.01m;
//                    bool isCardValid = Math.Abs(check.LastPaymentSnapshot.NonCashMoney - cardFromDb) < 0.01m;
//                    bool isCertValid = Math.Abs(check.LastPaymentSnapshot.CertificateMoney - certFromDb) < 0.01m;

//                    if (!isCashValid || !isCardValid || !isCertValid)
//                    {
//                        string errorDetails = "РАССИНХРОН ДАННЫХ!\nПечать невозможна. Проверьте правильность ввода оплаты.";
//                        MainStaticClass.write_event_in_log(errorDetails, "PrintValidation_ERROR", check.numdoc.ToString());
//                        await MessageBoxHelper.Show(errorDetails, "Ошибка данных", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        fptr.cancelReceipt();
//                        return false;
//                    }
//                }

//                if (cashFromDb > 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cashFromDb);
//                    fptr.payment();
//                }
//                if (cardFromDb > 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cardFromDb);
//                    fptr.payment();
//                }
//                if (certFromDb > 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)certFromDb);
//                    fptr.payment();
//                }

//                string s = "";
//                if (check.CheckType.SelectedIndex == 0 && check.Discount != 0)
//                {
//                    s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + "руб. ";
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//                    fptr.printText();

//                    if (check.client.Tag != null)
//                    {
//                        s = check.client.Tag == check.user.Tag ? "ДК: стандартная скидка" : "ДК: " + check.client.Tag.ToString();
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                        fptr.printText();
//                    }
//                }

//                s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                fptr.printText();

//                await print_fiscal_advertisement(fptr);

//                fptr.setParam(1085, "NumCheckShop");
//                fptr.setParam(1086, s);
//                fptr.utilFormTlv();
//                byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                fptr.setNonPrintableParam(1084, userAttribute);

//                if (fptr.errorCode() > 0)
//                {
//                    await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    error = true;
//                    fptr.cancelReceipt();
//                    return false;
//                }
//                else
//                {
//                    fptr.closeReceipt();
//                }

//                while (fptr.checkDocumentClosed() < 0)
//                {
//                    await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ",MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog(fptr.errorCode().ToString() + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                    if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error) == MessageBoxResult.Yes)
//                    {
//                        continue;
//                    }
//                    else
//                    {
//                        error = true;
//                        break;
//                    }
//                }

//                if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
//                {
//                    fptr.cancelReceipt();
//                    await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
//                    error = true;
//                    return false;
//                }

//                if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
//                {
//                    while (fptr.continuePrint() < 0)
//                    {
//                        await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось допечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHORT_STATUS);
//                        fptr.queryData();
//                        bool isPaperPresent = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_RECEIPT_PAPER_PRESENT);
//                        if (!isPaperPresent)
//                        {
//                            await MessageBoxHelper.Show("В ФР закончилась бумага.", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        }
//                        continue;
//                    }
//                }

//                if (!error)
//                {
//                    MainStaticClass.its_print(check.numdoc.ToString());
//                    check.closing = false;
//                    return true;
//                }
//                else
//                {
//                    await MessageBoxHelper.Show("При печати чека произошли ошибки, печать чека будет отменена", "Печать чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
//                    fptr.cancelReceipt();
//                    return false;
//                }
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.write_event_in_log($"FATAL PRINT ERROR: {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
//                return false;
//            }
//            finally
//            {
//                // ═══════════════════════════════════════════════════
//                // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
//                // ═══════════════════════════════════════════════════
//                lock (_currentlyPrintingDocs)
//                {
//                    _currentlyPrintingDocs.Remove(docKey);
//                }
//            }
//        }

//        // /// <summary>
//        // /// Печать чека продажи/возврата (единый чек)
//        // /// </summary>
//        // public async Task<bool> print_sell_2_or_return_sell(Cash_check check)
//        // {
//        //     // 1. Глобальная проверка объекта чека
//        //     if (check == null)
//        //     {
//        //         MainStaticClass.write_event_in_log($"[print_sell_2_or_return_sell] CRITICAL: check object is NULL!", "PrintError", "0");
//        //         return false;
//        //     }
//        //
//        //     string docKey = check.numdoc.ToString();
//        //     bool alreadyPrinting;
//        //
//        //     // ═══════════════════════════════════════════════════
//        //     // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
//        //     // ═══════════════════════════════════════════════════
//        //     lock (_currentlyPrintingDocs)
//        //     {
//        //         alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
//        //         if (!alreadyPrinting)
//        //         {
//        //             _currentlyPrintingDocs.Add(docKey);
//        //         }
//        //     }
//        //
//        //     if (alreadyPrinting)
//        //     {
//        //         MainStaticClass.write_event_in_log(
//        //             $"[ГВАРД] Попытка повторной печати документа {docKey}! Заблокировано.",
//        //             "PrintGuard", docKey);
//        //
//        //         await MessageBoxHelper.Show(
//        //             "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
//        //             "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
//        //         return false;
//        //     }
//        //
//        //     try
//        //     {
//        //         // ═══════════════════════════════════════════════════
//        //         // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
//        //         // ═══════════════════════════════════════════════════
//        //         if (await check.ItcPrinted())
//        //         {
//        //             MainStaticClass.write_event_in_log(
//        //                 $"[ГВАРД] Чек {docKey} уже распечатан (its_print=true в БД)! Повторная печать отменена, возвращаем успех.",
//        //                 "PrintGuard", docKey);
//        //
//        //             await MessageBoxHelper.Show(
//        //                 "Этот чек УЖЕ БЫЛ РАСПЕЧАТАН ранее.",
//        //                 "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
//        //
//        //             return true;
//        //         }
//        //
//        //         bool error = false;
//        //
//        //         IFptr fptr = MainStaticClass.FPTR;
//        //         if (!fptr.isOpened())
//        //         {
//        //             fptr.open();
//        //         }
//        //
//        //         // ✅ ИСПРАВЛЕНИЕ 1: Если предыдущая попытка провалилась, перепроверяем ВСЕ марки заново!
//        //         if (check.PrintFailed || check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
//        //         {
//        //             ProductData productData = new ProductData(0, "", 0, ProductFlags.None);
//        //
//        //             fptr.clearMarkingCodeValidationResult();
//        //             check.cdn_markers_result_check.Clear();
//        //
//        //             foreach (ProductItem productItem in check._productsData)
//        //             {
//        //                 if (productItem.Mark.Trim().Length > 14)
//        //                 {
//        //                     string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
//        //                     string tovarCode = productItem.Code.ToString().Trim();
//        //                     productData = await InventoryManager.FindProductAsync(tovarCode, check);
//        //
//        //                     if (productData.IsEmpty())
//        //                     {
//        //                         await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode, "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //                         error = true;
//        //                         break; // ✅ Прерываем цикл
//        //                     }
//        //
//        //                     if (productData.IsCDNCheck())
//        //                     {
//        //                         if (!await MainStaticClass.cdn_check(productData, marking_code, check))
//        //                         {
//        //                             error = true;
//        //                             break; // ✅ Прерываем цикл
//        //                         }
//        //                     }
//        //
//        //                     bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(), check.cdn_markers_result_check, check.CheckType.SelectedIndex);
//        //                     if (!result_check_mark)
//        //                     {
//        //                         error = true;
//        //                         break; // ✅ Прерываем цикл
//        //                     }
//        //                 }
//        //             }
//        //         }
//        //
//        //         if (error)
//        //         {
//        //             check.PrintFailed = true;
//        //             return false;
//        //         }
//        //
//        //         fptr.setParam(1021, MainStaticClass.Cash_Operator);
//        //         fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//        //         fptr.operatorLogin();
//        //
//        //         print_terminal_check(fptr, check);
//        //
//        //         // Открытие чека
//        //         if (check.CheckType.SelectedIndex == 0)
//        //         {
//        //             await get_actions_num_doc(check);
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//        //         }
//        //         else if (check.CheckType.SelectedIndex == 1)
//        //         {
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
//        //         }
//        //         else if (check.CheckType.SelectedIndex == 2)
//        //         {
//        //             fptr.setParam(1178, check.sale_date);
//        //             fptr.setParam(1179, "0");
//        //             fptr.utilFormTlv();
//        //
//        //             byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //             fptr.setParam(1174, correctionInfo);
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);
//        //
//        //             if (check.tax_order == "") fptr.setParam(1173, 0);
//        //             else fptr.setParam(1173, 1);
//        //         }
//        //
//        //         if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
//        //         {
//        //             fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
//        //         }
//        //
//        //         bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
//        //         bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);
//        //
//        //         if (hasInn && hasName)
//        //         {
//        //             fptr.setParam(1228, check.txtB_inn.Text.Trim());
//        //             fptr.setParam(1227, check.txtB_name.Text.Trim());
//        //         }
//        //
//        //         if (MainStaticClass.SystemTaxation == 1) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_OSN);
//        //         else if (MainStaticClass.SystemTaxation == 2) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
//        //         else if (MainStaticClass.SystemTaxation == 4) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
//        //
//        //         if (fptr.openReceipt() != 0)
//        //         {
//        //             int errorCode = fptr.errorCode();
//        //             string errorDesc = fptr.errorDescription();
//        //
//        //             await MessageBoxHelper.Show($"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}", "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //             MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}", "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //
//        //             if (errorCode == 82)
//        //             {
//        //                 fptr.cancelReceipt();
//        //                 await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //             }
//        //             else if (errorCode == 44)
//        //             {
//        //                 try { fptr.cancelReceipt(); } catch { }
//        //                 await MessageBoxHelper.Show("В фискальном регистраторе НЕТ БУМАГИ.\nВставьте бумагу и попробуйте снова.", "Нет бумаги", MessageBoxButton.OK, MessageBoxType.Warning, check);
//        //             }
//        //
//        //             check.PrintFailed = true;
//        //             return false;
//        //         }
//        //
//        //         foreach (ProductItem productItem in check._productsData)
//        //         {
//        //             if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
//        //             {
//        //                 if (productItem.Mark.Trim().Length <= 14)
//        //                 {
//        //                     fptr.setParam(1212, 32);
//        //                 }
//        //                 else
//        //                 {
//        //                     string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
//        //
//        //                     Cash_check.Requisite1260 requisite1260;
//        //
//        //                     if (check.verifyCDN.TryGetValue(mark, out requisite1260))
//        //                     {
//        //                         fptr.setParam(1262, requisite1260.req1262);
//        //                         fptr.setParam(1263, requisite1260.req1263);
//        //                         fptr.setParam(1264, requisite1260.req1264);
//        //                         fptr.setParam(1265, requisite1260.req1265);
//        //                         fptr.utilFormTlv();
//        //                         byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //                         fptr.setParam(1260, industryInfo);
//        //                     }
//        //
//        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//        //
//        //                     if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2)) fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//        //                     else if (check.CheckType.SelectedIndex == 1) fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
//        //
//        //                     uint result_check = 0;
//        //                     if (check.cdn_markers_result_check.ContainsKey(mark)) result_check = check.cdn_markers_result_check[mark];
//        //                     else await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка по маркировке", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //
//        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
//        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
//        //                 }
//        //             }
//        //             else
//        //             {
//        //                 fptr.setParam(1212, 2);
//        //             }
//        //
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece" ? AtolConstants.LIBFPTR_IU_PIECE : AtolConstants.LIBFPTR_IU_KILOGRAM);
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));
//        //
//        //             int stavka_nds = MainStaticClass.get_tovar_nds(productItem.Code.ToString().Trim());
//        //             if (MainStaticClass.SystemTaxation == 1)
//        //             {
//        //                 if (stavka_nds == 0) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT0);
//        //                 else if (stavka_nds == 10) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT10);
//        //                 else if (stavka_nds == 18) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT20);
//        //                 else if (stavka_nds == 20) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT22 : AtolConstants.LIBFPTR_TAX_VAT20);
//        //                 else if (stavka_nds == 22) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT22);
//        //                 if (productItem.IsSertificate) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
//        //             }
//        //             else
//        //             {
//        //                 if (await MainStaticClass.GetNdsIp(check) == 0) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
//        //                 else if (await MainStaticClass.GetNdsIp(check) == 5) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
//        //                 else if (await MainStaticClass.GetNdsIp(check) == 7) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
//        //             }
//        //
//        //             if (check.CheckType.SelectedIndex == 0)
//        //             {
//        //                 if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim())) fptr.setParam(1214, 3);
//        //                 else fptr.setParam(1214, 4);
//        //             }
//        //
//        //             fptr.registration();
//        //             if (fptr.errorCode() > 0)
//        //             {
//        //                 await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //                 MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при печати чека");
//        //
//        //                 error = true;
//        //
//        //                 // ✅ ГАРАНТИРОВАННАЯ ОТМЕНА ЧЕКА (даже если нет бумаги)
//        //                 while (true)
//        //                 {
//        //                     fptr.cancelReceipt();
//        //                     if (fptr.errorCode() == 0) break;
//        //
//        //                     string msg = fptr.errorCode() == 44
//        //                         ? "В ФР нет бумаги для отмены чека. Вставьте бумагу и нажмите ОК."
//        //                         : "Ошибка при отмене чека: " + fptr.errorDescription() + ". Нажмите ОК для повтора.";
//        //                     await MessageBoxHelper.Show(msg, "Отмена чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
//        //                 }
//        //
//        //                 check.PrintFailed = true;
//        //                 break;
//        //             }
//        //         }
//        //
//        //         if (error) return false;
//        //
//        //         decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
//        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)checkTotalSum);
//        //         fptr.receiptTotal();
//        //
//        //         double[] get_result_payment = await MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString(), check);
//        //         decimal cashFromDb = Convert.ToDecimal(get_result_payment[0]);
//        //         decimal cardFromDb = Convert.ToDecimal(get_result_payment[1]);
//        //         decimal certFromDb = Convert.ToDecimal(get_result_payment[2]);
//        //
//        //         if (check.LastPaymentSnapshot != null)
//        //         {
//        //             if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
//        //             {
//        //                 await MessageBoxHelper.Show("Ошибка целостности данных!\nСумма чека не совпадает с данными оплаты.\nПечать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //                 fptr.cancelReceipt();
//        //                 check.PrintFailed = true;
//        //                 return false;
//        //             }
//        //         }
//        //
//        //         if (cashFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cashFromDb); fptr.payment(); }
//        //         if (cardFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cardFromDb); fptr.payment(); }
//        //         if (certFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)certFromDb); fptr.payment(); }
//        //
//        //         string s = "";
//        //         if (check.CheckType.SelectedIndex == 0 && check.Discount != 0)
//        //         {
//        //             s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + "руб. ";
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//        //             fptr.printText();
//        //         }
//        //
//        //         s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
//        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//        //         fptr.printText();
//        //
//        //         await print_fiscal_advertisement(fptr);
//        //
//        //         fptr.setParam(1085, "NumCheckShop");
//        //         fptr.setParam(1086, s);
//        //         fptr.utilFormTlv();
//        //         byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //         fptr.setNonPrintableParam(1084, userAttribute);
//        //
//        //         fptr.closeReceipt();
//        //
//        //         // ═══════════════════════════════════════════════════
//        //         // ✅ ИСПРАВЛЕНИЕ 2: КРИТИЧЕСКИ ВАЖНО! Ждем фактического закрытия чека в ФР!
//        //         // ═══════════════════════════════════════════════════
//        //         int closedStatus = fptr.checkDocumentClosed();
//        //         while (closedStatus < 0) // Документ еще не закрыт или произошла ошибка
//        //         {
//        //             int errCode = fptr.errorCode();
//        //             string errDesc = fptr.errorDescription();
//        //
//        //             MainStaticClass.WriteRecordErrorLog($"Ошибка закрытия чека: {errCode} {errDesc}", "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при закрытии чека");
//        //
//        //             string msg = errCode == 44
//        //                 ? "В ФР закончилась бумага при закрытии чека.\nВставьте бумагу и нажмите ОК для завершения."
//        //                 : $"Ошибка при закрытии чека ({errCode}: {errDesc}).\nУстраните проблему и нажмите ОК.";
//        //
//        //             await MessageBoxHelper.Show(msg, "Ожидание закрытия чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
//        //
//        //             // Повторяем проверку
//        //             closedStatus = fptr.checkDocumentClosed();
//        //         }
//        //
//        //         // Проверяем, действительно ли чек закрылся
//        //         if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED))
//        //         {
//        //             // Чек не закрылся
//        //             await MessageBoxHelper.Show("Чек не был закрыт фискальным регистратором. Печать не завершена.", "Ошибка закрытия", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //             fptr.cancelReceipt();
//        //             check.PrintFailed = true;
//        //             return false;
//        //         }
//        //
//        //         // Если чек закрылся, но физически не допечатался (например, бумага кончилась на самых последних строках)
//        //         if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
//        //         {
//        //             while (fptr.continuePrint() < 0)
//        //             {
//        //                 await MessageBoxHelper.Show(String.Format("Не удалось допечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //                 MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось допечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
//        //                 fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHORT_STATUS);
//        //                 fptr.queryData();
//        //                 bool isPaperPresent = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_RECEIPT_PAPER_PRESENT);
//        //                 if (!isPaperPresent)
//        //                 {
//        //                     await MessageBoxHelper.Show("В ФР закончилась бумага.", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //                 }
//        //                 continue;
//        //             }
//        //         }
//        //
//        //         // ═══════════════════════════════════════════════════
//        //         // ФИНАЛЬНЫЙ ИСХОД
//        //         // ═══════════════════════════════════════════════════
//        //         // ✅ И только теперь, когда ФР подтвердил закрытие, отмечаем в БД!
//        //         MainStaticClass.its_print(check.numdoc.ToString());
//        //         check.closing = false;
//        //         check.PrintFailed = false;
//        //
//        //         return true;
//        //     }
//        //     catch (Exception ex)
//        //     {
//        //         MainStaticClass.write_event_in_log($"FATAL PRINT ERROR: {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
//        //
//        //         if (check != null)
//        //         {
//        //             check.PrintFailed = true;
//        //         }
//        //         return false;
//        //     }
//        //     finally
//        //     {
//        //         // ═══════════════════════════════════════════════════
//        //         // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
//        //         // ═══════════════════════════════════════════════════
//        //         lock (_currentlyPrintingDocs)
//        //         {
//        //             _currentlyPrintingDocs.Remove(docKey);
//        //         }
//        //     }
//        // }


//        /// <summary>
//        /// Печать чека с разделением по маркировке (два чека)
//        /// </summary>
//        /// <param name="check">Объект чека</param>
//        /// <param name="variant">0 - без маркировки, 1 - с маркировкой</param>
//        /// <returns>true - печать успешна, false - произошла ошибка</returns>
//        /// <summary>
//        /// Печать чека с разделением по маркировке (два чека: Патент + УСН)
//        /// </summary>
//        /// <param name="check">Объект чека</param>
//        /// <param name="variant">0 - без маркировки (Патент), 1 - с маркировкой (УСН)</param>
//        /// <returns>true - печать успешна, false - произошла ошибка</returns>
//        public async Task<bool> print_sell_2_3_or_return_sell(Cash_check check, int variant)
//        {
////#if DEBUG
////            if (System.Diagnostics.Debugger.IsAttached)
////            {
////                System.Diagnostics.Debugger.Break();
////            }
////#endif

//            // 1. Глобальная проверка объекта чека
//            if (check == null)
//            {
//                MainStaticClass.write_event_in_log($"[print_sell_2_3] CRITICAL: check object is NULL!", "PrintError", "0");
//                return false;
//            }

//            // Ключ включает вариант: "12345_0" или "12345_1", чтобы параллельно могли печататься обе части
//            string docKey = $"{check.numdoc}_{variant}";
//            bool alreadyPrinting;

//            // ═══════════════════════════════════════════════════
//            // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
//            // ═══════════════════════════════════════════════════
//            lock (_currentlyPrintingDocs)
//            {
//                alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
//                if (!alreadyPrinting)
//                {
//                    _currentlyPrintingDocs.Add(docKey);
//                }
//            }

//            if (alreadyPrinting)
//            {
//                MainStaticClass.write_event_in_log(
//                    $"[ГВАРД] Повторная печать варианта {variant} документа {check.numdoc}! Заблокировано.",
//                    "PrintGuard", check.numdoc.ToString());

//                await MessageBoxHelper.Show(
//                    "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
//                    "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
//                return false;
//            }

//            try
//            {
//                // ═══════════════════════════════════════════════════
//                // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
//                // ═══════════════════════════════════════════════════
//                if (variant == 0 && await check.ItcPrinted())
//                {
//                    MainStaticClass.write_event_in_log(
//                        $"[ГВАРД] Чек {check.numdoc} (вариант 0) уже распечатан! Возвращаем успех.",
//                        "PrintGuard", check.numdoc.ToString());
//                    await MessageBoxHelper.Show("Часть чека (без маркировки) уже была распечатана.", "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
//                    return true; // ✅ Успех, так как цель (чек напечатан) достигнута
//                }
//                if (variant == 1 && await check.ItcPrintedP())
//                {
//                    MainStaticClass.write_event_in_log(
//                        $"[ГВАРД] Чек {check.numdoc} (вариант 1) уже распечатан! Возвращаем успех.",
//                        "PrintGuard", check.numdoc.ToString());
//                    await MessageBoxHelper.Show("Часть чека (с маркировкой) уже была распечатана.", "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
//                    return true; // ✅ Успех, так как цель (чек напечатан) достигнута
//                }                

//                bool error = false;

//                IFptr fptr = MainStaticClass.FPTR;
//                if (!fptr.isOpened())
//                {
//                    fptr.open();
//                }

//                if (!check.print_promo_picture)
//                {
//                    await get_actions_num_doc(check);
//                    check.print_promo_picture = true;
//                }

//                if (variant == 0)
//                {
//                    int count_string = 0;
//                    foreach (ProductItem productItem in check._productsData)
//                    {
//                        if (productItem.Mark.Trim().Length <= 14)
//                        {
//                            count_string++;
//                        }
//                    }
//                    if (count_string == 0)
//                    {
//                        check.its_print_p(variant);
//                        check.closing = false;
//                        return true; // Нечего печатать - это успех
//                    }
//                }
//                else if (variant == 1)
//                {
//                    fptr.openDrawer();

//                    int count_string = 0;
//                    foreach (ProductItem productItem in check._productsData)
//                    {
//                        if (productItem.Mark.Trim().Length > 14)
//                        {
//                            count_string++;
//                        }
//                    }

//                    if (count_string == 0)
//                    {
//                        check.its_print_p(variant);
//                        return true; // Нечего печатать - это успех
//                    }

//                    if (!await MainStaticClass.GetOfflineAsync())
//                    {
//                        if (check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
//                        {
//                            ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

//                            fptr.clearMarkingCodeValidationResult();
//                            check.cdn_markers_result_check.Clear();
//                            foreach (ProductItem productItem in check._productsData)
//                            {
//                                if (productItem.Mark.Trim().Length > 14)
//                                {
//                                    string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
//                                    string tovarCode = productItem.Code.ToString().Trim();
//                                    productData = await InventoryManager.FindProductAsync(tovarCode, check);
//                                    if (productData.IsEmpty())
//                                    {
//                                        await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode,
//                                            "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
//                                        error = true;
//                                        break;
//                                    }

//                                    // if (productData.IsCDNCheck())
//                                    // {
//                                    //     if (!await MainStaticClass.cdn_check(productData, marking_code, check))
//                                    //     {
//                                    //         error = true;
//                                    //     }
//                                    // }

//                                    if (productData.IsCDNCheck())
//                                    {
//                                        bool cdnOk = MainStaticClass.IncludedPiot
//                                            ? await MainStaticClass.piot_cdn_check(productData, marking_code, check)
//                                            : await MainStaticClass.cdn_check(productData, marking_code, check);
//                                        if (!cdnOk)
//                                        {
//                                            error = true;
//                                        }
//                                    }

//                                    bool result_check_mark = await check_marking_code(marking_code,
//                                        check.numdoc.ToString(), check.cdn_markers_result_check,
//                                        check.CheckType.SelectedIndex);
//                                    if (!result_check_mark)
//                                    {
//                                        error = true;
//                                    }
//                                }
//                            }
//                        }
//                    }
//                }

//                if (error)
//                {
//                    return false;
//                }

//                fptr.setParam(1021, MainStaticClass.Cash_Operator);
//                fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//                fptr.operatorLogin();

//                print_terminal_check(fptr, check);

//                if (check.CheckType.SelectedIndex == 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//                }
//                else if (check.CheckType.SelectedIndex == 1)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
//                }
//                else if (check.CheckType.SelectedIndex == 2)
//                {
//                    fptr.setParam(1178, check.sale_date);
//                    fptr.setParam(1179, "0");
//                    fptr.utilFormTlv();

//                    byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                    fptr.setParam(1174, correctionInfo);

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

//                    if (check.tax_order == "")
//                    {
//                        fptr.setParam(1173, 0);
//                    }
//                    else
//                    {
//                        fptr.setParam(1173, 1);
//                    }
//                }

//                if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
//                {
//                    fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
//                }

//                bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
//                bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);

//                if (hasInn && hasName)
//                {
//                    fptr.setParam(1228, check.txtB_inn.Text.Trim());
//                    fptr.setParam(1227, check.txtB_name.Text.Trim());
//                }

//                if (variant == 0)
//                {
//                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
//                    MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//                }
//                else if (variant == 1)
//                {
//                    if (MainStaticClass.SystemTaxation == 3)
//                    {
//                        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
//                        MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//                    }
//                    else if (MainStaticClass.SystemTaxation == 5)
//                    {
//                        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
//                        MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//                    }
//                }
//                else
//                {
//                    await MessageBoxHelper.Show("В печать не передан или передан не верный вариант, печать невозможна");
//                    return false;
//                }

//                if (fptr.openReceipt() != 0)
//                {
//                    await MessageBoxHelper.Show(string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
//                            "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                    if (fptr.errorCode() == 82)
//                    {
//                        fptr.cancelReceipt();
//                        await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    }
//                    return false;
//                }

//                int ndsIp = await MainStaticClass.GetNdsIp(check);

//                foreach (ProductItem productItem in check._productsData)
//                {
//                    if (variant == 0)
//                    {
//                        if (productItem.Mark.Trim().Length > 14)
//                        {
//                            continue;
//                        }
//                    }
//                    else if (variant == 1)
//                    {
//                        if (productItem.Mark.Trim().Length < 14)
//                        {
//                            continue;
//                        }
//                    }

//                    if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
//                    {
//                        if (productItem.Mark.Trim().Length <= 14)
//                        {
//                            fptr.setParam(1212, 32);
//                        }
//                        else
//                        {
//                            string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
//                            Cash_check.Requisite1260 requisite1260;

//                            if (check.verifyCDN.TryGetValue(mark, out requisite1260))
//                            {
//                                fptr.setParam(1262, requisite1260.req1262);
//                                fptr.setParam(1263, requisite1260.req1263);
//                                fptr.setParam(1264, requisite1260.req1264);
//                                fptr.setParam(1265, requisite1260.req1265);
//                                fptr.utilFormTlv();
//                                byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                                fptr.setParam(1260, industryInfo);
//                            }

//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//                            if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2))
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//                            }
//                            else if (check.CheckType.SelectedIndex == 1)
//                            {
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
//                            }
//                            uint result_check = 0;
//                            if (check.cdn_markers_result_check.ContainsKey(mark))
//                            {
//                                result_check = check.cdn_markers_result_check[mark];
//                            }
//                            else
//                            {
//                                await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка маркировки", check);
//                            }

//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
//                        }
//                    }
//                    else
//                    {
//                        fptr.setParam(1212, 2);
//                    }

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
//                    if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
//                    {
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
//                    }
//                    else
//                    {
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
//                    }
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));

//                    if (ndsIp == 0)
//                    {
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
//                    }
//                    else if (ndsIp == 5)
//                    {
//                        if (productItem.IsSertificate)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT105); // аванс: НДС из суммы 5/105
//                        }
//                        else
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
//                        }
//                    }
//                    else if (ndsIp == 7)
//                    {
//                        if (productItem.IsSertificate)
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT107); // аванс: НДС из суммы 7/107
//                        }
//                        else
//                        {
//                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
//                        }
//                    }

//                    if (check.CheckType.SelectedIndex == 0)
//                    {
//                        //if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))
//                        if (productItem.IsSertificate)
//                        {
//                            fptr.setParam(1214, 3);
//                        }
//                        else
//                        {
//                            fptr.setParam(1214, 4);
//                        }
//                    }

//                    fptr.registration();
//                    if (fptr.errorCode() > 0)
//                    {
//                        await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//                            "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        error = true;
//                        fptr.cancelReceipt();
//                        MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//                            "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                        break;
//                    }
//                }

//                // Защита от изменения суммы чека во время печати (как в первом методе)
//                if (check.LastPaymentSnapshot != null)
//                {
//                    decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
//                    if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
//                    {
//                        await MessageBoxHelper.Show(
//                            "Ошибка целостности данных!\n" +
//                            $"Сумма чека ({checkTotalSum}) не совпадает с данными оплаты ({check.LastPaymentSnapshot.TotalSumAtDiscount}).\n" +
//                            "Печать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        fptr.cancelReceipt();
//                        return false;
//                    }
//                }

//                // === ИСПРАВЛЕННАЯ ЛОГИКА РЕГИСТРАЦИИ ИТОГА ===
//                decimal currentVariantSum = 0;

//                // 1. Считаем сумму только для текущего варианта чека
//                foreach (ProductItem productItem in check._productsData)
//                {
//                    bool isMarked = productItem.Mark.Trim().Length > 14;

//                    if (variant == 0 && !isMarked) // Немаркированный
//                    {
//                        currentVariantSum += productItem.SumAtDiscount;
//                    }
//                    else if (variant == 1 && isMarked) // Маркированный
//                    {
//                        currentVariantSum += productItem.SumAtDiscount;
//                    }
//                }

//                // Регистрация итога
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)currentVariantSum);

//                fptr.receiptTotal();

//                double[] get_result_payment = check.get_summ1_systemtaxation3(variant);
//                if (get_result_payment[0] != 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[0]);
//                    fptr.payment();
//                }
//                if (get_result_payment[1] != 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
//                    fptr.payment();
//                }
//                if (get_result_payment[2] != 0)
//                {
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[2]);
//                    fptr.payment();
//                }
//                string s = "";
//                if (check.CheckType.SelectedIndex == 0)
//                {
//                    if (check.Discount != 0)
//                    {
//                        s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. ";
//                        fptr.beginNonfiscalDocument();

//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//                        fptr.printText();

//                        if (check.client.Tag != null)
//                        {
//                            if (check.client.Tag == check.user.Tag)
//                            {
//                                s = "ДК: стандартная скидка";
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                                fptr.printText();
//                            }
//                            else
//                            {
//                                s = "ДК: " + check.client.Tag.ToString();
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                                fptr.printText();
//                            }
//                        }
//                    }
//                }

//                s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//                fptr.printText();
//                await print_fiscal_advertisement(fptr);

//                fptr.setParam(1085, "NumCheckShop");
//                fptr.setParam(1086, s);
//                fptr.utilFormTlv();
//                byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//                fptr.setNonPrintableParam(1084, userAttribute);

//                // Закрытие чека
//                if (fptr.errorCode() > 0)
//                {
//                    await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//                        "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                    error = true;
//                    fptr.cancelReceipt();
//                    return false;
//                }
//                else
//                {
//                    fptr.closeReceipt();
//                }

//                while (fptr.checkDocumentClosed() < 0)
//                {
//                    await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                    if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error) == MessageBoxResult.Yes)
//                    {
//                        continue;
//                    }
//                    else
//                    {
//                        error = true;
//                        break;
//                    }
//                }

//                if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
//                {
//                    fptr.cancelReceipt();
//                    return false;
//                }

//                if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
//                {
//                    while (fptr.continuePrint() < 0)
//                    {
//                        await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                        MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//                        continue;
//                    }
//                }

//                if (!error)
//                {
//                    if (check.Extra)
//                    {
//                        MainStaticClass.its_print(check.numdoc.ToString());
//                    }
//                    else
//                    {                        
//                        check.its_print_p(variant);
//                    }

//                    if (variant == 0)
//                    {
//                        check.closing = false;
//                    }
//                    return true;
//                }
//                else
//                {
//                    await MessageBoxHelper.Show("При печати чека произошли ошибки,печать чека будет отменена", "Печать чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//                    fptr.cancelReceipt();
//                    return false;
//                }
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.write_event_in_log($"FATAL PRINT ERROR (variant {variant}): {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
//                return false;
//            }
//            finally
//            {
//                // ═══════════════════════════════════════════════════
//                // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
//                // ═══════════════════════════════════════════════════
//                lock (_currentlyPrintingDocs)
//                {
//                    _currentlyPrintingDocs.Remove(docKey);
//                }
//            }
//        }



//        //public async Task print_sell_2_3_or_return_sell(Cash_check check, int variant)
//        //{

//        //    bool error = false;

//        //    IFptr fptr = MainStaticClass.FPTR;            
//        //    if (!fptr.isOpened())
//        //    {
//        //        fptr.open();
//        //    }

//        //    if (!check.print_promo_picture)
//        //    {
//        //        await get_actions_num_doc(check);//Печать акционных картинок
//        //        check.print_promo_picture = true;
//        //    }

//        //    //fptr.setParam(1021, MainStaticClass.Cash_Operator);
//        //    //fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//        //    //fptr.operatorLogin();


//        //    //print_terminal_check(fptr, check);
//        //    //if (variant == 0)
//        //    //{
//        //    //    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
//        //    //    MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //    //}
//        //    //else if (variant == 1)
//        //    //{
//        //    //    if (MainStaticClass.SystemTaxation == 3)
//        //    //    {
//        //    //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
//        //    //        MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //    //    }
//        //    //    else if (MainStaticClass.SystemTaxation == 5)
//        //    //    {
//        //    //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
//        //    //        MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //    //    }                
//        //    //}
//        //    //else
//        //    //{
//        //    //    MessageBox.Show("В печать не передан или передан не верный вариант, печать невозможна");
//        //    //    return;
//        //    //}


//        //    if (variant == 0)
//        //    {
//        //        //if (check.to_print_certainly == 1)
//        //        //{
//        //        //    MainStaticClass.delete_document_wil_be_printed(check.numdoc.ToString(), variant);
//        //        //}

//        //        //if (MainStaticClass.get_document_wil_be_printed(check.numdoc.ToString()) != 0)
//        //        //{
//        //        //    MessageBox.Show("Этот чек уже был успешно отправлен на печать");
//        //        //    return;
//        //        //}
//        //        //здесь проверяем есть ли строки
//        //        int count_string = 0;
//        //        foreach (ProductItem productItem in check._productsData)
//        //        {
//        //            if (productItem.Mark.Trim().Length <= 14)
//        //            {
//        //                count_string++;
//        //            }
//        //        }
//        //        if (count_string == 0)
//        //        {
//        //            //здесь необходимо поставить флаг распечатан
//        //            check.its_print_p(variant);
//        //            check.closing = false; 
//        //            //check.Close();//0 так получилось печатается последним ь.е. без маркировки и тогда если нет таких позиций чек надо закрыть 
//        //            return;
//        //        }

//        //    }
//        //    else if (variant == 1)
//        //    {
//        //        fptr.openDrawer();

//        //        int count_string = 0;
//        //        foreach (ProductItem productItem in check._productsData)
//        //        {
//        //            if (productItem.Mark.Trim().Length > 14)
//        //            {
//        //                count_string++;
//        //            }
//        //        }
//        //        if (count_string == 0)
//        //        {
//        //            //здесь необходимо поставить флаг распечатан
//        //            check.its_print_p(variant);                
//        //            return;
//        //        }

//        //        if (check.check_type.SelectedIndex == 1 || check.check_type.SelectedIndex == 2 || check.reopened)//для возвратов и красных чеков старая схема
//        //        {
//        //            //здесь необходимо выполнить запрос на cdn
//        //            ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

//        //            fptr.clearMarkingCodeValidationResult();
//        //            check.cdn_markers_result_check.Clear();//если мы здесь предыдущие проверки очищаем
//        //            foreach (ProductItem productItem in check._productsData)
//        //            {
//        //                if (productItem.Mark.Trim().Length > 14)
//        //                {
//        //                    string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
//        //                    string tovarCode = productItem.Code.ToString().Trim();
//        //                    productData = await InventoryManager.FindProductAsync(tovarCode, check);
//        //                    if (productData.IsEmpty())
//        //                    {
//        //                        await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode, "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);                                
//        //                        error = true;
//        //                        break;
//        //                    }

//        //                    if (productData.IsCDNCheck())
//        //                    {
//        //                        if (!await MainStaticClass.cdn_check(productData, marking_code, check))
//        //                        {
//        //                            error = true;
//        //                        }
//        //                    }                            

//        //                    bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(), check.cdn_markers_result_check, check.check_type.SelectedIndex);
//        //                    if (!result_check_mark)
//        //                    {
//        //                        error = true;
//        //                    }
//        //                }
//        //            }
//        //        }
//        //    }

//        //    if (error)
//        //    {
//        //        return;
//        //    }


//        //    fptr.setParam(1021, MainStaticClass.Cash_Operator);
//        //    fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//        //    fptr.operatorLogin();

//        //    print_terminal_check(fptr, check);

//        //    if (check.check_type.SelectedIndex == 0)// || (check.check_type.SelectedIndex == 2))
//        //    {
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//        //    }
//        //    else if (check.check_type.SelectedIndex == 1)
//        //    {
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
//        //    }
//        //    else if (check.check_type.SelectedIndex == 2)
//        //    {
//        //        ////fptr.setParam(1177, "Служебная записка");
//        //        //fptr.setParam(1178, check.sale_date);//Дата продажи
//        //        //if (check.tax_order.Trim().Length != 0)
//        //        //{
//        //        //    fptr.setParam(1179, check.tax_order);//Номер предписания
//        //        //}

//        //        //fptr.utilFormTlv();
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

//        //        //byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //        //if (check.tax_order == "")
//        //        //{
//        //        //    fptr.setParam(1173, 0);
//        //        //}
//        //        //else
//        //        //{
//        //        //    fptr.setParam(1173, 1);
//        //        //}
//        //        ////fptr.setParam(1174, correctionInfo);

//        //        //fptr.setParam(1177, "Служебная записка");
//        //        fptr.setParam(1178, check.sale_date);//Дата продажи
//        //                                             //if (check.tax_order.Trim().Length != 0)
//        //                                             //{
//        //                                             //fptr.setParam(1179, check.tax_order);//Номер предписания
//        //        fptr.setParam(1179, "0");//Номер предписания
//        //                                 //}

//        //        //fptr.setParam(1179, "2.15-15/00373 от 12.01.2024");//Номер предписания

//        //        //fptr.setParam(1179, "2.15-15/00373 от 12.01.2024");//Номер предписания
//        //        fptr.utilFormTlv();

//        //        byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //        fptr.setParam(1174, correctionInfo);

//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

//        //        if (check.tax_order == "")
//        //        {
//        //            fptr.setParam(1173, 0);
//        //        }
//        //        else
//        //        {
//        //            fptr.setParam(1173, 1);
//        //        }

//        //    }

//        //    // bool closing = false;

//        //    // Открытие чека (с передачей телефона получателя)
//        //    //if (check.check_type.SelectedIndex == 0)
//        //    //{
//        //    //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
//        //    //}
//        //    //else
//        //    //{
//        //    //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
//        //    //}

//        //    //fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);

//        //    if (check.txtB_email_telephone.Text != null)
//        //    {
//        //        if (check.txtB_email_telephone.Text.Trim().Length > 0)
//        //        {
//        //            fptr.setParam(1008, check.txtB_email_telephone.Text);
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
//        //        }

//        //        if ((check.txtB_inn.Text.Trim().Length > 0) && (check.txtB_name.Text.Trim().Length > 0))
//        //        {
//        //            fptr.setParam(1228, check.txtB_inn.Text);
//        //            fptr.setParam(1227, check.txtB_name.Text);
//        //        }
//        //    }

//        //    if (variant == 0)
//        //    {
//        //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
//        //        MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //    }
//        //    else if (variant == 1)
//        //    {
//        //        if (MainStaticClass.SystemTaxation == 3)
//        //        {
//        //            fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
//        //            MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //        }
//        //        else if (MainStaticClass.SystemTaxation == 5)
//        //        {
//        //            fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
//        //            MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
//        //        }
//        //    }
//        //    else
//        //    {
//        //        await MessageBoxHelper.Show("В печать не передан или передан не верный вариант, печать невозможна");
//        //        return;
//        //    }


//        //    //fptr.closeReceipt();//.cancelReceipt();//
//        //    if (fptr.openReceipt() != 0)
//        //    {
//        //        await MessageBoxHelper.Show(string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
//        //                "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
//        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //        //fptr.close();
//        //        if (fptr.errorCode() == 82)
//        //        {
//        //            fptr.cancelReceipt();
//        //            await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error,check);
//        //        }
//        //        return;
//        //    }



//        //    foreach (ProductItem productItem in check._productsData)
//        //    {

//        //        if (variant == 0)
//        //        {
//        //            if (productItem.Mark.Trim().Length > 14)
//        //            {
//        //                continue;
//        //            }
//        //        }
//        //        else if (variant == 1)
//        //        {
//        //            if (productItem.Mark.Trim().Length < 14)
//        //            {
//        //                continue;
//        //            }
//        //        }

//        //        if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
//        //        {
//        //            if (productItem.Mark.Trim().Length <= 14)//код маркировки не заполнен
//        //            {
//        //                fptr.setParam(1212, 32);
//        //            }
//        //            else
//        //            {

//        //                //if (!cdn_check(lvi.SubItems[0].Text.Trim(), check.numdoc.ToString()))
//        //                //{
//        //                //string marker_code = lvi.SubItems[14].Text.Trim().Replace("vasya2021", "'");
//        //                //byte[] textAsBytes = System.Text.Encoding.Default.GetBytes(marker_code);
//        //                //string mark = Convert.ToBase64String(textAsBytes);
//        //                string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
//        //                Cash_check.Requisite1260 requisite1260;

//        //                if (check.verifyCDN.TryGetValue(mark, out requisite1260))
//        //                {
//        //                    fptr.setParam(1262, requisite1260.req1262);
//        //                    fptr.setParam(1263, requisite1260.req1263);
//        //                    fptr.setParam(1264, requisite1260.req1264);
//        //                    fptr.setParam(1265, requisite1260.req1265);
//        //                    fptr.utilFormTlv();
//        //                    byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //                    fptr.setParam(1260, industryInfo);
//        //                    //fptr.setParam(1011, AtolConstants.LIBFPTR_TIME_ZONE_2);
//        //                }

//        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//        //                //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//        //                if ((check.check_type.SelectedIndex == 0) || (check.check_type.SelectedIndex == 2))
//        //                {
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//        //                }
//        //                else if (check.check_type.SelectedIndex == 1)
//        //                {
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
//        //                }
//        //                uint result_check = 0;
//        //                if (check.cdn_markers_result_check.ContainsKey(mark))
//        //                {
//        //                    result_check = check.cdn_markers_result_check[mark];
//        //                }
//        //                else
//        //                {
//        //                    await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных","Проверка маркировки",check);
//        //                }

//        //                //Cash_check.Requisite1260 requisite1260;

//        //                //if (check.verifyCDN.TryGetValue(mark, out requisite1260))
//        //                //{
//        //                //    fptr.setParam(1262, requisite1260.req1262);
//        //                //    fptr.setParam(1263, requisite1260.req1263);
//        //                //    fptr.setParam(1264, requisite1260.req1264);
//        //                //    fptr.setParam(1265, requisite1260.req1265);
//        //                //    fptr.utilFormTlv();
//        //                //    byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //                //    fptr.setParam(1260, industryInfo);
//        //                //}

//        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
//        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
//        //                //}
//        //            }
//        //        }
//        //        else
//        //        {
//        //            fptr.setParam(1212, 2);//подакцизный товар
//        //        }

//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
//        //        if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
//        //        {
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
//        //        }
//        //        else
//        //        {
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
//        //        }
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));

//        //        if (await MainStaticClass.GetNdsIp(check) == 0)
//        //        {
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
//        //        }
//        //        else if (await MainStaticClass.GetNdsIp(check) == 1)
//        //        {
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
//        //        }
//        //        else if (await MainStaticClass.GetNdsIp(check) == 2)
//        //        {
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
//        //        }

//        //        //Проверка на сертификат
//        //        if (check.check_type.SelectedIndex == 0)
//        //        {
//        //            if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))
//        //            {
//        //                fptr.setParam(1214, 3);
//        //            }
//        //            else
//        //            {
//        //                fptr.setParam(1214, 4);
//        //            }
//        //        }

//        //        fptr.registration();
//        //        if (fptr.errorCode() > 0)
//        //        {
//        //            await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//        //                "\r\n " + fptr.errorDescription().ToString(),"Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error, check);
//        //            error = true;
//        //            fptr.cancelReceipt();
//        //            MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//        //                "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //            //fptr.resetError();
//        //            break;
//        //        }
//        //    }

//        //    // Регистрация итога (отбрасываем копейки)
//        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)check.calculation_of_the_sum_of_the_document());
//        //    fptr.receiptTotal();

//        //    double[] get_result_payment = check.get_summ1_systemtaxation3(variant);//MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString());
//        //    if (get_result_payment[0] != 0)//Наличные
//        //    {
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[0]);
//        //        fptr.payment();
//        //    }
//        //    if (get_result_payment[1] != 0)
//        //    {
//        //        //так было раньше
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
//        //        //fptr.payment();

//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
//        //        fptr.payment();

//        //        ////Это новое добавлено для безналичной оплаты
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ADD_INFO);
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_PAYMENT_METHOD, 0);
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_ID, "123");
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_ADD_INFO, "Сведения");
//        //        //fptr.payment();
//        //    }
//        //    if (get_result_payment[2] != 0)
//        //    {
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
//        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[2]);
//        //        fptr.payment();
//        //    }
//        //    string s = "";
//        //    if (check.check_type.SelectedIndex == 0)//это продажа
//        //    {
//        //        if (check.Discount != 0)
//        //        {
//        //            //s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. " + MainStaticClass.get_currency();
//        //            s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. ";
//        //            fptr.beginNonfiscalDocument();

//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//        //            fptr.printText();

//        //            if (check.client.Tag != null)
//        //            {
//        //                if (check.client.Tag == check.user.Tag)
//        //                {
//        //                    s = "ДК: стандартная скидка";
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//        //                    fptr.printText();
//        //                }
//        //                else
//        //                {
//        //                    s = "ДК: " + check.client.Tag.ToString();
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//        //                    fptr.printText();
//        //                }
//        //            }
//        //        }
//        //    }

//        //    s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();// +" кассир " + this.cashier;
//        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
//        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
//        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
//        //    fptr.printText();
//        //    await print_fiscal_advertisement(fptr);

//        //    fptr.setParam(1085, "NumCheckShop");
//        //    fptr.setParam(1086, s);
//        //    fptr.utilFormTlv();
//        //    byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
//        //    fptr.setNonPrintableParam(1084, userAttribute);




//        //    // Закрытие чека
//        //    if (fptr.errorCode() > 0)
//        //    {
//        //        await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
//        //            "\r\n " + fptr.errorDescription().ToString(),"Ошибка при печати",MessageBoxButton.OK,MessageBoxType.Error, check);
//        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //        error = true;
//        //        fptr.cancelReceipt();
//        //        return;
//        //    }
//        //    else
//        //    {
//        //        //print_promo();
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_SCALE_PERCENT, 150);

//        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, "C:\\2025-05-13_10-30.png");
//        //        //fptr.printPicture();
//        //        //if (!check.print_promo_picture)
//        //        //{
//        //        //    get_actions_num_doc(check);//Печать акционных картинок
//        //        //    check.print_promo_picture = true;
//        //        //}

//        //        fptr.closeReceipt();
//        //    }

//        //    while (fptr.checkDocumentClosed() < 0)
//        //    {
//        //        // Не удалось проверить состояние документа. Вывести пользователю текст ошибки, попросить устранить неполадку и повторить запрос
//        //        await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ",MessageBoxButton.OK,MessageBoxType.Error, check);
//        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //        if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error) == MessageBoxResult.Yes)
//        //        {
//        //            continue;
//        //        }
//        //        else
//        //        {
//        //            error = true;
//        //            break;
//        //        }
//        //    }

//        //    if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
//        //    {
//        //        // Документ не закрылся. Требуется его отменить (если это чек) и сформировать заново
//        //        fptr.cancelReceipt();
//        //        //fptr.close();
//        //        return;
//        //    }

//        //    if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
//        //    {
//        //        // Можно сразу вызвать метод для того чтобы допечатать документ и он завершится с ошибкой, если это невозможно
//        //        while (fptr.continuePrint() < 0)
//        //        {
//        //            // Если не удалось допечатать документ - показать пользователю ошибку и попробовать еще раз.
//        //            await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()),"Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error, check);
//        //            MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
//        //            continue;
//        //        }
//        //    }

//        //    if (!error)
//        //    {

//        //        check.its_print_p(variant);
//        //        if (variant == 0)
//        //        {
//        //            //check.Close();//0 так получилось печатается последним
//        //            check.closing = false;
//        //        }
//        //    }
//        //    else
//        //    {
//        //        await MessageBoxHelper.Show("При печати чека произошли ошибки,печать чека будет отменена", "Печать чека",MessageBoxButton.OK,MessageBoxType.Error, check);
//        //        fptr.cancelReceipt();
//        //    }
//        //}

//        /// <summary>
//        /// Добавляет новую запись в таблицу picture_number_in_f_r.
//        /// </summary>
//        /// <param name="idFR">Значение id_f_r</param>
//        /// <param name="objectType">Значение object_type</param>
//        /// <param name="idObject">Значение id_object</param>
//        /// <returns>
//        /// 1, если запись успешно добавлена,
//        /// -1 в случае ошибки.
//        /// </returns>
//        public async Task<int> InsertRecordPictureNumber(int idFR, short objectType, int idObject)
//        {
//            // SQL-запрос для вставки новой записи
//            string query = @"
//        INSERT INTO picture_number_in_f_r (id_f_r, object_type, id_object)
//        VALUES (@idFR, @objectType, @idObject);";

//            try
//            {
//                // Открываем соединение с базой данных
//                using (var connection = MainStaticClass.NpgsqlConn())
//                {
//                    connection.Open();

//                    // Создаем команду с параметрами
//                    using (var command = new NpgsqlCommand(query, connection))
//                    {
//                        // Добавляем параметры
//                        command.Parameters.AddWithValue("idFR", idFR);
//                        command.Parameters.AddWithValue("objectType", objectType);
//                        command.Parameters.AddWithValue("idObject", idObject);

//                        // Выполняем запрос
//                        int rowsAffected = command.ExecuteNonQuery();

//                        // Если хотя бы одна строка была добавлена, возвращаем 1
//                        return rowsAffected > 0 ? 1 : -1;
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                // Логируем ошибку
//                await MessageBoxHelper.Show($"Ошибка при добавлении записи в таблицу: {ex.Message}");
//                return -1; // Возвращаем -1 в случае ошибки
//            }
//        }


//        //// <summary>
//        /// Проверяет, существует ли запись в таблице picture_number_in_f_r по заданным id_object и object_type.
//        /// </summary>
//        /// <param name="idObject">Значение id_object</param>
//        /// <param name="objectType">Значение object_type</param>
//        /// <returns>
//        /// id_f_r, если запись существует,
//        /// 0, если записи нет,
//        /// -1 в случае ошибки.
//        /// </returns>
//        public async Task<int> CheckRecordExists(int idObject, short objectType)
//        {
//            // SQL-запрос для получения id_f_r
//            string query = @"
//        SELECT id_f_r
//        FROM picture_number_in_f_r
//        WHERE id_object = @idObject AND object_type = @objectType;";

//            try
//            {
//                // Открываем соединение с базой данных
//                using (var connection = MainStaticClass.NpgsqlConn())
//                {
//                    connection.Open();

//                    // Создаем команду с параметрами
//                    using (var command = new NpgsqlCommand(query, connection))
//                    {
//                        // Добавляем параметры
//                        command.Parameters.AddWithValue("idObject", idObject);
//                        command.Parameters.AddWithValue("objectType", objectType);

//                        // Выполняем запрос и получаем результат
//                        var result = command.ExecuteScalar();

//                        // Если результат не null, значит запись существует
//                        if (result != null && result != DBNull.Value)
//                        {
//                            // Преобразуем результат в int (id_f_r)
//                            return Convert.ToInt32(result);
//                        }

//                        // Если результат null, значит записи нет
//                        return 0;
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                // Логируем ошибку
//                await MessageBoxHelper.Show($"Ошибка при проверке соответствия записи в бд: {ex.Message}");
//                return -1; // Возвращаем -1 в случае ошибки
//            }
//        }


//        private void print_picture(string hex_string, string action_num_doc)
//        {
//            IFptr fptr = MainStaticClass.FPTR;
//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }

//            try
//            {
//                // Защита от пустых данных
//                if (string.IsNullOrWhiteSpace(hex_string))
//                {
//                    return;
//                }

//                byte[] byteArray = Convert.FromBase64String(hex_string);

//                // Гарантируем, что папка существует
//                string picturesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures2");
//                if (!Directory.Exists(picturesDir))
//                {
//                    Directory.CreateDirectory(picturesDir);
//                }

//                string outputFilePath = Path.Combine(picturesDir, $"A{action_num_doc}_picture.png");

//                // Лучше перезаписывать файл всегда, чтобы избежать ситуации, 
//                // когда на диске лежит поврежденный файл от прошлой неудачной записи
//                System.IO.File.WriteAllBytes(outputFilePath, byteArray);

//                fptr.beginNonfiscalDocument();

//                // Если не удалось даже открыть нефискальный документ - отменяем всё и выходим
//                if (fptr.errorCode() != 0)
//                {
//                    MainStaticClass.WriteRecordErrorLog(
//                        $"Не удалось открыть нефискальный документ для картинки. Код: {fptr.errorCode()}",
//                        "print_picture", 0, MainStaticClass.CashDeskNumber, $"Акция {action_num_doc}");
//                    try { fptr.cancelReceipt(); } catch { }
//                    return;
//                }
//                //outputFilePath = @"D:\Диск D\Last Cash8\Cash8\Cash8\bin\Debug\Pictures2\A87546_picture.png";
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, outputFilePath);

//                fptr.printPicture();

//                if (fptr.errorCode() != 0)
//                {
//                    MainStaticClass.WriteRecordErrorLog(
//                        $"Номер акции {action_num_doc}\r\nКод: {fptr.errorCode()}, Описание: {fptr.errorDescription()}",
//                        "print_picture", 0, MainStaticClass.CashDeskNumber, "Ошибка при печати акционной картинки");

//                    // ✅ КЛЮЧЕВОЕ ИСПРАВЛЕНИЕ: 
//                    // Мы ОБЯЗАНЫ закрыть нефискальный документ! Иначе ФР зависнет.
//                    // Но чтобы не тратить бумагу, отключаем печать подвала (footer).
//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
//                    fptr.endNonfiscalDocument();

//                    return;
//                }

//                // Но чтобы не тратить бумагу, отключаем печать подвала (footer).
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
//                // Если всё прошло успешно — закрываем документ нормально (с подвалом)
//                fptr.endNonfiscalDocument();
//            }
//            catch (Exception ex)
//            {
//                MainStaticClass.WriteRecordErrorLog(
//                    ex, 0, MainStaticClass.CashDeskNumber,
//                    $"Исключение при печати картинки акции {action_num_doc}");

//                // Экстренная очистка ФР при непредвиденном исключении
//                try { fptr.cancelReceipt(); } catch { }
//            }
//        }


//        private async Task get_actions_num_doc(Cash_check check)
//        {
//            List<string> numDocsAction = new List<string>();

//            foreach (int action_num_doc in check.action_num_doc)
//            {
//                numDocsAction.Add(action_num_doc.ToString());
//            }

//            if (numDocsAction.Count > 0)
//            {
//                await print_pictures(numDocsAction);
//            }
//        }

//        public async Task print_pictures(List<string> numDocsAction)
//        {
//            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
//            {
//                try
//                {
//                    conn.Open();
//                    foreach (var item in numDocsAction)
//                    {
//                        string query = "SELECT picture FROM public.action_header WHERE num_doc=" + item;
//                        NpgsqlCommand command = new NpgsqlCommand(query, conn);
//                        var result = command.ExecuteScalar();

//                        if (result == null || result == DBNull.Value) continue;

//                        string hex_string = result.ToString();
//                        if (!string.IsNullOrWhiteSpace(hex_string))
//                        {
//                            // ✅ Просто вызываем print_picture. 
//                            // Внутри она сама проглотит ошибку 155 и отменит свой документ.
//                            // Остальные картинки будут печататься.
//                            print_picture(hex_string, item);
//                        }
//                    }
//                }
//                catch (NpgsqlException ex)
//                {
//                    await MessageBoxHelper.Show($"Ошибка базы данных при получении картинок: {ex.Message}");
//                }
//                catch (Exception ex)
//                {
//                    await MessageBoxHelper.Show($"Произошла ошибка: {ex.Message}");
//                }
//            }
//        }

//        private void start_and_restart_beginMarkingCodeValidation(string mark, int check_type)
//        {
//            IFptr fptr = MainStaticClass.FPTR;

//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }

//            // Запускаем проверку КМ
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//            //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_FOR_SALE);
//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);

//            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);

//            if (check_type == 0)
//            {
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);//LIBFPTR_MES_PIECE_SOLD
//            }
//            else if (check_type == 1)
//            {
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
//            }

//            fptr.beginMarkingCodeValidation();
//            if (fptr.errorCode() == 401)//процедура проверки кода уже запущена 
//            {
//                fptr.cancelMarkingCodeValidation();//прерываем ее и пробуем снова 
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
//                //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_FOR_SALE);                
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
//                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);

//                fptr.beginMarkingCodeValidation();
//            }
//        }

//        public async Task CheckTaxationTypes(Window owner)
//        {
//            uint taxationTypes = 0;
//            try
//            {
//                // ✅ РЕШЕНИЕ: Выносим тяжелое общение с драйвером АТОЛ в фоновый поток!
//                // Чтобы UI не зависал, пока касса "думает"
//                taxationTypes = await Task.Run(() =>
//                {
//                    IFptr fptr = MainStaticClass.FPTR;

//                    if (!fptr.isOpened())
//                    {
//                        fptr.open();
//                    }

//                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_REG_INFO);
//                    fptr.fnQueryData();

//                    if (fptr.errorCode() != 0)
//                    {
//                        throw new Exception(fptr.errorDescription().ToString());
//                    }

//                    return fptr.getParamInt(1062);
//                });

//                // ✅ Даем UI-потоку обработать накопившиеся события после ожидания Task.Run
//                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

//                var taxationMapping = new Dictionary<uint, int>
//                {
//                    { 1, 1 },   // ОСН
//                    { 4, 2 },   // УСН Доходы - Расходы
//                    { 36, 3 },  // (УСНДоходы - Расходы) + Патент
//                    { 2, 4 },   // УСН Доходы
//                    { 34, 5 }   // УСНДоходы + Патент            
//                };

//                if (taxationMapping.TryGetValue(taxationTypes, out int expectedSystemTaxation) || (taxationTypes == 32))
//                {
//                    if (MainStaticClass.SystemTaxation != expectedSystemTaxation)
//                    {
//                        await ShowTaxationMismatchMessage(taxationTypes, MainStaticClass.SystemTaxation, owner);
//                    }
//                }
//                else
//                {
//                    await MessageBoxHelper.Show("Неизвестная система налогообложения в фискальном регистраторе. Свяжитесь с бухгалтерией.", "Проверка системы налогообложения", owner);
//                }
//            }
//            catch (Exception ex)
//            {
//                // ✅ Тоже добавим пропуск очереди перед показом ошибки
//                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
//                await MessageBoxHelper.Show("Произошла ошибка при проверке системы налогообложения. Свяжитесь с поддержкой. " + ex.Message, "Проверка системы налогообложения", owner);
//            }
//        }

//        private async Task ShowTaxationMismatchMessage(uint taxationTypes, int systemTaxationInProgram,Window owner)
//        {
//            // Описание систем налогообложения в ФР
//            var taxationDescriptionsFR = new Dictionary<uint, string>
//    {
//        { 1, "ОСН" },
//        { 4, "УСН Доходы - Расходы" },
//        { 36, "УСН Доходы - Расходы + Патент" },
//        { 2, "УСН Доходы" },
//        { 34, "УСН Доходы + Патент" },
//        { 32, "Патент" }
//    };

//            // Описание систем налогообложения в программе
//            var taxationDescriptionsProgram = new Dictionary<int, string>
//    {
//        { 1, "ОСН" },
//        { 2, "УСН Доходы - Расходы" },
//        { 3, "УСН Доходы - Расходы + Патент" },
//        { 4, "УСН Доходы" },
//        { 5, "УСН Доходы + Патент" }
//    };

//            // Получаем описание системы налогообложения в ФР
//            string frTaxationDescription = taxationDescriptionsFR.TryGetValue(taxationTypes, out var frDescription)
//                ? frDescription
//                : "Неизвестная система";

//            // Получаем описание системы налогообложения в программе
//            string programTaxationDescription = taxationDescriptionsProgram.TryGetValue(systemTaxationInProgram, out var programDescription)
//                ? programDescription
//                : "Неизвестная система";

//            // Формируем сообщение
//            string message = $"Система налогообложения в фискальном регистраторе: {frTaxationDescription}.\n" +
//                             $"Система налогообложения в программе: {programTaxationDescription}.\n" +
//                             "Вам необходимо связаться с бухгалтерией для устранения расхождения.";

//            await MessageBoxHelper.Show(message, "Проверка системы налогообложения",MessageBoxButton.OK,MessageBoxType.Error,  owner);
//        }


//        public async Task<bool> check_marking_code(string mark, string num_doc, Dictionary<string, uint> cdn_markers_result_check, int check_type)// ref Dictionary<string, uint> cdn_markers_result_check        
//        {
//            bool result = true;
//            IFptr fptr = MainStaticClass.FPTR;

//            if (!fptr.isOpened())
//            {
//                fptr.open();
//            }

//            mark = mark.Replace("vasya2021", "'");//На всякий случай

//            fptr.setParam(1021, MainStaticClass.Cash_Operator);
//            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
//            fptr.operatorLogin();

//            start_and_restart_beginMarkingCodeValidation(mark, check_type);

//            uint validationError = Convert.ToUInt16(fptr.errorCode());

//            if (validationError == 0)
//            {
//                while (true)
//                {
//                    fptr.getMarkingCodeValidationStatus();
//                    if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY))
//                    {
//                        if (fptr.errorCode() != 0)
//                        {
//                            validationError = Convert.ToUInt16(fptr.errorCode());
//                            MainStaticClass.write_cdn_log("PrintingUsingLibraries check_marking_code LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY 1", num_doc, mark, "4");
//                        }
//                        break;
//                    }
//                    if (fptr.errorCode() != 0)
//                    {
//                        validationError = Convert.ToUInt16(fptr.errorCode());
//                        MainStaticClass.write_cdn_log("PrintingUsingLibraries check_marking_code LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY 2", num_doc, mark, "4");
//                        break;
//                    }
//                }
//            }
//            if (validationError == 0)
//            {
//                validationError = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_ERROR);
//            }
//            if ((validationError != 0) && (validationError != 402) && (validationError != 421))
//            {
//                result = false;
//                string error_decription = "check_marking_code Код ошибки = " + validationError + ";\r\nОписание ошибки " + fptr.errorDescription() + ";\r\n" + fptr.getParamString(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_ERROR_DESCRIPTION);
//                await MessageBoxHelper.Show(error_decription, "Проверка кода маркировки",MessageBoxButton.OK, MessageBoxType.Error, MainStaticClass.MainWindow);
//                MainStaticClass.write_event_in_log(error_decription, "Документ", num_doc);
//                fptr.declineMarkingCode();
//                //check_validation_error_422(validationError);
//            }
//            else
//            {
//                // Подтверждаем реализацию товара с указанным КМ
//                uint validationResult = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT);
//                cdn_markers_result_check[mark] = validationResult;
//                fptr.acceptMarkingCode();
//            }

//            return result;
//        }
//    }
//}

using Atol.Drivers10.Fptr;
using Avalonia.Controls;
using Avalonia.Threading;
using Cash8Avalon;
using Npgsql;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static Cash8Avalon.Cash_check;
using static Cash8Avalon.LoadDataWebService;



//using System.Windows.Forms;
using AtolConstants = Atol.Drivers10.Fptr.Constants;


namespace Cash8Avalon
{
    class PrintingUsingLibraries
    {
        private static readonly HashSet<string> _currentlyPrintingDocs = new HashSet<string>();

        public void print_last_document()
        {
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_LAST_DOCUMENT);
            fptr.report();
            //if (MainStaticClass.GetVariantConnectFN == 1)
            //{
            //    fptr.close();
            //}
        }

        public string get_version()
        {
            string result = "";
            IFptr fptr = MainStaticClass.FPTR;
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            result = fptr.version();
            return result;
        }

        public async Task<bool> validate_date_time_with_fn(int minutes, Window owner)
        {
            bool result = true;
            IFptr fptr = MainStaticClass.FPTR;

            // "Магическое число" - максимальный порог, при котором мы еще доверяем компьютеру
            // и разрешаем автокорректировку. Если расхождение больше (например, села батарейка
            // на материнской плате и комп думает, что 2010 год) - время в ФР НЕ трогаем!
            const double MAX_ALLOWED_AUTOCORRECT_MINUTES = 15.0;

            // 1. Безопасное подключение
            if (!fptr.isOpened())
            {
                fptr.open();
                if (fptr.errorCode() != 0)
                {
                    if (owner != null)
                        await MessageBoxHelper.Show("Не удалось подключиться к ФР:\r\n" + fptr.errorDescription(),
                            "Ошибка связи с ФР", MessageBoxButton.OK, MessageBoxType.Error, owner);
                    return false;
                }
            }

            // 2. Получение времени из ФР
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_DATE_TIME);
            fptr.queryData();

            if (fptr.errorCode() != 0)
            {
                if (owner != null)
                    await MessageBoxHelper.Show(
                        "При проверке даты и времени в ФН произошла ошибка\r\n" + fptr.errorDescription(),
                        "Проверка даты и времени в фн", MessageBoxButton.OK, MessageBoxType.Error, owner);
                return false;
            }

            DateTime dateTime = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_DATE_TIME);

            // ВАЖНО: Используем TotalMinutes, чтобы учитывались и часы, и годы!
            double minutes_fr = Math.Abs((dateTime - DateTime.Now).TotalMinutes);

            // 3. Если расхождение СЛИШКОМ БОЛЬШОЕ (больше 15 минут / часов / лет)
            if (minutes_fr > MAX_ALLOWED_AUTOCORRECT_MINUTES)
            {
                MainStaticClass.write_event_in_log(
                    $"КРИТИЧЕСКОЕ расхождение времени ФР и ПК: {minutes_fr:F1} мин. Автокоррекция ОТМЕНЕНА (вероятно сбой времени на ПК)!",
                    "ФР", "0");

                if (owner != null)
                {
                    await MessageBoxHelper.Show(
                        $"У ВАС ОТЛИЧАЕТСЯ ВРЕМЯ МЕЖДУ КОМПЬЮТЕРОМ И ФИСКАЛЬНЫМ РЕГИСТРАТОРОМ НА {minutes_fr:F1} МИНУТ(Ы)!\r\n" +
                        "ВРЕМЯ АВТОМАТИЧЕСКИ НЕ ИСПРАВЛЕНО (возможно, сбилось время на компьютере).\r\n" +
                        "ОБЯЗАТЕЛЬНО ОБРАТИТЕСЬ В ИТ-ОТДЕЛ.\r\n\r\n" +
                        "После отправки заявки вы можете продолжить работу в обычном режиме.",
                        "ВНИМАНИЕ! Расхождение времени", MessageBoxButton.OK, MessageBoxType.Warning, owner);
                }

                return result; // Разрешаем работать, но время в ФР не трогали
            }

            // 4. Если расхождение НЕБОЛЬШОЕ (от параметра minutes до 15 минут)
            if (minutes_fr > minutes)
            {
                // Проверяем состояние смены
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHIFT_STATE);
                fptr.queryData();

                if (fptr.errorCode() != 0)
                {
                    if (owner != null)
                        await MessageBoxHelper.Show(
                            "Не удалось получить состояние смены ФР:\r\n" + fptr.errorDescription(), "Ошибка ФР",
                            MessageBoxButton.OK, MessageBoxType.Error, owner);
                    return false;
                }

                uint shiftState = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_SHIFT_STATE);

                // 4.1. Смена ЗАКРЫТА — Автоматическая корректировка
                if (shiftState == AtolConstants.LIBFPTR_SS_CLOSED)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATE_TIME, DateTime.Now);
                    fptr.writeDateTime();

                    if (fptr.errorCode() == 0)
                    {
                        MainStaticClass.write_event_in_log(
                            $"Время на ФР автоматически скорректировано. Рассинхрон был: {minutes_fr:F1} мин.", "ФР",
                            "0");
                        return result;
                    }
                    else
                    {
                        MainStaticClass.write_event_in_log(
                            $"ОШИБКА автокорректировки времени ФР: {fptr.errorDescription()}", "ФР ОШИБКА", "0");
                        if (owner != null)
                            await MessageBoxHelper.Show(
                                "Не удалось автоматически скорректировать время на ФР:\r\n" + fptr.errorDescription(),
                                "Ошибка ФР", MessageBoxButton.OK, MessageBoxType.Error, owner);
                        return false;
                    }
                }
                // 4.2. Смена ОТКРЫТА — Предупреждение кассира
                else
                {
                    MainStaticClass.write_event_in_log(
                        $"Расхождение времени ФР и ПК: {minutes_fr:F1} мин. Смена открыта, автокоррекция невозможна.",
                        "ФР", "0");

                    if (owner != null)
                    {
                        await MessageBoxHelper.Show(
                            $"Время в ФР отличается на {minutes_fr:F1} минут.\r\n\r\n" +
                            "Закройте смену, перезайдите в кассовую программу и, если необходимо, снова откройте смену.\r\n\r\n" +
                            "(Время скорректируется автоматически при закрытой смене)",
                            "Расхождение времени ФР", MessageBoxButton.OK, MessageBoxType.Warning, owner);
                    }

                    return result;
                }
            }

            // 5. Если расхождение МЕНЕЕ параметра minutes - всё в порядке, ничего не делаем
            return result;
        }

        public DateTime[] getLicenseStatus(Window owner)
        {
            try
            {
                IFptr fptr = MainStaticClass.FPTR;
                if (fptr == null)
                    return new DateTime[] { DateTime.MinValue, DateTime.MinValue };

                if (!fptr.isOpened())
                    fptr.open();

                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_LICENSE_ACTIVATED);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_LICENSE_NUMBER, 17);
                fptr.queryData();

                bool entered = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_LICENSE_ENTERED);
                DateTime dateFrom = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_LICENSE_VALID_FROM);
                DateTime dateUntil = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_LICENSE_VALID_UNTIL);

                if (!entered)
                {
                    dateFrom = DateTime.MinValue;
                    dateUntil = DateTime.MinValue;
                }

                return new DateTime[] { dateFrom, dateUntil };
            }
            catch (Exception ex)
            {
                // Логирование ошибки (например, с использованием NLog или другого логгера)
                // Log.Error(ex, "Ошибка при получении статуса лицензии");                
                return new DateTime[] { DateTime.MinValue, DateTime.MinValue };
            }
        }

        public async Task getShiftStatus(Window owner)
        {
            //Console.WriteLine("Перед проверкой системы налогообложения старт");
            IFptr fptr = MainStaticClass.FPTR;
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHIFT_STATE);
            fptr.queryData();
            uint state = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_SHIFT_STATE);

            if (state == AtolConstants.LIBFPTR_SS_EXPIRED)
            {
                if (owner != null)
                {
                    await MessageBox.Show(" Период открытой смены превысил 24 часа!\r\nСмена будет закрыта автоматически!\r\n" +
                        "В ИТ-отдел звонить не надо, если хотите кому-нибудь позвонить., звоните в бухгалтерию", "Проверка длительности смены", owner);
                    reportZ(owner);
                }
            }
        }

        public async Task<string> getFiscallInfo()
        {
            string fn_info = "";

            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }

            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_VALIDITY_DAYS);
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATE_TIME, DateTime.Now);
            fptr.fnQueryData();
            uint daysRemain = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_FN_DAYS_REMAIN);
            fn_info = "Ресурс ФН " + daysRemain.ToString() + " дней ";
            if (fptr.errorCode() != 0)
            {
                fn_info += "\r\n" + fptr.errorDescription();
                await MessageBox.Show("При получении иформации об ФН произошла ошибка \r\n" + fptr.errorDescription(), "getFiscallInfo", MessageBoxButton.OK, MessageBoxType.Error,
                    MainStaticClass.MainWindow);
            }

            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_FN_INFO);
            fptr.fnQueryData();

            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_NEED_REPLACEMENT))
            {
                fn_info += "\r\n" + "Требуется срочная замена ФН !!!";
            }
            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_RESOURCE_EXHAUSTED))
            {
                fn_info += "\r\n" + "Исчерпан ресурс ФН !!!";
            }
            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_MEMORY_OVERFLOW))
            {
                fn_info += "\r\n" + "Память ФН переполнена !!!";
            }
            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_OFD_TIMEOUT))
            {
                fn_info += "\r\n" + "Превышено время ожидания ответа от ОФД !!!";
            }
            if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_FN_CRITICAL_ERROR))
            {
                fn_info += "\r\n" + "Критическая ошибка ФН !!!";
            }

            //fptr.close();
            //if (MainStaticClass.GetVariantConnectFN == 1)
            //{
            //    fptr.close();
            //}

            return fn_info;
        }

        public async Task<string> ofdExchangeStatus()
        {
            string result = "0";

            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            //fptr.isOpened

            fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_OFD_EXCHANGE_STATUS);
            fptr.fnQueryData();

            uint exchangeStatus = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_OFD_EXCHANGE_STATUS);
            uint unsentCount = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_DOCUMENTS_COUNT);
            if (unsentCount > 0)
            {
                DateTime dateTime = fptr.getParamDateTime(AtolConstants.LIBFPTR_PARAM_DATE_TIME);
                result = "В ОФД Не отправлено документов " + unsentCount.ToString() + "\r\n" +
                               " начиная с даты " + dateTime.ToString("yyyy-MM-dd HH:mm:ss");

            }

            if (fptr.errorCode() != 0)
            {
                result += "\r\n" + fptr.errorDescription();
                await MessageBox.Show("При получении статуса обмена с офд произошла ошибка \r\n" + fptr.errorDescription(), "ofdExchangeStatus", MessageBoxButton.OK, MessageBoxType.Error,
                    MainStaticClass.MainWindow);
            }

            return result;
        }

        public async Task<string> getCasheSumm()
        {
            string result = "";
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();

            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_CASH_SUM);
            fptr.queryData();
            double cashSum = fptr.getParamDouble(AtolConstants.LIBFPTR_PARAM_SUM);
            if (fptr.errorCode() != 0)
            {
                await MessageBoxHelper.Show("При получении суммы наличных в кассе произошла ошибка  \r\n" + fptr.errorDescription(), "getCasheSumm", MessageBoxButton.OK, MessageBoxType.Error, MainStaticClass.MainWindow);
            }

            result = cashSum.ToString().Replace(",", ".");
            return result;
        }

        public async void cashOutcome(double sumCashOut)
        {
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, sumCashOut);

            if (fptr.cashOutcome() != 0)
            {
                await MessageBoxHelper.Show("Ошибка при инкасации  " + fptr.errorDescription(),
                    "Ошибка при инкасации", MessageBoxButton.OK, MessageBoxType.Error, MainStaticClass.MainWindow);
            }
            //fptr.close();
            //if (MainStaticClass.GetVariantConnectFN == 1)
            //{
            //    fptr.close();
            //}
        }

        public async void cashIncome(double sumCashIn)
        {
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, sumCashIn);
            if (fptr.cashIncome() != 0)
            {
                await MessageBoxHelper.Show("Ошибка при внесении  " + fptr.errorDescription(),
                    "Ошибка при внесении", MessageBoxButton.OK, MessageBoxType.Error, MainStaticClass.MainWindow);
            }
        }

#pragma warning disable CA1822
        public async void reportX()
        {
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_X);
            if (fptr.report() != 0)
            {
                await MessageBoxHelper.Show(string.Format("Ошибка при X отчете.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
                    "Ошибка при X отчете", MessageBoxButton.OK, MessageBoxType.Error, MainStaticClass.MainWindow);
            }
            //fptr.close();
            //if (MainStaticClass.GetVariantConnectFN == 1)
            //{
            //    fptr.close();
            //}
        }

        public async void reportZ(Window owner = null)
        {
            IFptr fptr = MainStaticClass.FPTR;
            //setConnectSetting(fptr);
            if (!fptr.isOpened())
            {
                fptr.open();
            }
            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_REPORT_TYPE, AtolConstants.LIBFPTR_RT_CLOSE_SHIFT);
            if (fptr.report() != 0)
            {
                if (owner != null)
                {
                    await MessageBoxHelper.Show(string.Format("Ошибка при закрытии смены.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
                        "Ошибка закрытия смены", MessageBoxButton.OK, MessageBoxType.Error, owner);
                }
            }
            //if (MainStaticClass.GetVariantConnectFN == 1)
            //{
            //    fptr.close();
            //}
            //fptr.close();
        }

        private void print_terminal_check(IFptr fptr, Cash_check check)
        {
            if (check.recharge_note != "")
            {
                fptr.beginNonfiscalDocument();
                string s = check.recharge_note.Replace("0xDF^^", "");
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                fptr.printText();
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
                fptr.endNonfiscalDocument();
                check.recharge_note = "";
            }
        }

        private async Task print_fiscal_advertisement(IFptr fptr, Window owner = null)
        {
            NpgsqlConnection conn = MainStaticClass.NpgsqlConn();
            string s = ""; //int length = 0;
            string hex_string = "";
            bool first_string = true;
            bool text_available = false;
            try
            {
                conn.Open();
                string query = "SELECT advertisement_text, picture,num_str  FROM advertisement order by num_str";
                NpgsqlCommand command = new NpgsqlCommand(query, conn);
                NpgsqlDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    s = reader["advertisement_text"].ToString();
                    hex_string = reader["picture"].ToString();
                    if (s != "")
                    {
                        text_available = true;
                        if (first_string)
                        {
                            first_string = false;
                            s = " * -*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*";
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);//печатать в конце чека
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                            fptr.printText();
                        }

                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                        fptr.printText();
                    }
                    else if (hex_string != "")
                    {
                        byte[] byteArray = Convert.FromBase64String(hex_string);

                        // Запись массива байтов в новый файл            
                        //string outputFilePath = Application.StartupPath + "\\Pictures2\\B" + reader["num_str"].ToString() + "_picture.png";//Префикс A  у файла значит что это акционный документ
                        string outputFilePath = Path.Combine(Environment.CurrentDirectory, "Pictures2", "B" + reader["num_str"].ToString() + "_picture.png");

                        if (!System.IO.File.Exists(outputFilePath))
                        {
                            System.IO.File.WriteAllBytes(outputFilePath, byteArray);
                        }

                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, outputFilePath);
                        fptr.printPicture();
                    }
                }
                if ((!first_string) && (text_available))
                {
                    s = " * -*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*-*";
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                    fptr.printText();
                }
                reader.Close();
                conn.Close();
            }
            catch (NpgsqlException ex)
            {
                await MessageBoxHelper.Show("Ошибки при выводе рекламного текста " + ex.Message,
                    "Ошибка при выводе рекламного текста", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
            }
            catch (Exception ex)
            {
                await MessageBoxHelper.Show("Ошибки при выводе рекламного текста " + ex.Message,
                    "Ошибка при выводе рекламного текста", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
            }
            finally
            {
                if (conn.State == ConnectionState.Open)
                {
                    conn.Close();
                }
            }

        }



        ///// <summary>
        ///// Печать чека продажи/возврата (единый чек)
        ///// </summary>
        ///// <param name="check">Объект чека</param>
        ///// <returns>true - печать успешна, false - произошла ошибка</returns>
        ///// <summary>
        ///// Печать чека продажи/возврата (единый чек)
        ///// </summary>
        public async Task<bool> print_sell_2_or_return_sell(Cash_check check)
        {
            // 1. Глобальная проверка объекта чека
            if (check == null)
            {
                MainStaticClass.write_event_in_log($"[print_sell_2_or_return_sell] CRITICAL: check object is NULL!", "PrintError", "0");
                return false;
            }

            string docKey = check.numdoc.ToString();
            bool alreadyPrinting;

            // ═══════════════════════════════════════════════════
            // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
            // ═══════════════════════════════════════════════════
            lock (_currentlyPrintingDocs)
            {
                alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
                if (!alreadyPrinting)
                {
                    _currentlyPrintingDocs.Add(docKey);
                }
            }

            if (alreadyPrinting)
            {
                MainStaticClass.write_event_in_log(
                    $"[ГВАРД] Попытка повторной печати документа {docKey}! Заблокировано.",
                    "PrintGuard", docKey);

                await MessageBoxHelper.Show(
                    "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
                    "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
                return false;
            }

            try
            {
                // ═══════════════════════════════════════════════════
                // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
                // ═══════════════════════════════════════════════════
                if (await check.ItcPrinted())
                {
                    MainStaticClass.write_event_in_log(
                        $"[ГВАРД] Чек {docKey} уже распечатан (its_print=true в БД)! Повторная печать отменена, возвращаем успех.",
                        "PrintGuard", docKey);

                    await MessageBoxHelper.Show(
                        "Этот чек УЖЕ БЫЛ РАСПЕЧАТАН ранее.",
                        "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);

                    return true; // Возвращаем TRUE! Чек напечатан, цель выполнена.
                }

                bool error = false;

                IFptr fptr = MainStaticClass.FPTR;
                if (!fptr.isOpened())
                {
                    fptr.open();
                }

                if (!await MainStaticClass.GetOfflineAsync())
                {
                    // Логика проверки маркировки для возвратов/коррекций
                    if (check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
                    {
                        ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

                        fptr.clearMarkingCodeValidationResult();
                        check.cdn_markers_result_check.Clear();
                        foreach (ProductItem productItem in check._productsData)
                        {
                            if (productItem.Mark.Trim().Length > 14)
                            {
                                string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
                                string tovarCode = productItem.Code.ToString().Trim();
                                productData = await InventoryManager.FindProductAsync(tovarCode, check);
                                if (productData.IsEmpty())
                                {
                                    await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode,
                                        "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
                                    error = true;
                                    break;
                                }

                                if (productData.IsCDNCheck())
                                {
                                    bool cdnOk = MainStaticClass.IncludedPiot
                                        ? await MainStaticClass.piot_cdn_check(productData, marking_code, check)
                                        : await MainStaticClass.cdn_check(productData, marking_code, check);
                                    if (!cdnOk)
                                    {
                                        error = true;
                                    }
                                }

                                bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(),
                                    check.cdn_markers_result_check, check.CheckType.SelectedIndex, check);
                                if (!result_check_mark)
                                {
                                    error = true;
                                }
                            }
                        }
                    }
                }

                if (error)
                {
                    return false;
                }

                fptr.setParam(1021, MainStaticClass.Cash_Operator);
                fptr.setParam(1203, MainStaticClass.CashOperatorInn);
                fptr.operatorLogin();

                print_terminal_check(fptr, check);

                // Открытие чека
                //if (check.check_type.SelectedIndex == 0)
                //{
                //    await get_actions_num_doc(check);
                //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
                //}
                // Открытие чека
                // Открытие чека
                if (check.CheckType.SelectedIndex == 0)
                {
                    // ✅ Печатаем картинки. Если там ошибка 155 (неверный формат), 
                    // она просто запишется в лог, ФР очистит буфер, и пойдет дальше.
                    await get_actions_num_doc(check);

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
                }
                else if (check.CheckType.SelectedIndex == 1)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
                }
                else if (check.CheckType.SelectedIndex == 2)
                {
                    fptr.setParam(1178, check.sale_date);
                    fptr.setParam(1179, "0");
                    fptr.utilFormTlv();

                    byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                    fptr.setParam(1174, correctionInfo);

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

                    if (check.tax_order == "")
                    {
                        fptr.setParam(1173, 0);
                    }
                    else
                    {
                        fptr.setParam(1173, 1);
                    }
                }

                if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
                {
                    fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
                }

                bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
                bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);

                if (hasInn && hasName)
                {
                    fptr.setParam(1228, check.txtB_inn.Text.Trim());
                    fptr.setParam(1227, check.txtB_name.Text.Trim());
                }

                if (MainStaticClass.SystemTaxation == 1)
                {
                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_OSN);
                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 1 LIBFPTR_TT_OSN", "print_sell_2_or_return_sell", check.numdoc.ToString());
                }
                else if (MainStaticClass.SystemTaxation == 2)
                {
                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 2 LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_or_return_sell", check.numdoc.ToString());
                }
                else if (MainStaticClass.SystemTaxation == 4)
                {
                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
                    MainStaticClass.write_event_in_log("SNO SystemTaxation == 4 LIBFPTR_TT_USN_INCOME", "print_sell_2_or_return_sell", check.numdoc.ToString());
                }

                if (fptr.openReceipt() != 0)
                {
                    int errorCode = fptr.errorCode();
                    string errorDesc = fptr.errorDescription();

                    await MessageBoxHelper.Show(
                        string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", errorCode, errorDesc),
                        "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);

                    MainStaticClass.WriteRecordErrorLog(
                        $"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}",
                        "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber,
                        "Ошибка при открытии чека");

                    // ✅ Обработка кода 82 (документ открыт)
                    if (errorCode == 82)
                    {
                        fptr.cancelReceipt();
                        await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    }
                    // ✅ Обработка кода 44 (нет бумаги) — просто отменяем, ФР сам продолжит когда появится бумага
                    else if (errorCode == 44)
                    {
                        try { fptr.cancelReceipt(); } catch { }
                        await MessageBoxHelper.Show("В фискальном регистраторе НЕТ БУМАГИ.\nВставьте бумагу и попробуйте снова.", "Нет бумаги", MessageBoxButton.OK, MessageBoxType.Warning, check);
                    }

                    return false;
                }

                int ndsIp = await MainStaticClass.GetNdsIp(check);

                foreach (ProductItem productItem in check._productsData)
                {
                    if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
                    {
                        if (productItem.Mark.Trim().Length <= 14)
                        {
                            fptr.setParam(1212, 32);
                        }
                        else
                        {
                            string mark = productItem.Mark.Trim().Replace("vasya2021", "'");

                            Cash_check.Requisite1260 requisite1260;

                            if (check.verifyCDN.TryGetValue(mark, out requisite1260))
                            {
                                fptr.setParam(1262, requisite1260.req1262);
                                fptr.setParam(1263, requisite1260.req1263);
                                fptr.setParam(1264, requisite1260.req1264);
                                fptr.setParam(1265, requisite1260.req1265);
                                fptr.utilFormTlv();
                                byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                                fptr.setParam(1260, industryInfo);
                            }

                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
                            if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2))
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
                            }
                            else if (check.CheckType.SelectedIndex == 1)
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
                            }
                            uint result_check = 0;
                            if (check.cdn_markers_result_check.ContainsKey(mark))
                            {
                                result_check = check.cdn_markers_result_check[mark];
                            }
                            else
                            {
                                await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка по маркировке", MessageBoxButton.OK, MessageBoxType.Error, check);
                            }

                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
                        }
                    }
                    else
                    {
                        fptr.setParam(1212, 2);
                    }

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
                    if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
                    {
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
                    }
                    else
                    {
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
                    }
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));
                    int stavka_nds = MainStaticClass.get_tovar_nds(productItem.Code.ToString().Trim());

                    if (MainStaticClass.SystemTaxation == 1)
                    {
                        if (stavka_nds == 0)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT0);
                        }
                        else if (stavka_nds == 10)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT10);
                        }
                        else if (stavka_nds == 18)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT20);
                        }
                        else if (stavka_nds == 20)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT22 : AtolConstants.LIBFPTR_TAX_VAT20);
                        }
                        else if (stavka_nds == 22)
                        {
                            if (productItem.IsSertificate)
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
                            }
                            else
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT22);
                            }
                        }
                        else
                        {
                            await MessageBoxHelper.Show("Неизвестная ставка ндс", "Проверка ставки ндс", MessageBoxButton.OK, MessageBoxType.Error, check);
                            error = true;
                        }
                        //if (productItem.IsSertificate)
                        //{
                        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
                        //}
                    }
                    else
                    {
                        if (ndsIp == 0)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
                        }
                        else if (ndsIp == 5)
                        {
                            if (productItem.IsSertificate)
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT105);
                            }
                            else
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
                            }
                        }
                        else if (ndsIp == 7)
                        {
                            if (productItem.IsSertificate)
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT107);
                            }
                            else
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
                            }
                        }
                    }

                    if (check.CheckType.SelectedIndex == 0)
                    {
                        if (productItem.IsSertificate)//if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))//(productItem.IsSertificate) не работает для красных чеков 
                        {
                            fptr.setParam(1214, 3);
                        }
                        else
                        {
                            fptr.setParam(1214, 4);
                        }
                    }

                    fptr.registration();
                    if (fptr.errorCode() > 0)
                    {
                        await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
                        MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                        error = true;
                        fptr.cancelReceipt();
                        break;
                    }
                }

                if (error) return false;

                decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)checkTotalSum);
                fptr.receiptTotal();

                double[] get_result_payment = await MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString(), check);
                decimal cashFromDb = Convert.ToDecimal(get_result_payment[0]);
                decimal cardFromDb = Convert.ToDecimal(get_result_payment[1]);
                decimal certFromDb = Convert.ToDecimal(get_result_payment[2]);

                if (check.LastPaymentSnapshot != null)
                {
                    if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
                    {
                        await MessageBoxHelper.Show("Ошибка целостности данных!\nСумма чека не совпадает с данными оплаты.\nПечать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
                        fptr.cancelReceipt();
                        return false;
                    }

                    bool isCashValid = Math.Abs(check.LastPaymentSnapshot.CashMoney - cashFromDb) < 0.01m;
                    bool isCardValid = Math.Abs(check.LastPaymentSnapshot.NonCashMoney - cardFromDb) < 0.01m;
                    bool isCertValid = Math.Abs(check.LastPaymentSnapshot.CertificateMoney - certFromDb) < 0.01m;

                    if (!isCashValid || !isCardValid || !isCertValid)
                    {
                        string errorDetails = "РАССИНХРОН ДАННЫХ!\nПечать невозможна. Проверьте правильность ввода оплаты.";
                        MainStaticClass.write_event_in_log(errorDetails, "PrintValidation_ERROR", check.numdoc.ToString());
                        await MessageBoxHelper.Show(errorDetails, "Ошибка данных", MessageBoxButton.OK, MessageBoxType.Error, check);
                        fptr.cancelReceipt();
                        return false;
                    }
                }

                if (cashFromDb > 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cashFromDb);
                    fptr.payment();
                }
                if (cardFromDb > 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cardFromDb);
                    fptr.payment();
                }
                if (certFromDb > 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)certFromDb);
                    fptr.payment();
                }

                string s = "";
                if (check.CheckType.SelectedIndex == 0 && check.Discount != 0)
                {
                    s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + "руб. ";
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
                    fptr.printText();

                    if (check.client.Tag != null)
                    {
                        s = check.client.Tag == check.user.Tag ? "ДК: стандартная скидка" : "ДК: " + check.client.Tag.ToString();
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                        fptr.printText();
                    }
                }

                s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                fptr.printText();

                await print_fiscal_advertisement(fptr, check);

                fptr.setParam(1085, "NumCheckShop");
                fptr.setParam(1086, s);
                fptr.utilFormTlv();
                byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                fptr.setNonPrintableParam(1084, userAttribute);

                if (fptr.errorCode() > 0)
                {
                    await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
                    error = true;
                    fptr.cancelReceipt();
                    return false;
                }
                else
                {
                    fptr.closeReceipt();
                }

                while (fptr.checkDocumentClosed() < 0)
                {
                    await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog(fptr.errorCode().ToString() + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                    if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error, check) == MessageBoxResult.Yes)
                    {
                        continue;
                    }
                    else
                    {
                        error = true;
                        break;
                    }
                }

                if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
                {
                    fptr.cancelReceipt();
                    await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
                    error = true;
                    return false;
                }

                if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
                {
                    while (fptr.continuePrint() < 0)
                    {
                        await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                        MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось допечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHORT_STATUS);
                        fptr.queryData();
                        bool isPaperPresent = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_RECEIPT_PAPER_PRESENT);
                        if (!isPaperPresent)
                        {
                            await MessageBoxHelper.Show("В ФР закончилась бумага.", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                        }
                        continue;
                    }
                }

                if (!error)
                {
                    MainStaticClass.its_print(check.numdoc.ToString());
                    check.closing = false;
                    return true;
                }
                else
                {
                    await MessageBoxHelper.Show("При печати чека произошли ошибки, печать чека будет отменена", "Печать чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
                    fptr.cancelReceipt();
                    return false;
                }
            }
            catch (Exception ex)
            {
                MainStaticClass.write_event_in_log($"FATAL PRINT ERROR: {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
                return false;
            }
            finally
            {
                // ═══════════════════════════════════════════════════
                // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
                // ═══════════════════════════════════════════════════
                lock (_currentlyPrintingDocs)
                {
                    _currentlyPrintingDocs.Remove(docKey);
                }
            }
        }

        // /// <summary>
        // /// Печать чека продажи/возврата (единый чек)
        // /// </summary>
        // public async Task<bool> print_sell_2_or_return_sell(Cash_check check)
        // {
        //     // 1. Глобальная проверка объекта чека
        //     if (check == null)
        //     {
        //         MainStaticClass.write_event_in_log($"[print_sell_2_or_return_sell] CRITICAL: check object is NULL!", "PrintError", "0");
        //         return false;
        //     }
        //
        //     string docKey = check.numdoc.ToString();
        //     bool alreadyPrinting;
        //
        //     // ═══════════════════════════════════════════════════
        //     // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
        //     // ═══════════════════════════════════════════════════
        //     lock (_currentlyPrintingDocs)
        //     {
        //         alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
        //         if (!alreadyPrinting)
        //         {
        //             _currentlyPrintingDocs.Add(docKey);
        //         }
        //     }
        //
        //     if (alreadyPrinting)
        //     {
        //         MainStaticClass.write_event_in_log(
        //             $"[ГВАРД] Попытка повторной печати документа {docKey}! Заблокировано.",
        //             "PrintGuard", docKey);
        //
        //         await MessageBoxHelper.Show(
        //             "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
        //             "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
        //         return false;
        //     }
        //
        //     try
        //     {
        //         // ═══════════════════════════════════════════════════
        //         // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
        //         // ═══════════════════════════════════════════════════
        //         if (await check.ItcPrinted())
        //         {
        //             MainStaticClass.write_event_in_log(
        //                 $"[ГВАРД] Чек {docKey} уже распечатан (its_print=true в БД)! Повторная печать отменена, возвращаем успех.",
        //                 "PrintGuard", docKey);
        //
        //             await MessageBoxHelper.Show(
        //                 "Этот чек УЖЕ БЫЛ РАСПЕЧАТАН ранее.",
        //                 "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
        //
        //             return true;
        //         }
        //
        //         bool error = false;
        //
        //         IFptr fptr = MainStaticClass.FPTR;
        //         if (!fptr.isOpened())
        //         {
        //             fptr.open();
        //         }
        //
        //         // ✅ ИСПРАВЛЕНИЕ 1: Если предыдущая попытка провалилась, перепроверяем ВСЕ марки заново!
        //         if (check.PrintFailed || check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
        //         {
        //             ProductData productData = new ProductData(0, "", 0, ProductFlags.None);
        //
        //             fptr.clearMarkingCodeValidationResult();
        //             check.cdn_markers_result_check.Clear();
        //
        //             foreach (ProductItem productItem in check._productsData)
        //             {
        //                 if (productItem.Mark.Trim().Length > 14)
        //                 {
        //                     string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
        //                     string tovarCode = productItem.Code.ToString().Trim();
        //                     productData = await InventoryManager.FindProductAsync(tovarCode, check);
        //
        //                     if (productData.IsEmpty())
        //                     {
        //                         await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode, "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
        //                         error = true;
        //                         break; // ✅ Прерываем цикл
        //                     }
        //
        //                     if (productData.IsCDNCheck())
        //                     {
        //                         if (!await MainStaticClass.cdn_check(productData, marking_code, check))
        //                         {
        //                             error = true;
        //                             break; // ✅ Прерываем цикл
        //                         }
        //                     }
        //
        //                     bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(), check.cdn_markers_result_check, check.CheckType.SelectedIndex);
        //                     if (!result_check_mark)
        //                     {
        //                         error = true;
        //                         break; // ✅ Прерываем цикл
        //                     }
        //                 }
        //             }
        //         }
        //
        //         if (error)
        //         {
        //             check.PrintFailed = true;
        //             return false;
        //         }
        //
        //         fptr.setParam(1021, MainStaticClass.Cash_Operator);
        //         fptr.setParam(1203, MainStaticClass.CashOperatorInn);
        //         fptr.operatorLogin();
        //
        //         print_terminal_check(fptr, check);
        //
        //         // Открытие чека
        //         if (check.CheckType.SelectedIndex == 0)
        //         {
        //             await get_actions_num_doc(check);
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
        //         }
        //         else if (check.CheckType.SelectedIndex == 1)
        //         {
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
        //         }
        //         else if (check.CheckType.SelectedIndex == 2)
        //         {
        //             fptr.setParam(1178, check.sale_date);
        //             fptr.setParam(1179, "0");
        //             fptr.utilFormTlv();
        //
        //             byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //             fptr.setParam(1174, correctionInfo);
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);
        //
        //             if (check.tax_order == "") fptr.setParam(1173, 0);
        //             else fptr.setParam(1173, 1);
        //         }
        //
        //         if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
        //         {
        //             fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
        //         }
        //
        //         bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
        //         bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);
        //
        //         if (hasInn && hasName)
        //         {
        //             fptr.setParam(1228, check.txtB_inn.Text.Trim());
        //             fptr.setParam(1227, check.txtB_name.Text.Trim());
        //         }
        //
        //         if (MainStaticClass.SystemTaxation == 1) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_OSN);
        //         else if (MainStaticClass.SystemTaxation == 2) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
        //         else if (MainStaticClass.SystemTaxation == 4) fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
        //
        //         if (fptr.openReceipt() != 0)
        //         {
        //             int errorCode = fptr.errorCode();
        //             string errorDesc = fptr.errorDescription();
        //
        //             await MessageBoxHelper.Show($"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}", "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
        //             MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {errorCode}: {errorDesc}", "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //
        //             if (errorCode == 82)
        //             {
        //                 fptr.cancelReceipt();
        //                 await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
        //             }
        //             else if (errorCode == 44)
        //             {
        //                 try { fptr.cancelReceipt(); } catch { }
        //                 await MessageBoxHelper.Show("В фискальном регистраторе НЕТ БУМАГИ.\nВставьте бумагу и попробуйте снова.", "Нет бумаги", MessageBoxButton.OK, MessageBoxType.Warning, check);
        //             }
        //
        //             check.PrintFailed = true;
        //             return false;
        //         }
        //
        //         foreach (ProductItem productItem in check._productsData)
        //         {
        //             if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
        //             {
        //                 if (productItem.Mark.Trim().Length <= 14)
        //                 {
        //                     fptr.setParam(1212, 32);
        //                 }
        //                 else
        //                 {
        //                     string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
        //
        //                     Cash_check.Requisite1260 requisite1260;
        //
        //                     if (check.verifyCDN.TryGetValue(mark, out requisite1260))
        //                     {
        //                         fptr.setParam(1262, requisite1260.req1262);
        //                         fptr.setParam(1263, requisite1260.req1263);
        //                         fptr.setParam(1264, requisite1260.req1264);
        //                         fptr.setParam(1265, requisite1260.req1265);
        //                         fptr.utilFormTlv();
        //                         byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //                         fptr.setParam(1260, industryInfo);
        //                     }
        //
        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
        //
        //                     if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2)) fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
        //                     else if (check.CheckType.SelectedIndex == 1) fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
        //
        //                     uint result_check = 0;
        //                     if (check.cdn_markers_result_check.ContainsKey(mark)) result_check = check.cdn_markers_result_check[mark];
        //                     else await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка по маркировке", MessageBoxButton.OK, MessageBoxType.Error, check);
        //
        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
        //                     fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
        //                 }
        //             }
        //             else
        //             {
        //                 fptr.setParam(1212, 2);
        //             }
        //
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece" ? AtolConstants.LIBFPTR_IU_PIECE : AtolConstants.LIBFPTR_IU_KILOGRAM);
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));
        //
        //             int stavka_nds = MainStaticClass.get_tovar_nds(productItem.Code.ToString().Trim());
        //             if (MainStaticClass.SystemTaxation == 1)
        //             {
        //                 if (stavka_nds == 0) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT0);
        //                 else if (stavka_nds == 10) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT10);
        //                 else if (stavka_nds == 18) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT20);
        //                 else if (stavka_nds == 20) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT22 : AtolConstants.LIBFPTR_TAX_VAT20);
        //                 else if (stavka_nds == 22) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT22);
        //                 if (productItem.IsSertificate) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, DateTime.Now.Year >= 2026 ? AtolConstants.LIBFPTR_TAX_VAT122 : AtolConstants.LIBFPTR_TAX_VAT120);
        //             }
        //             else
        //             {
        //                 if (await MainStaticClass.GetNdsIp(check) == 0) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
        //                 else if (await MainStaticClass.GetNdsIp(check) == 5) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
        //                 else if (await MainStaticClass.GetNdsIp(check) == 7) fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
        //             }
        //
        //             if (check.CheckType.SelectedIndex == 0)
        //             {
        //                 if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim())) fptr.setParam(1214, 3);
        //                 else fptr.setParam(1214, 4);
        //             }
        //
        //             fptr.registration();
        //             if (fptr.errorCode() > 0)
        //             {
        //                 await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
        //                 MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() + "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при печати чека");
        //
        //                 error = true;
        //
        //                 // ✅ ГАРАНТИРОВАННАЯ ОТМЕНА ЧЕКА (даже если нет бумаги)
        //                 while (true)
        //                 {
        //                     fptr.cancelReceipt();
        //                     if (fptr.errorCode() == 0) break;
        //
        //                     string msg = fptr.errorCode() == 44
        //                         ? "В ФР нет бумаги для отмены чека. Вставьте бумагу и нажмите ОК."
        //                         : "Ошибка при отмене чека: " + fptr.errorDescription() + ". Нажмите ОК для повтора.";
        //                     await MessageBoxHelper.Show(msg, "Отмена чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
        //                 }
        //
        //                 check.PrintFailed = true;
        //                 break;
        //             }
        //         }
        //
        //         if (error) return false;
        //
        //         decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)checkTotalSum);
        //         fptr.receiptTotal();
        //
        //         double[] get_result_payment = await MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString(), check);
        //         decimal cashFromDb = Convert.ToDecimal(get_result_payment[0]);
        //         decimal cardFromDb = Convert.ToDecimal(get_result_payment[1]);
        //         decimal certFromDb = Convert.ToDecimal(get_result_payment[2]);
        //
        //         if (check.LastPaymentSnapshot != null)
        //         {
        //             if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
        //             {
        //                 await MessageBoxHelper.Show("Ошибка целостности данных!\nСумма чека не совпадает с данными оплаты.\nПечать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
        //                 fptr.cancelReceipt();
        //                 check.PrintFailed = true;
        //                 return false;
        //             }
        //         }
        //
        //         if (cashFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cashFromDb); fptr.payment(); }
        //         if (cardFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)cardFromDb); fptr.payment(); }
        //         if (certFromDb > 0) { fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID); fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, (double)certFromDb); fptr.payment(); }
        //
        //         string s = "";
        //         if (check.CheckType.SelectedIndex == 0 && check.Discount != 0)
        //         {
        //             s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + "руб. ";
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //             fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
        //             fptr.printText();
        //         }
        //
        //         s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //         fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
        //         fptr.printText();
        //
        //         await print_fiscal_advertisement(fptr);
        //
        //         fptr.setParam(1085, "NumCheckShop");
        //         fptr.setParam(1086, s);
        //         fptr.utilFormTlv();
        //         byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //         fptr.setNonPrintableParam(1084, userAttribute);
        //
        //         fptr.closeReceipt();
        //
        //         // ═══════════════════════════════════════════════════
        //         // ✅ ИСПРАВЛЕНИЕ 2: КРИТИЧЕСКИ ВАЖНО! Ждем фактического закрытия чека в ФР!
        //         // ═══════════════════════════════════════════════════
        //         int closedStatus = fptr.checkDocumentClosed();
        //         while (closedStatus < 0) // Документ еще не закрыт или произошла ошибка
        //         {
        //             int errCode = fptr.errorCode();
        //             string errDesc = fptr.errorDescription();
        //
        //             MainStaticClass.WriteRecordErrorLog($"Ошибка закрытия чека: {errCode} {errDesc}", "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при закрытии чека");
        //
        //             string msg = errCode == 44
        //                 ? "В ФР закончилась бумага при закрытии чека.\nВставьте бумагу и нажмите ОК для завершения."
        //                 : $"Ошибка при закрытии чека ({errCode}: {errDesc}).\nУстраните проблему и нажмите ОК.";
        //
        //             await MessageBoxHelper.Show(msg, "Ожидание закрытия чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
        //
        //             // Повторяем проверку
        //             closedStatus = fptr.checkDocumentClosed();
        //         }
        //
        //         // Проверяем, действительно ли чек закрылся
        //         if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED))
        //         {
        //             // Чек не закрылся
        //             await MessageBoxHelper.Show("Чек не был закрыт фискальным регистратором. Печать не завершена.", "Ошибка закрытия", MessageBoxButton.OK, MessageBoxType.Error, check);
        //             fptr.cancelReceipt();
        //             check.PrintFailed = true;
        //             return false;
        //         }
        //
        //         // Если чек закрылся, но физически не допечатался (например, бумага кончилась на самых последних строках)
        //         if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
        //         {
        //             while (fptr.continuePrint() < 0)
        //             {
        //                 await MessageBoxHelper.Show(String.Format("Не удалось допечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
        //                 MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось допечатать документ (Ошибка \"{0}\").", fptr.errorDescription()), "print_sell_2_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка");
        //                 fptr.setParam(AtolConstants.LIBFPTR_PARAM_DATA_TYPE, AtolConstants.LIBFPTR_DT_SHORT_STATUS);
        //                 fptr.queryData();
        //                 bool isPaperPresent = fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_RECEIPT_PAPER_PRESENT);
        //                 if (!isPaperPresent)
        //                 {
        //                     await MessageBoxHelper.Show("В ФР закончилась бумага.", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
        //                 }
        //                 continue;
        //             }
        //         }
        //
        //         // ═══════════════════════════════════════════════════
        //         // ФИНАЛЬНЫЙ ИСХОД
        //         // ═══════════════════════════════════════════════════
        //         // ✅ И только теперь, когда ФР подтвердил закрытие, отмечаем в БД!
        //         MainStaticClass.its_print(check.numdoc.ToString());
        //         check.closing = false;
        //         check.PrintFailed = false;
        //
        //         return true;
        //     }
        //     catch (Exception ex)
        //     {
        //         MainStaticClass.write_event_in_log($"FATAL PRINT ERROR: {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
        //
        //         if (check != null)
        //         {
        //             check.PrintFailed = true;
        //         }
        //         return false;
        //     }
        //     finally
        //     {
        //         // ═══════════════════════════════════════════════════
        //         // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
        //         // ═══════════════════════════════════════════════════
        //         lock (_currentlyPrintingDocs)
        //         {
        //             _currentlyPrintingDocs.Remove(docKey);
        //         }
        //     }
        // }


        /// <summary>
        /// Печать чека с разделением по маркировке (два чека)
        /// </summary>
        /// <param name="check">Объект чека</param>
        /// <param name="variant">0 - без маркировки, 1 - с маркировкой</param>
        /// <returns>true - печать успешна, false - произошла ошибка</returns>
        /// <summary>
        /// Печать чека с разделением по маркировке (два чека: Патент + УСН)
        /// </summary>
        /// <param name="check">Объект чека</param>
        /// <param name="variant">0 - без маркировки (Патент), 1 - с маркировкой (УСН)</param>
        /// <returns>true - печать успешна, false - произошла ошибка</returns>
        public async Task<bool> print_sell_2_3_or_return_sell(Cash_check check, int variant)
        {
            //#if DEBUG
            //            if (System.Diagnostics.Debugger.IsAttached)
            //            {
            //                System.Diagnostics.Debugger.Break();
            //            }
            //#endif

            // 1. Глобальная проверка объекта чека
            if (check == null)
            {
                MainStaticClass.write_event_in_log($"[print_sell_2_3] CRITICAL: check object is NULL!", "PrintError", "0");
                return false;
            }

            // Ключ включает вариант: "12345_0" или "12345_1", чтобы параллельно могли печататься обе части
            string docKey = $"{check.numdoc}_{variant}";
            bool alreadyPrinting;

            // ═══════════════════════════════════════════════════
            // ЗАЩИТА 1: В оперативной памяти (от мгновенного двойного клика)
            // ═══════════════════════════════════════════════════
            lock (_currentlyPrintingDocs)
            {
                alreadyPrinting = _currentlyPrintingDocs.Contains(docKey);
                if (!alreadyPrinting)
                {
                    _currentlyPrintingDocs.Add(docKey);
                }
            }

            if (alreadyPrinting)
            {
                MainStaticClass.write_event_in_log(
                    $"[ГВАРД] Повторная печать варианта {variant} документа {check.numdoc}! Заблокировано.",
                    "PrintGuard", check.numdoc.ToString());

                await MessageBoxHelper.Show(
                    "Этот чек уже отправлен на фискальный регистратор. Подождите завершения печати.",
                    "Печать чека", MessageBoxButton.OK, MessageBoxType.Warning, check);
                return false;
            }

            try
            {
                // ═══════════════════════════════════════════════════
                // ЗАЩИТА 2: В базе данных (от повторной печати старых чеков)
                // ═══════════════════════════════════════════════════
                if (variant == 0 && await check.ItcPrinted())
                {
                    MainStaticClass.write_event_in_log(
                        $"[ГВАРД] Чек {check.numdoc} (вариант 0) уже распечатан! Возвращаем успех.",
                        "PrintGuard", check.numdoc.ToString());
                    await MessageBoxHelper.Show("Часть чека (без маркировки) уже была распечатана.", "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
                    return true; // ✅ Успех, так как цель (чек напечатан) достигнута
                }
                if (variant == 1 && await check.ItcPrintedP())
                {
                    MainStaticClass.write_event_in_log(
                        $"[ГВАРД] Чек {check.numdoc} (вариант 1) уже распечатан! Возвращаем успех.",
                        "PrintGuard", check.numdoc.ToString());
                    await MessageBoxHelper.Show("Часть чека (с маркировкой) уже была распечатана.", "Информация", MessageBoxButton.OK, MessageBoxType.Info, check);
                    return true; // ✅ Успех, так как цель (чек напечатан) достигнута
                }

                bool error = false;

                IFptr fptr = MainStaticClass.FPTR;
                if (!fptr.isOpened())
                {
                    fptr.open();
                }

                if (!check.print_promo_picture)
                {
                    await get_actions_num_doc(check);
                    check.print_promo_picture = true;
                }

                if (variant == 0)
                {
                    int count_string = 0;
                    foreach (ProductItem productItem in check._productsData)
                    {
                        if (productItem.Mark.Trim().Length <= 14)
                        {
                            count_string++;
                        }
                    }
                    if (count_string == 0)
                    {
                        check.its_print_p(variant);
                        check.closing = false;
                        return true; // Нечего печатать - это успех
                    }
                }
                else if (variant == 1)
                {
                    fptr.openDrawer();

                    int count_string = 0;
                    foreach (ProductItem productItem in check._productsData)
                    {
                        if (productItem.Mark.Trim().Length > 14)
                        {
                            count_string++;
                        }
                    }

                    if (count_string == 0)
                    {
                        check.its_print_p(variant);
                        return true; // Нечего печатать - это успех
                    }

                    if (!await MainStaticClass.GetOfflineAsync())
                    {
                        if (check.CheckType.SelectedIndex == 1 || check.CheckType.SelectedIndex == 2 || check.reopened)
                        {
                            ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

                            fptr.clearMarkingCodeValidationResult();
                            check.cdn_markers_result_check.Clear();
                            foreach (ProductItem productItem in check._productsData)
                            {
                                if (productItem.Mark.Trim().Length > 14)
                                {
                                    string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
                                    string tovarCode = productItem.Code.ToString().Trim();
                                    productData = await InventoryManager.FindProductAsync(tovarCode, check);
                                    if (productData.IsEmpty())
                                    {
                                        await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode,
                                            "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
                                        error = true;
                                        break;
                                    }

                                    // if (productData.IsCDNCheck())
                                    // {
                                    //     if (!await MainStaticClass.cdn_check(productData, marking_code, check))
                                    //     {
                                    //         error = true;
                                    //     }
                                    // }

                                    if (productData.IsCDNCheck())
                                    {
                                        bool cdnOk = MainStaticClass.IncludedPiot
                                            ? await MainStaticClass.piot_cdn_check(productData, marking_code, check)
                                            : await MainStaticClass.cdn_check(productData, marking_code, check);
                                        if (!cdnOk)
                                        {
                                            error = true;
                                        }
                                    }

                                    bool result_check_mark = await check_marking_code(marking_code,
                                        check.numdoc.ToString(), check.cdn_markers_result_check,
                                        check.CheckType.SelectedIndex, check);
                                    if (!result_check_mark)
                                    {
                                        error = true;
                                    }
                                }
                            }
                        }
                    }
                }

                if (error)
                {
                    return false;
                }

                fptr.setParam(1021, MainStaticClass.Cash_Operator);
                fptr.setParam(1203, MainStaticClass.CashOperatorInn);
                fptr.operatorLogin();

                print_terminal_check(fptr, check);

                if (check.CheckType.SelectedIndex == 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
                }
                else if (check.CheckType.SelectedIndex == 1)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
                }
                else if (check.CheckType.SelectedIndex == 2)
                {
                    fptr.setParam(1178, check.sale_date);
                    fptr.setParam(1179, "0");
                    fptr.utilFormTlv();

                    byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                    fptr.setParam(1174, correctionInfo);

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

                    if (check.tax_order == "")
                    {
                        fptr.setParam(1173, 0);
                    }
                    else
                    {
                        fptr.setParam(1173, 1);
                    }
                }

                if (check.txtB_email_telephone != null && !string.IsNullOrWhiteSpace(check.txtB_email_telephone.Text))
                {
                    fptr.setParam(1008, check.txtB_email_telephone.Text.Trim());
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
                }

                bool hasInn = check.txtB_inn != null && !string.IsNullOrWhiteSpace(check.txtB_inn.Text);
                bool hasName = check.txtB_name != null && !string.IsNullOrWhiteSpace(check.txtB_name.Text);

                if (hasInn && hasName)
                {
                    fptr.setParam(1228, check.txtB_inn.Text.Trim());
                    fptr.setParam(1227, check.txtB_name.Text.Trim());
                }

                if (variant == 0)
                {
                    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
                    MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
                }
                else if (variant == 1)
                {
                    if (MainStaticClass.SystemTaxation == 3)
                    {
                        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
                        MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
                    }
                    else if (MainStaticClass.SystemTaxation == 5)
                    {
                        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
                        MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
                    }
                }
                else
                {
                    await MessageBoxHelper.Show("В печать не передан или передан не верный вариант, печать невозможна",
                        "Ошибка печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    return false;
                }

                if (fptr.openReceipt() != 0)
                {
                    await MessageBoxHelper.Show(string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
                            "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                    if (fptr.errorCode() == 82)
                    {
                        fptr.cancelReceipt();
                        await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    }
                    return false;
                }

                int ndsIp = await MainStaticClass.GetNdsIp(check);

                foreach (ProductItem productItem in check._productsData)
                {
                    if (variant == 0)
                    {
                        if (productItem.Mark.Trim().Length > 14)
                        {
                            continue;
                        }
                    }
                    else if (variant == 1)
                    {
                        if (productItem.Mark.Trim().Length < 14)
                        {
                            continue;
                        }
                    }

                    if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
                    {
                        if (productItem.Mark.Trim().Length <= 14)
                        {
                            fptr.setParam(1212, 32);
                        }
                        else
                        {
                            string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
                            Cash_check.Requisite1260 requisite1260;

                            if (check.verifyCDN.TryGetValue(mark, out requisite1260))
                            {
                                fptr.setParam(1262, requisite1260.req1262);
                                fptr.setParam(1263, requisite1260.req1263);
                                fptr.setParam(1264, requisite1260.req1264);
                                fptr.setParam(1265, requisite1260.req1265);
                                fptr.utilFormTlv();
                                byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                                fptr.setParam(1260, industryInfo);
                            }

                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
                            if ((check.CheckType.SelectedIndex == 0) || (check.CheckType.SelectedIndex == 2))
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
                            }
                            else if (check.CheckType.SelectedIndex == 1)
                            {
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
                            }
                            uint result_check = 0;
                            if (check.cdn_markers_result_check.ContainsKey(mark))
                            {
                                result_check = check.cdn_markers_result_check[mark];
                            }
                            else
                            {
                                await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных", "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);
                            }

                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
                        }
                    }
                    else
                    {
                        fptr.setParam(1212, 2);
                    }

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
                    if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
                    {
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
                    }
                    else
                    {
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
                    }
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));

                    if (ndsIp == 0)
                    {
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
                    }
                    else if (ndsIp == 5)
                    {
                        if (productItem.IsSertificate)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT105); // аванс: НДС из суммы 5/105
                        }
                        else
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
                        }
                    }
                    else if (ndsIp == 7)
                    {
                        if (productItem.IsSertificate)
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT107); // аванс: НДС из суммы 7/107
                        }
                        else
                        {
                            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
                        }
                    }

                    if (check.CheckType.SelectedIndex == 0)
                    {
                        //if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))
                        if (productItem.IsSertificate)
                        {
                            fptr.setParam(1214, 3);
                        }
                        else
                        {
                            fptr.setParam(1214, 4);
                        }
                    }

                    fptr.registration();
                    if (fptr.errorCode() > 0)
                    {
                        await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
                            "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                        error = true;
                        fptr.cancelReceipt();
                        MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
                            "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                        break;
                    }
                }

                // Защита от изменения суммы чека во время печати (как в первом методе)
                if (check.LastPaymentSnapshot != null)
                {
                    decimal checkTotalSum = check.calculation_of_the_sum_of_the_document();
                    if (Math.Round(check.LastPaymentSnapshot.TotalSumAtDiscount, 2) != Math.Round(checkTotalSum, 2))
                    {
                        await MessageBoxHelper.Show(
                            "Ошибка целостности данных!\n" +
                            $"Сумма чека ({checkTotalSum}) не совпадает с данными оплаты ({check.LastPaymentSnapshot.TotalSumAtDiscount}).\n" +
                            "Печать отменена.", "Ошибка", MessageBoxButton.OK, MessageBoxType.Error, check);
                        fptr.cancelReceipt();
                        return false;
                    }
                }

                // === ИСПРАВЛЕННАЯ ЛОГИКА РЕГИСТРАЦИИ ИТОГА ===
                decimal currentVariantSum = 0;

                // 1. Считаем сумму только для текущего варианта чека
                foreach (ProductItem productItem in check._productsData)
                {
                    bool isMarked = productItem.Mark.Trim().Length > 14;

                    if (variant == 0 && !isMarked) // Немаркированный
                    {
                        currentVariantSum += productItem.SumAtDiscount;
                    }
                    else if (variant == 1 && isMarked) // Маркированный
                    {
                        currentVariantSum += productItem.SumAtDiscount;
                    }
                }

                // Регистрация итога
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)currentVariantSum);

                fptr.receiptTotal();

                double[] get_result_payment = check.get_summ1_systemtaxation3(variant);
                if (get_result_payment[0] != 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[0]);
                    fptr.payment();
                }
                if (get_result_payment[1] != 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
                    fptr.payment();
                }
                if (get_result_payment[2] != 0)
                {
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[2]);
                    fptr.payment();
                }
                string s = "";
                if (check.CheckType.SelectedIndex == 0)
                {
                    if (check.Discount != 0)
                    {
                        s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. ";
                        fptr.beginNonfiscalDocument();

                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                        fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
                        fptr.printText();

                        if (check.client.Tag != null)
                        {
                            if (check.client.Tag == check.user.Tag)
                            {
                                s = "ДК: стандартная скидка";
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                                fptr.printText();
                            }
                            else
                            {
                                s = "ДК: " + check.client.Tag.ToString();
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                                fptr.printText();
                            }
                        }
                    }
                }

                s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
                fptr.printText();
                await print_fiscal_advertisement(fptr, check);

                fptr.setParam(1085, "NumCheckShop");
                fptr.setParam(1086, s);
                fptr.utilFormTlv();
                byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
                fptr.setNonPrintableParam(1084, userAttribute);

                // Закрытие чека
                if (fptr.errorCode() > 0)
                {
                    await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
                        "\r\n " + fptr.errorDescription().ToString(), "Ошибка при печати", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                    error = true;
                    fptr.cancelReceipt();
                    return false;
                }
                else
                {
                    fptr.closeReceipt();
                }

                while (fptr.checkDocumentClosed() < 0)
                {
                    await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ", MessageBoxButton.OK, MessageBoxType.Error, check);
                    MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                    if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error, check) == MessageBoxResult.Yes)
                    {
                        continue;
                    }
                    else
                    {
                        error = true;
                        break;
                    }
                }

                if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
                {
                    fptr.cancelReceipt();
                    return false;
                }

                if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
                {
                    while (fptr.continuePrint() < 0)
                    {
                        await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "Ошибка при печати чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                        MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
                        continue;
                    }
                }

                if (!error)
                {
                    if (check.Extra)
                    {
                        MainStaticClass.its_print(check.numdoc.ToString());
                    }
                    else
                    {
                        check.its_print_p(variant);
                    }

                    if (variant == 0)
                    {
                        check.closing = false;
                    }
                    return true;
                }
                else
                {
                    await MessageBoxHelper.Show("При печати чека произошли ошибки,печать чека будет отменена", "Печать чека", MessageBoxButton.OK, MessageBoxType.Error, check);
                    fptr.cancelReceipt();
                    return false;
                }
            }
            catch (Exception ex)
            {
                MainStaticClass.write_event_in_log($"FATAL PRINT ERROR (variant {variant}): {ex.Message}", "PrintGuard", check?.numdoc.ToString() ?? "0");
                return false;
            }
            finally
            {
                // ═══════════════════════════════════════════════════
                // ГАРАНТИРОВАННЫЙ СБРОС ФЛАГА ПЕЧАТИ В ПАМЯТИ
                // ═══════════════════════════════════════════════════
                lock (_currentlyPrintingDocs)
                {
                    _currentlyPrintingDocs.Remove(docKey);
                }
            }
        }



        //public async Task print_sell_2_3_or_return_sell(Cash_check check, int variant)
        //{

        //    bool error = false;

        //    IFptr fptr = MainStaticClass.FPTR;            
        //    if (!fptr.isOpened())
        //    {
        //        fptr.open();
        //    }

        //    if (!check.print_promo_picture)
        //    {
        //        await get_actions_num_doc(check);//Печать акционных картинок
        //        check.print_promo_picture = true;
        //    }

        //    //fptr.setParam(1021, MainStaticClass.Cash_Operator);
        //    //fptr.setParam(1203, MainStaticClass.CashOperatorInn);
        //    //fptr.operatorLogin();


        //    //print_terminal_check(fptr, check);
        //    //if (variant == 0)
        //    //{
        //    //    fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
        //    //    MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //    //}
        //    //else if (variant == 1)
        //    //{
        //    //    if (MainStaticClass.SystemTaxation == 3)
        //    //    {
        //    //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
        //    //        MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //    //    }
        //    //    else if (MainStaticClass.SystemTaxation == 5)
        //    //    {
        //    //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
        //    //        MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //    //    }                
        //    //}
        //    //else
        //    //{
        //    //    MessageBox.Show("В печать не передан или передан не верный вариант, печать невозможна");
        //    //    return;
        //    //}


        //    if (variant == 0)
        //    {
        //        //if (check.to_print_certainly == 1)
        //        //{
        //        //    MainStaticClass.delete_document_wil_be_printed(check.numdoc.ToString(), variant);
        //        //}

        //        //if (MainStaticClass.get_document_wil_be_printed(check.numdoc.ToString()) != 0)
        //        //{
        //        //    MessageBox.Show("Этот чек уже был успешно отправлен на печать");
        //        //    return;
        //        //}
        //        //здесь проверяем есть ли строки
        //        int count_string = 0;
        //        foreach (ProductItem productItem in check._productsData)
        //        {
        //            if (productItem.Mark.Trim().Length <= 14)
        //            {
        //                count_string++;
        //            }
        //        }
        //        if (count_string == 0)
        //        {
        //            //здесь необходимо поставить флаг распечатан
        //            check.its_print_p(variant);
        //            check.closing = false; 
        //            //check.Close();//0 так получилось печатается последним ь.е. без маркировки и тогда если нет таких позиций чек надо закрыть 
        //            return;
        //        }

        //    }
        //    else if (variant == 1)
        //    {
        //        fptr.openDrawer();

        //        int count_string = 0;
        //        foreach (ProductItem productItem in check._productsData)
        //        {
        //            if (productItem.Mark.Trim().Length > 14)
        //            {
        //                count_string++;
        //            }
        //        }
        //        if (count_string == 0)
        //        {
        //            //здесь необходимо поставить флаг распечатан
        //            check.its_print_p(variant);                
        //            return;
        //        }

        //        if (check.check_type.SelectedIndex == 1 || check.check_type.SelectedIndex == 2 || check.reopened)//для возвратов и красных чеков старая схема
        //        {
        //            //здесь необходимо выполнить запрос на cdn
        //            ProductData productData = new ProductData(0, "", 0, ProductFlags.None);

        //            fptr.clearMarkingCodeValidationResult();
        //            check.cdn_markers_result_check.Clear();//если мы здесь предыдущие проверки очищаем
        //            foreach (ProductItem productItem in check._productsData)
        //            {
        //                if (productItem.Mark.Trim().Length > 14)
        //                {
        //                    string marking_code = productItem.Mark.Trim().Replace("vasya2021", "'");
        //                    string tovarCode = productItem.Code.ToString().Trim();
        //                    productData = await InventoryManager.FindProductAsync(tovarCode, check);
        //                    if (productData.IsEmpty())
        //                    {
        //                        await MessageBoxHelper.Show("Не удалось найти товар по коду " + tovarCode, "Проверка маркировки", MessageBoxButton.OK, MessageBoxType.Error, check);                                
        //                        error = true;
        //                        break;
        //                    }

        //                    if (productData.IsCDNCheck())
        //                    {
        //                        if (!await MainStaticClass.cdn_check(productData, marking_code, check))
        //                        {
        //                            error = true;
        //                        }
        //                    }                            

        //                    bool result_check_mark = await check_marking_code(marking_code, check.numdoc.ToString(), check.cdn_markers_result_check, check.check_type.SelectedIndex);
        //                    if (!result_check_mark)
        //                    {
        //                        error = true;
        //                    }
        //                }
        //            }
        //        }
        //    }

        //    if (error)
        //    {
        //        return;
        //    }


        //    fptr.setParam(1021, MainStaticClass.Cash_Operator);
        //    fptr.setParam(1203, MainStaticClass.CashOperatorInn);
        //    fptr.operatorLogin();

        //    print_terminal_check(fptr, check);

        //    if (check.check_type.SelectedIndex == 0)// || (check.check_type.SelectedIndex == 2))
        //    {
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
        //    }
        //    else if (check.check_type.SelectedIndex == 1)
        //    {
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
        //    }
        //    else if (check.check_type.SelectedIndex == 2)
        //    {
        //        ////fptr.setParam(1177, "Служебная записка");
        //        //fptr.setParam(1178, check.sale_date);//Дата продажи
        //        //if (check.tax_order.Trim().Length != 0)
        //        //{
        //        //    fptr.setParam(1179, check.tax_order);//Номер предписания
        //        //}

        //        //fptr.utilFormTlv();
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

        //        //byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //        //if (check.tax_order == "")
        //        //{
        //        //    fptr.setParam(1173, 0);
        //        //}
        //        //else
        //        //{
        //        //    fptr.setParam(1173, 1);
        //        //}
        //        ////fptr.setParam(1174, correctionInfo);

        //        //fptr.setParam(1177, "Служебная записка");
        //        fptr.setParam(1178, check.sale_date);//Дата продажи
        //                                             //if (check.tax_order.Trim().Length != 0)
        //                                             //{
        //                                             //fptr.setParam(1179, check.tax_order);//Номер предписания
        //        fptr.setParam(1179, "0");//Номер предписания
        //                                 //}

        //        //fptr.setParam(1179, "2.15-15/00373 от 12.01.2024");//Номер предписания

        //        //fptr.setParam(1179, "2.15-15/00373 от 12.01.2024");//Номер предписания
        //        fptr.utilFormTlv();

        //        byte[] correctionInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //        fptr.setParam(1174, correctionInfo);

        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_CORRECTION);

        //        if (check.tax_order == "")
        //        {
        //            fptr.setParam(1173, 0);
        //        }
        //        else
        //        {
        //            fptr.setParam(1173, 1);
        //        }

        //    }

        //    // bool closing = false;

        //    // Открытие чека (с передачей телефона получателя)
        //    //if (check.check_type.SelectedIndex == 0)
        //    //{
        //    //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL);
        //    //}
        //    //else
        //    //{
        //    //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_TYPE, AtolConstants.LIBFPTR_RT_SELL_RETURN);
        //    //}

        //    //fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);

        //    if (check.txtB_email_telephone.Text != null)
        //    {
        //        if (check.txtB_email_telephone.Text.Trim().Length > 0)
        //        {
        //            fptr.setParam(1008, check.txtB_email_telephone.Text);
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_RECEIPT_ELECTRONICALLY, true);
        //        }

        //        if ((check.txtB_inn.Text.Trim().Length > 0) && (check.txtB_name.Text.Trim().Length > 0))
        //        {
        //            fptr.setParam(1228, check.txtB_inn.Text);
        //            fptr.setParam(1227, check.txtB_name.Text);
        //        }
        //    }

        //    if (variant == 0)
        //    {
        //        fptr.setParam(1055, AtolConstants.LIBFPTR_TT_PATENT);
        //        MainStaticClass.write_event_in_log("SNO SystemTaxation == LIBFPTR_TT_PATENT variant = 0 не маркировка", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //    }
        //    else if (variant == 1)
        //    {
        //        if (MainStaticClass.SystemTaxation == 3)
        //        {
        //            fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME_OUTCOME);
        //            MainStaticClass.write_event_in_log("SNO SystemTaxation == 3 variant = 1 маркировка LIBFPTR_TT_USN_INCOME_OUTCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //        }
        //        else if (MainStaticClass.SystemTaxation == 5)
        //        {
        //            fptr.setParam(1055, AtolConstants.LIBFPTR_TT_USN_INCOME);
        //            MainStaticClass.write_event_in_log("SNO SystemTaxation == 5 variant = 1 маркировка LIBFPTR_TT_USN_INCOME", "print_sell_2_3_or_return_sell", check.numdoc.ToString());
        //        }
        //    }
        //    else
        //    {
        //        await MessageBoxHelper.Show("В печать не передан или передан не верный вариант, печать невозможна");
        //        return;
        //    }


        //    //fptr.closeReceipt();//.cancelReceipt();//
        //    if (fptr.openReceipt() != 0)
        //    {
        //        await MessageBoxHelper.Show(string.Format("Ошибка при открытии чека.\nОшибка {0}: {1}", fptr.errorCode(), fptr.errorDescription()),
        //                "Ошибка открытия чека", MessageBoxButton.OK, MessageBoxType.Error, check);
        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при открытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //        //fptr.close();
        //        if (fptr.errorCode() == 82)
        //        {
        //            fptr.cancelReceipt();
        //            await MessageBoxHelper.Show("Попробуйте распечатать чек еще раз", "Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error,check);
        //        }
        //        return;
        //    }



        //    foreach (ProductItem productItem in check._productsData)
        //    {

        //        if (variant == 0)
        //        {
        //            if (productItem.Mark.Trim().Length > 14)
        //            {
        //                continue;
        //            }
        //        }
        //        else if (variant == 1)
        //        {
        //            if (productItem.Mark.Trim().Length < 14)
        //            {
        //                continue;
        //            }
        //        }

        //        if (MainStaticClass.its_excise(productItem.Code.ToString().Trim()) == 0)
        //        {
        //            if (productItem.Mark.Trim().Length <= 14)//код маркировки не заполнен
        //            {
        //                fptr.setParam(1212, 32);
        //            }
        //            else
        //            {

        //                //if (!cdn_check(lvi.SubItems[0].Text.Trim(), check.numdoc.ToString()))
        //                //{
        //                //string marker_code = lvi.SubItems[14].Text.Trim().Replace("vasya2021", "'");
        //                //byte[] textAsBytes = System.Text.Encoding.Default.GetBytes(marker_code);
        //                //string mark = Convert.ToBase64String(textAsBytes);
        //                string mark = productItem.Mark.Trim().Replace("vasya2021", "'");
        //                Cash_check.Requisite1260 requisite1260;

        //                if (check.verifyCDN.TryGetValue(mark, out requisite1260))
        //                {
        //                    fptr.setParam(1262, requisite1260.req1262);
        //                    fptr.setParam(1263, requisite1260.req1263);
        //                    fptr.setParam(1264, requisite1260.req1264);
        //                    fptr.setParam(1265, requisite1260.req1265);
        //                    fptr.utilFormTlv();
        //                    byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //                    fptr.setParam(1260, industryInfo);
        //                    //fptr.setParam(1011, AtolConstants.LIBFPTR_TIME_ZONE_2);
        //                }

        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
        //                //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
        //                if ((check.check_type.SelectedIndex == 0) || (check.check_type.SelectedIndex == 2))
        //                {
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
        //                }
        //                else if (check.check_type.SelectedIndex == 1)
        //                {
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
        //                }
        //                uint result_check = 0;
        //                if (check.cdn_markers_result_check.ContainsKey(mark))
        //                {
        //                    result_check = check.cdn_markers_result_check[mark];
        //                }
        //                else
        //                {
        //                    await MessageBoxHelper.Show("Код маркировки " + mark + " не найден в проверенных","Проверка маркировки",check);
        //                }

        //                //Cash_check.Requisite1260 requisite1260;

        //                //if (check.verifyCDN.TryGetValue(mark, out requisite1260))
        //                //{
        //                //    fptr.setParam(1262, requisite1260.req1262);
        //                //    fptr.setParam(1263, requisite1260.req1263);
        //                //    fptr.setParam(1264, requisite1260.req1264);
        //                //    fptr.setParam(1265, requisite1260.req1265);
        //                //    fptr.utilFormTlv();
        //                //    byte[] industryInfo = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //                //    fptr.setParam(1260, industryInfo);
        //                //}

        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT, result_check);
        //                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);
        //                //}
        //            }
        //        }
        //        else
        //        {
        //            fptr.setParam(1212, 2);//подакцизный товар
        //        }

        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_COMMODITY_NAME, productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim());
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRICE, productItem.PriceAtDiscount.ToString().Replace(",", "."));
        //        if (MainStaticClass.check_fractional_tovar(productItem.Code.ToString().Trim()) == "piece")
        //        {
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_PIECE);
        //        }
        //        else
        //        {
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MEASUREMENT_UNIT, AtolConstants.LIBFPTR_IU_KILOGRAM);
        //        }
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_QUANTITY, productItem.Quantity.ToString().Replace(",", "."));

        //        if (await MainStaticClass.GetNdsIp(check) == 0)
        //        {
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_NO);
        //        }
        //        else if (await MainStaticClass.GetNdsIp(check) == 1)
        //        {
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT5);
        //        }
        //        else if (await MainStaticClass.GetNdsIp(check) == 2)
        //        {
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TAX_TYPE, AtolConstants.LIBFPTR_TAX_VAT7);
        //        }

        //        //Проверка на сертификат
        //        if (check.check_type.SelectedIndex == 0)
        //        {
        //            if (MainStaticClass.its_certificate(productItem.Code.ToString().Trim()))
        //            {
        //                fptr.setParam(1214, 3);
        //            }
        //            else
        //            {
        //                fptr.setParam(1214, 4);
        //            }
        //        }

        //        fptr.registration();
        //        if (fptr.errorCode() > 0)
        //        {
        //            await MessageBoxHelper.Show("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
        //                "\r\n " + fptr.errorDescription().ToString(),"Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error, check);
        //            error = true;
        //            fptr.cancelReceipt();
        //            MainStaticClass.WriteRecordErrorLog("При печати позиции " + productItem.Code.ToString().Trim() + " " + productItem.Tovar.Trim() + " произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
        //                "\r\n " + fptr.errorDescription().ToString(), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //            //fptr.resetError();
        //            break;
        //        }
        //    }

        //    // Регистрация итога (отбрасываем копейки)
        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_SUM, (double)check.calculation_of_the_sum_of_the_document());
        //    fptr.receiptTotal();

        //    double[] get_result_payment = check.get_summ1_systemtaxation3(variant);//MainStaticClass.get_cash_on_type_payment(check.numdoc.ToString());
        //    if (get_result_payment[0] != 0)//Наличные
        //    {
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_CASH);
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[0]);
        //        fptr.payment();
        //    }
        //    if (get_result_payment[1] != 0)
        //    {
        //        //так было раньше
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
        //        //fptr.payment();

        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ELECTRONICALLY);
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
        //        fptr.payment();

        //        ////Это новое добавлено для безналичной оплаты
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_ADD_INFO);
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[1]);
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_PAYMENT_METHOD, 0);
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_ID, "123");
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ELECTRONICALLY_ADD_INFO, "Сведения");
        //        //fptr.payment();
        //    }
        //    if (get_result_payment[2] != 0)
        //    {
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_TYPE, AtolConstants.LIBFPTR_PT_PREPAID);
        //        fptr.setParam(AtolConstants.LIBFPTR_PARAM_PAYMENT_SUM, get_result_payment[2]);
        //        fptr.payment();
        //    }
        //    string s = "";
        //    if (check.check_type.SelectedIndex == 0)//это продажа
        //    {
        //        if (check.Discount != 0)
        //        {
        //            //s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. " + MainStaticClass.get_currency();
        //            s = "Вами получена скидка " + check.calculation_of_the_discount_of_the_document().ToString().Replace(",", ".") + " руб. ";
        //            fptr.beginNonfiscalDocument();

        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //            fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
        //            fptr.printText();

        //            if (check.client.Tag != null)
        //            {
        //                if (check.client.Tag == check.user.Tag)
        //                {
        //                    s = "ДК: стандартная скидка";
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
        //                    fptr.printText();
        //                }
        //                else
        //                {
        //                    s = "ДК: " + check.client.Tag.ToString();
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
        //                    fptr.printText();
        //                }
        //            }
        //        }
        //    }

        //    s = MainStaticClass.Nick_Shop + "-" + MainStaticClass.CashDeskNumber.ToString() + "-" + check.numdoc.ToString();// +" кассир " + this.cashier;
        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_TEXT, s);
        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_DEFER, AtolConstants.LIBFPTR_DEFER_POST);
        //    fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_LEFT);
        //    fptr.printText();
        //    await print_fiscal_advertisement(fptr);

        //    fptr.setParam(1085, "NumCheckShop");
        //    fptr.setParam(1086, s);
        //    fptr.utilFormTlv();
        //    byte[] userAttribute = fptr.getParamByteArray(AtolConstants.LIBFPTR_PARAM_TAG_VALUE);
        //    fptr.setNonPrintableParam(1084, userAttribute);




        //    // Закрытие чека
        //    if (fptr.errorCode() > 0)
        //    {
        //        await MessageBoxHelper.Show("При печати чека произошли ошибки \r\n Код ошибки " + fptr.errorCode().ToString() +
        //            "\r\n " + fptr.errorDescription().ToString(),"Ошибка при печати",MessageBoxButton.OK,MessageBoxType.Error, check);
        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //        error = true;
        //        fptr.cancelReceipt();
        //        return;
        //    }
        //    else
        //    {
        //        //print_promo();
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_SCALE_PERCENT, 150);

        //        //fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, "C:\\2025-05-13_10-30.png");
        //        //fptr.printPicture();
        //        //if (!check.print_promo_picture)
        //        //{
        //        //    get_actions_num_doc(check);//Печать акционных картинок
        //        //    check.print_promo_picture = true;
        //        //}

        //        fptr.closeReceipt();
        //    }

        //    while (fptr.checkDocumentClosed() < 0)
        //    {
        //        // Не удалось проверить состояние документа. Вывести пользователю текст ошибки, попросить устранить неполадку и повторить запрос
        //        await MessageBoxHelper.Show(fptr.errorCode().ToString() + " " + fptr.errorDescription(), " Ошибка при печати чека ",MessageBoxButton.OK,MessageBoxType.Error, check);
        //        MainStaticClass.WriteRecordErrorLog($"Ошибка при закрытии чека.\nОшибка {fptr.errorCode()}: {fptr.errorDescription()}", "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //        if (await MessageBoxHelper.Show(" Продолжать попытки печати чека ", "Ошибка при печати чека", MessageBoxButton.YesNo, MessageBoxType.Error) == MessageBoxResult.Yes)
        //        {
        //            continue;
        //        }
        //        else
        //        {
        //            error = true;
        //            break;
        //        }
        //    }

        //    if ((!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_CLOSED)) || (error))
        //    {
        //        // Документ не закрылся. Требуется его отменить (если это чек) и сформировать заново
        //        fptr.cancelReceipt();
        //        //fptr.close();
        //        return;
        //    }

        //    if (!fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_DOCUMENT_PRINTED))
        //    {
        //        // Можно сразу вызвать метод для того чтобы допечатать документ и он завершится с ошибкой, если это невозможно
        //        while (fptr.continuePrint() < 0)
        //        {
        //            // Если не удалось допечатать документ - показать пользователю ошибку и попробовать еще раз.
        //            await MessageBoxHelper.Show(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()),"Ошибка при печати чека",MessageBoxButton.OK,MessageBoxType.Error, check);
        //            MainStaticClass.WriteRecordErrorLog(String.Format("Не удалось напечатать документ (Ошибка \"{0}\"). Устраните неполадку и повторите.", fptr.errorDescription()), "print_sell_2_3_or_return_sell", check.numdoc, MainStaticClass.CashDeskNumber, "Ошибка при открытии чека");
        //            continue;
        //        }
        //    }

        //    if (!error)
        //    {

        //        check.its_print_p(variant);
        //        if (variant == 0)
        //        {
        //            //check.Close();//0 так получилось печатается последним
        //            check.closing = false;
        //        }
        //    }
        //    else
        //    {
        //        await MessageBoxHelper.Show("При печати чека произошли ошибки,печать чека будет отменена", "Печать чека",MessageBoxButton.OK,MessageBoxType.Error, check);
        //        fptr.cancelReceipt();
        //    }
        //}

        /// <summary>
        /// Добавляет новую запись в таблицу picture_number_in_f_r.
        /// </summary>
        /// <param name="idFR">Значение id_f_r</param>
        /// <param name="objectType">Значение object_type</param>
        /// <param name="idObject">Значение id_object</param>
        /// <returns>
        /// 1, если запись успешно добавлена,
        /// -1 в случае ошибки.
        /// </returns>
        public async Task<int> InsertRecordPictureNumber(int idFR, short objectType, int idObject, Window owner = null)
        {
            // SQL-запрос для вставки новой записи
            string query = @"
        INSERT INTO picture_number_in_f_r (id_f_r, object_type, id_object)
        VALUES (@idFR, @objectType, @idObject);";

            try
            {
                // Открываем соединение с базой данных
                using (var connection = MainStaticClass.NpgsqlConn())
                {
                    connection.Open();

                    // Создаем команду с параметрами
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        // Добавляем параметры
                        command.Parameters.AddWithValue("idFR", idFR);
                        command.Parameters.AddWithValue("objectType", objectType);
                        command.Parameters.AddWithValue("idObject", idObject);

                        // Выполняем запрос
                        int rowsAffected = command.ExecuteNonQuery();

                        // Если хотя бы одна строка была добавлена, возвращаем 1
                        return rowsAffected > 0 ? 1 : -1;
                    }
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку
                await MessageBoxHelper.Show($"Ошибка при добавлении записи в таблицу: {ex.Message}",
                    "Ошибка работы с базой данных", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
                return -1; // Возвращаем -1 в случае ошибки
            }
        }


        //// <summary>
        /// Проверяет, существует ли запись в таблице picture_number_in_f_r по заданным id_object и object_type.
        /// </summary>
        /// <param name="idObject">Значение id_object</param>
        /// <param name="objectType">Значение object_type</param>
        /// <returns>
        /// id_f_r, если запись существует,
        /// 0, если записи нет,
        /// -1 в случае ошибки.
        /// </returns>
        public async Task<int> CheckRecordExists(int idObject, short objectType, Window owner = null)
        {
            // SQL-запрос для получения id_f_r
            string query = @"
        SELECT id_f_r
        FROM picture_number_in_f_r
        WHERE id_object = @idObject AND object_type = @objectType;";

            try
            {
                // Открываем соединение с базой данных
                using (var connection = MainStaticClass.NpgsqlConn())
                {
                    connection.Open();

                    // Создаем команду с параметрами
                    using (var command = new NpgsqlCommand(query, connection))
                    {
                        // Добавляем параметры
                        command.Parameters.AddWithValue("idObject", idObject);
                        command.Parameters.AddWithValue("objectType", objectType);

                        // Выполняем запрос и получаем результат
                        var result = command.ExecuteScalar();

                        // Если результат не null, значит запись существует
                        if (result != null && result != DBNull.Value)
                        {
                            // Преобразуем результат в int (id_f_r)
                            return Convert.ToInt32(result);
                        }

                        // Если результат null, значит записи нет
                        return 0;
                    }
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку
                await MessageBoxHelper.Show($"Ошибка при проверке соответствия записи в бд: {ex.Message}",
                    "Ошибка работы с базой данных", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
                return -1; // Возвращаем -1 в случае ошибки
            }
        }


        private void print_picture(string hex_string, string action_num_doc)
        {
            IFptr fptr = MainStaticClass.FPTR;
            if (!fptr.isOpened())
            {
                fptr.open();
            }

            try
            {
                // Защита от пустых данных
                if (string.IsNullOrWhiteSpace(hex_string))
                {
                    return;
                }

                byte[] byteArray = Convert.FromBase64String(hex_string);

                // Гарантируем, что папка существует
                string picturesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Pictures2");
                if (!Directory.Exists(picturesDir))
                {
                    Directory.CreateDirectory(picturesDir);
                }

                string outputFilePath = Path.Combine(picturesDir, $"A{action_num_doc}_picture.png");

                // Лучше перезаписывать файл всегда, чтобы избежать ситуации, 
                // когда на диске лежит поврежденный файл от прошлой неудачной записи
                System.IO.File.WriteAllBytes(outputFilePath, byteArray);

                fptr.beginNonfiscalDocument();

                // Если не удалось даже открыть нефискальный документ - отменяем всё и выходим
                if (fptr.errorCode() != 0)
                {
                    MainStaticClass.WriteRecordErrorLog(
                        $"Не удалось открыть нефискальный документ для картинки. Код: {fptr.errorCode()}",
                        "print_picture", 0, MainStaticClass.CashDeskNumber, $"Акция {action_num_doc}");
                    try { fptr.cancelReceipt(); } catch { }
                    return;
                }
                //outputFilePath = @"D:\Диск D\Last Cash8\Cash8\Cash8\bin\Debug\Pictures2\A87546_picture.png";
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_ALIGNMENT, AtolConstants.LIBFPTR_ALIGNMENT_CENTER);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_FILENAME, outputFilePath);

                fptr.printPicture();

                if (fptr.errorCode() != 0)
                {
                    MainStaticClass.WriteRecordErrorLog(
                        $"Номер акции {action_num_doc}\r\nКод: {fptr.errorCode()}, Описание: {fptr.errorDescription()}",
                        "print_picture", 0, MainStaticClass.CashDeskNumber, "Ошибка при печати акционной картинки");

                    // ✅ КЛЮЧЕВОЕ ИСПРАВЛЕНИЕ: 
                    // Мы ОБЯЗАНЫ закрыть нефискальный документ! Иначе ФР зависнет.
                    // Но чтобы не тратить бумагу, отключаем печать подвала (footer).
                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
                    fptr.endNonfiscalDocument();

                    return;
                }

                // Но чтобы не тратить бумагу, отключаем печать подвала (footer).
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_PRINT_FOOTER, false);
                // Если всё прошло успешно — закрываем документ нормально (с подвалом)
                fptr.endNonfiscalDocument();
            }
            catch (Exception ex)
            {
                MainStaticClass.WriteRecordErrorLog(
                    ex, 0, MainStaticClass.CashDeskNumber,
                    $"Исключение при печати картинки акции {action_num_doc}");

                // Экстренная очистка ФР при непредвиденном исключении
                try { fptr.cancelReceipt(); } catch { }
            }
        }


        private async Task get_actions_num_doc(Cash_check check)
        {
            List<string> numDocsAction = new List<string>();

            foreach (int action_num_doc in check.action_num_doc)
            {
                numDocsAction.Add(action_num_doc.ToString());
            }

            if (numDocsAction.Count > 0)
            {
                await print_pictures(numDocsAction, check);
            }
        }

        public async Task print_pictures(List<string> numDocsAction, Window owner = null)
        {
            using (NpgsqlConnection conn = MainStaticClass.NpgsqlConn())
            {
                try
                {
                    conn.Open();
                    foreach (var item in numDocsAction)
                    {
                        string query = "SELECT picture FROM public.action_header WHERE num_doc=" + item;
                        NpgsqlCommand command = new NpgsqlCommand(query, conn);
                        var result = command.ExecuteScalar();

                        if (result == null || result == DBNull.Value) continue;

                        string hex_string = result.ToString();
                        if (!string.IsNullOrWhiteSpace(hex_string))
                        {
                            // ✅ Просто вызываем print_picture. 
                            // Внутри она сама проглотит ошибку 155 и отменит свой документ.
                            // Остальные картинки будут печататься.
                            print_picture(hex_string, item);
                        }
                    }
                }
                catch (NpgsqlException ex)
                {
                    await MessageBoxHelper.Show($"Ошибка базы данных при получении картинок: {ex.Message}",
                        "Ошибка печати картинок акций", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
                }
                catch (Exception ex)
                {
                    await MessageBoxHelper.Show($"Произошла ошибка: {ex.Message}",
                        "Ошибка печати картинок акций", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
                }
            }
        }

        private void start_and_restart_beginMarkingCodeValidation(string mark, int check_type)
        {
            IFptr fptr = MainStaticClass.FPTR;

            if (!fptr.isOpened())
            {
                fptr.open();
            }

            // Запускаем проверку КМ
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
            //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_FOR_SALE);
            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);

            fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);

            if (check_type == 0)
            {
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);//LIBFPTR_MES_PIECE_SOLD
            }
            else if (check_type == 1)
            {
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_RETURN);
            }

            fptr.beginMarkingCodeValidation();
            if (fptr.errorCode() == 401)//процедура проверки кода уже запущена 
            {
                fptr.cancelMarkingCodeValidation();//прерываем ее и пробуем снова 
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_TYPE, AtolConstants.LIBFPTR_MCT12_AUTO);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE, mark);
                //fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_FOR_SALE);                
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_STATUS, AtolConstants.LIBFPTR_MES_PIECE_SOLD);
                fptr.setParam(AtolConstants.LIBFPTR_PARAM_MARKING_PROCESSING_MODE, 0);

                fptr.beginMarkingCodeValidation();
            }
        }

        public async Task CheckTaxationTypes(Window owner)
        {
            uint taxationTypes = 0;
            try
            {
                // ✅ РЕШЕНИЕ: Выносим тяжелое общение с драйвером АТОЛ в фоновый поток!
                // Чтобы UI не зависал, пока касса "думает"
                taxationTypes = await Task.Run(() =>
                {
                    IFptr fptr = MainStaticClass.FPTR;

                    if (!fptr.isOpened())
                    {
                        fptr.open();
                    }

                    fptr.setParam(AtolConstants.LIBFPTR_PARAM_FN_DATA_TYPE, AtolConstants.LIBFPTR_FNDT_REG_INFO);
                    fptr.fnQueryData();

                    if (fptr.errorCode() != 0)
                    {
                        throw new Exception(fptr.errorDescription().ToString());
                    }

                    return fptr.getParamInt(1062);
                });

                // ✅ Даем UI-потоку обработать накопившиеся события после ожидания Task.Run
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

                var taxationMapping = new Dictionary<uint, int>
                {
                    { 1, 1 },   // ОСН
                    { 4, 2 },   // УСН Доходы - Расходы
                    { 36, 3 },  // (УСНДоходы - Расходы) + Патент
                    { 2, 4 },   // УСН Доходы
                    { 34, 5 }   // УСНДоходы + Патент            
                };

                if (taxationMapping.TryGetValue(taxationTypes, out int expectedSystemTaxation) || (taxationTypes == 32))
                {
                    if (MainStaticClass.SystemTaxation != expectedSystemTaxation)
                    {
                        await ShowTaxationMismatchMessage(taxationTypes, MainStaticClass.SystemTaxation, owner);
                    }
                }
                else
                {
                    await MessageBoxHelper.Show("Неизвестная система налогообложения в фискальном регистраторе. Свяжитесь с бухгалтерией.", "Проверка системы налогообложения", MessageBoxButton.OK, MessageBoxType.Error, owner);
                }
            }
            catch (Exception ex)
            {
                // ✅ Тоже добавим пропуск очереди перед показом ошибки
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                await MessageBoxHelper.Show("Произошла ошибка при проверке системы налогообложения. Свяжитесь с поддержкой. " + ex.Message, "Проверка системы налогообложения", MessageBoxButton.OK, MessageBoxType.Error, owner);
            }
        }

        private async Task ShowTaxationMismatchMessage(uint taxationTypes, int systemTaxationInProgram, Window owner)
        {
            // Описание систем налогообложения в ФР
            var taxationDescriptionsFR = new Dictionary<uint, string>
    {
        { 1, "ОСН" },
        { 4, "УСН Доходы - Расходы" },
        { 36, "УСН Доходы - Расходы + Патент" },
        { 2, "УСН Доходы" },
        { 34, "УСН Доходы + Патент" },
        { 32, "Патент" }
    };

            // Описание систем налогообложения в программе
            var taxationDescriptionsProgram = new Dictionary<int, string>
    {
        { 1, "ОСН" },
        { 2, "УСН Доходы - Расходы" },
        { 3, "УСН Доходы - Расходы + Патент" },
        { 4, "УСН Доходы" },
        { 5, "УСН Доходы + Патент" }
    };

            // Получаем описание системы налогообложения в ФР
            string frTaxationDescription = taxationDescriptionsFR.TryGetValue(taxationTypes, out var frDescription)
                ? frDescription
                : "Неизвестная система";

            // Получаем описание системы налогообложения в программе
            string programTaxationDescription = taxationDescriptionsProgram.TryGetValue(systemTaxationInProgram, out var programDescription)
                ? programDescription
                : "Неизвестная система";

            // Формируем сообщение
            string message = $"Система налогообложения в фискальном регистраторе: {frTaxationDescription}.\n" +
                             $"Система налогообложения в программе: {programTaxationDescription}.\n" +
                             "Вам необходимо связаться с бухгалтерией для устранения расхождения.";

            await MessageBoxHelper.Show(message, "Проверка системы налогообложения", MessageBoxButton.OK, MessageBoxType.Error, owner);
        }


        public async Task<bool> check_marking_code(string mark, string num_doc, Dictionary<string, uint> cdn_markers_result_check, int check_type, Window owner = null)// ref Dictionary<string, uint> cdn_markers_result_check        
        {
            bool result = true;
            IFptr fptr = MainStaticClass.FPTR;

            if (!fptr.isOpened())
            {
                fptr.open();
            }

            mark = mark.Replace("vasya2021", "'");//На всякий случай

            fptr.setParam(1021, MainStaticClass.Cash_Operator);
            fptr.setParam(1203, MainStaticClass.CashOperatorInn);
            fptr.operatorLogin();

            start_and_restart_beginMarkingCodeValidation(mark, check_type);

            uint validationError = Convert.ToUInt16(fptr.errorCode());

            if (validationError == 0)
            {
                while (true)
                {
                    fptr.getMarkingCodeValidationStatus();
                    if (fptr.getParamBool(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY))
                    {
                        if (fptr.errorCode() != 0)
                        {
                            validationError = Convert.ToUInt16(fptr.errorCode());
                            MainStaticClass.write_cdn_log("PrintingUsingLibraries check_marking_code LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY 1", num_doc, mark, "4");
                        }
                        break;
                    }
                    if (fptr.errorCode() != 0)
                    {
                        validationError = Convert.ToUInt16(fptr.errorCode());
                        MainStaticClass.write_cdn_log("PrintingUsingLibraries check_marking_code LIBFPTR_PARAM_MARKING_CODE_VALIDATION_READY 2", num_doc, mark, "4");
                        break;
                    }
                }
            }
            if (validationError == 0)
            {
                validationError = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_ERROR);
            }
            if ((validationError != 0) && (validationError != 402) && (validationError != 421))
            {
                result = false;
                string error_decription = "check_marking_code Код ошибки = " + validationError + ";\r\nОписание ошибки " + fptr.errorDescription() + ";\r\n" + fptr.getParamString(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_ERROR_DESCRIPTION);
                await MessageBoxHelper.Show(error_decription, "Проверка кода маркировки", MessageBoxButton.OK, MessageBoxType.Error, owner ?? MainStaticClass.MainWindow);
                MainStaticClass.write_event_in_log(error_decription, "Документ", num_doc);
                fptr.declineMarkingCode();
                //check_validation_error_422(validationError);
            }
            else
            {
                // Подтверждаем реализацию товара с указанным КМ
                uint validationResult = fptr.getParamInt(AtolConstants.LIBFPTR_PARAM_MARKING_CODE_ONLINE_VALIDATION_RESULT);
                cdn_markers_result_check[mark] = validationResult;
                fptr.acceptMarkingCode();
            }

            return result;
        }
    }
}

