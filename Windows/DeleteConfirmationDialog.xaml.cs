using System.Windows;
using System.Windows.Controls;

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
            if (_main.CurrentUser is null)
                return;
            try
            {
                if (_target == "комнату" && _main.CurrentRoom is not null)
                {
                    _main.Data.DeleteRoom(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
                    _main.CurrentRoom = null;
                    _main.ReloadRooms();
                    _main.NavigateToRoomsAfterRoomExit();
                }
                else if (_target == "раздел" && _main.CurrentRoom is not null && _main.CurrentSection is not null)
                {
                    _main.Data.DeleteSection(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, _main.CurrentSection.SectionId);
                    _main.CurrentSection = null;
                    _main.ReloadSections();
                    _main.NavigateReplacingCurrent("RoomPage");
                }
                else if (_target == "статью" && _main.CurrentArticle is not null)
                {
                    _main.Data.DeleteArticle(_main.CurrentUser.UserId, _main.CurrentArticle.ArticleId);
                    _main.CurrentArticle = null;
                    _main.NavigateReplacingCurrent("RoomPage");
                }
                _main.CloseDialog();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Удаление", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
