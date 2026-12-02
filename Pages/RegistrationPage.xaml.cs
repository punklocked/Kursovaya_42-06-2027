using System.Windows;
using System.Windows.Controls;

namespace Kursach.Pages
{
    public partial class RegistrationPage : Page
    {
        private readonly MainWindow _main;

        public RegistrationPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginInput.Text) || string.IsNullOrWhiteSpace(EmailInput.Text) ||
                string.IsNullOrWhiteSpace(PasswordInput.Password))
            {
                MessageBox.Show("Заполните все поля.", "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (PasswordInput.Password != ConfirmPasswordInput.Password)
            {
                MessageBox.Show("Пароли не совпадают.", "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _main.NavigateTo("RoomsPage");
        }

        private void Login_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("LoginPage");
    }
}
