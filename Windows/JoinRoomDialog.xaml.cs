using System.Windows;
using System.Windows.Controls;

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
            if (_main.CurrentUser is null) return;
            try
            {
                _main.Data.JoinRoom(_main.CurrentUser.UserId, code);
                _main.ReloadRooms();
                _main.CloseDialog();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Добавление комнаты", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
