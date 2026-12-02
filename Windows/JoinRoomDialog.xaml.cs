using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Windows
{
    public partial class JoinRoomDialog : UserControl
    {
        private readonly MainWindow _main;

        public JoinRoomDialog(MainWindow main)
        {
            InitializeComponent();
            _main = main;
        }

        private void Join_Click(object sender, RoutedEventArgs e)
        {
            var code = InviteCodeInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(code))
            {
                MessageBox.Show("Введите код приглашения.", "Добавление комнаты", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _main.Rooms.Add(new DemoRoom { Name = $"Комната {code}", Description = "Комната добавлена по коду приглашения", MemberCount = 1, ArticleCount = 0 });
            _main.CloseDialog();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
