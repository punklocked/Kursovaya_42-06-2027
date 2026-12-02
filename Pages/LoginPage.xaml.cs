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

        private void Login_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("RoomsPage");

        private void Register_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("RegistrationPage");
    }
}
