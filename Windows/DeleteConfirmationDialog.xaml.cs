using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Windows
{
    public partial class DeleteConfirmationDialog : UserControl
    {
        private readonly MainWindow _main;
        private readonly string _target;

        public DeleteConfirmationDialog(MainWindow main, string target)
        {
            InitializeComponent();
            _main = main;
            _target = target;
            ConfirmationText.Text = $"Вы действительно хотите удалить {_target}? Это действие нельзя отменить.";
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (_target == "комнату")
            {
                var room = _main.Rooms.FirstOrDefault(item => item.Name == _main.CurrentRoomName);
                if (room is not null) _main.Rooms.Remove(room);
                _main.NavigateTo("RoomsPage");
            }
            else if (_target == "раздел")
            {
                if (_main.Sections.Contains(_main.CurrentSection)) _main.Sections.Remove(_main.CurrentSection);
                _main.NavigateTo("RoomPage");
            }
            else if (_target == "статью" && _main.CurrentArticle is DemoArticle article)
            {
                _main.DeleteArticle(article);
                _main.NavigateTo("RoomPage");
            }
            _main.CloseDialog();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
