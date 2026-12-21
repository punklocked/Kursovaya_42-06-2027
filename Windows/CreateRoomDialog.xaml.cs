using System.Windows;
using System.Windows.Controls;

namespace Kursach.Windows
{
    public partial class CreateRoomDialog : UserControl
    {
        private readonly MainWindow _main;

        public CreateRoomDialog(MainWindow main)
        {
            InitializeComponent();
            _main = main;
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            var name = NameInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Укажите название комнаты.", "Создание комнаты", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_main.CurrentUser is null) return;
            try
            {
                _main.CurrentRoom = _main.Data.CreateRoom(_main.CurrentUser.UserId, name, DescriptionInput.Text);
                _main.ReloadRooms();
                _main.CloseDialog();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Создание комнаты", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
