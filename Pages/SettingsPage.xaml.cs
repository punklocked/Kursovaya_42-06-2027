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
            DarkThemeCheckBox.IsChecked = _main.IsDarkTheme;
        }

        private void SaveProfile_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Изменения профиля сохранены в демонстрационном режиме.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);

        private void Logout_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("LoginPage");

        private void Theme_Changed(object sender, RoutedEventArgs e)
        {
            if (_main is not null && DarkThemeCheckBox is not null)
                _main.ApplyTheme(DarkThemeCheckBox.IsChecked == true);
        }
    }
}
