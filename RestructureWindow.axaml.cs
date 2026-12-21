using Avalonia.Controls;

namespace Cash8Avalon
{
    public partial class RestructureWindow : Window
    {
        private bool _allowClose = false;

        public RestructureWindow()
        {
            InitializeComponent();
        }

        // Обновление строки статуса: "Выполняется запрос N из M…"
        public void SetStatus(string text)
        {
            StatusText.Text = text;
        }

        // Программное закрытие (разрешённое)
        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        // Запрещаем пользователю закрывать окво вручную (Alt+F4 и т.п.),
        // пока реструктуризация не закончена
        protected override void OnClosing(WindowClosingEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                return;
            }
            base.OnClosing(e);
        }
    }
}