using System.Windows;
using System.Windows.Controls;

namespace Kursach.Pages
{
    public partial class SettingsPage : Page
    {
        private readonly MainWindow _main;

        public SettingsPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null) throw new InvalidOperationException("Пользователь не авторизован.");
            LoginInput.Text = _main.CurrentUser.Login;
            EmailInput.Text = _main.CurrentUser.Email;
            ThemeComboBox.SelectedValue = _main.IsDarkTheme ? "Dark" : "Light";
        }

        private void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_main.CurrentUser is null) return;
            if (string.IsNullOrWhiteSpace(LoginInput.Text) || string.IsNullOrWhiteSpace(EmailInput.Text))
            {
                MessageBox.Show("Укажите логин и почту.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                _main.Data.UpdateProfile(_main.CurrentUser.UserId, LoginInput.Text, EmailInput.Text, _main.CurrentUser.Bio);
                _main.CurrentUser.Login = LoginInput.Text.Trim();
                _main.CurrentUser.Email = EmailInput.Text.Trim();
                MessageBox.Show("Профиль сохранён.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e) => _main.SignOut();

        private void Theme_Changed(object sender, RoutedEventArgs e)
        {
            if (_main is not null && ThemeComboBox?.SelectedValue is string theme)
                _main.ApplyTheme(theme == "Dark");
        }
    }
}
