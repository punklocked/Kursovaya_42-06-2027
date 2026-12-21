using System.Windows;
using System.Windows.Controls;
using Kursach.Models;
using Kursach.Windows;

namespace Kursach.Pages
{
    public partial class RoomsPage : Page
    {
        private readonly MainWindow _main;

        public RoomsPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            _main.ReloadRooms();
            RoomsList.ItemsSource = _main.Rooms;
        }

        private void CreateRoom_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new CreateRoomDialog(_main));

        private void JoinRoom_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new JoinRoomDialog(_main));

        private void OpenRoom_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: RoomListItem room })
            {
                _main.CurrentRoom = room.Room;
                _main.CurrentSection = null;
                _main.NavigateTo("RoomPage");
            }
        }

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_main is null || RoomsList is null) return;
            var search = SearchInput.Text.Trim();
            RoomsList.ItemsSource = _main.Rooms.Where(room => room.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                room.Description.Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }
    }
}
