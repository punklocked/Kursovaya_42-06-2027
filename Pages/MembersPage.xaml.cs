using System.Windows;
using System.Windows.Controls;

namespace Kursach.Pages
{
    public partial class MembersPage : Page
    {
        private readonly MainWindow _main;

        public MembersPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            MembersList.ItemsSource = _main.Members;
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void Invite_Click(object sender, RoutedEventArgs e) => MessageBox.Show("Код приглашения комнаты: DEV-4821", "Пригласить участника", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
