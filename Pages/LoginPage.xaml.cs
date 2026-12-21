using System.Windows;
using System.Windows.Controls;

namespace Kursach.Pages
{
    public partial class LoginPage : Page
    {
        private readonly MainWindow _main;

        public LoginPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginInput.Text) || string.IsNullOrWhiteSpace(PasswordInput.Password))
            {
                MessageBox.Show("Введите логин и пароль.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _main.CurrentUser = _main.Data.Authenticate(LoginInput.Text, PasswordInput.Password);
            if (_main.CurrentUser is null)
            {
                MessageBox.Show("Неверный логин или пароль.", "Авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _main.BeginAuthenticatedSession();
        }

        private void Register_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("RegistrationPage");
    }
}
