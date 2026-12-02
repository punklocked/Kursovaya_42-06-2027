using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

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
            _main.Rooms.Add(new DemoRoom { Name = name, Description = DescriptionInput.Text.Trim(), MemberCount = 1, ArticleCount = 0 });
            _main.CloseDialog();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
