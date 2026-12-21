using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Pages
{
    public partial class MembersPage : Page
    {
        private readonly MainWindow _main;
        private readonly bool _canManageMembers;

        public MembersPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null || _main.CurrentRoom is null)
                throw new InvalidOperationException("Комната не выбрана.");
            _canManageMembers = _main.Data.GetRoleName(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId) == "Administrator";
            RoomHeading.Text = $"Участники комнаты — {_main.CurrentRoom.RoomName}";
            ReloadMembers();
        }

        private void ReloadMembers()
        {
            if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
            MembersList.ItemsSource = _main.Data.GetMembers(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
        }

        private void RoleComboBox_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not ComboBox { Tag: RoomMemberListItem item } comboBox) return;
            comboBox.Visibility = _canManageMembers ? Visibility.Visible : Visibility.Collapsed;
            comboBox.IsEnabled = _canManageMembers && item.User.UserId != _main.CurrentUser?.UserId && item.Role.RoleName != "Administrator";
            if (!_canManageMembers) return;
            comboBox.SelectedValue = item.Membership.RoleId;
            comboBox.SelectionChanged += Role_SelectionChanged;
        }

        private void RemoveMemberButton_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: RoomMemberListItem item } button) return;
            button.Visibility = _canManageMembers && item.User.UserId != _main.CurrentUser?.UserId && item.Role.RoleName != "Administrator"
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void RemoveMember_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: RoomMemberListItem item } || _main.CurrentUser is null || _main.CurrentRoom is null)
                return;
            if (item.Role.RoleName == "Administrator")
            {
                MessageBox.Show("Администратора нельзя выгнать из комнаты.", "Удаление участника", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (MessageBox.Show($"Удалить участника «{item.Name}» из комнаты?", "Удаление участника",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                _main.Data.RemoveMember(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, item.User.UserId);
                ReloadMembers();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Удаление участника", MessageBoxButton.OK, MessageBoxImage.Warning);
                ReloadMembers();
            }
        }

        private void Role_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is not ComboBox { Tag: RoomMemberListItem item, SelectedValue: int roleId } ||
                _main.CurrentUser is null || _main.CurrentRoom is null || roleId == item.Membership.RoleId) return;
            var roleName = item.AvailableRoles.FirstOrDefault(role => role.RoleId == roleId)?.Name;
            if (roleName == "Administrator" &&
                MessageBox.Show($"Назначить участника «{item.Name}» администратором? После назначения его роль нельзя будет изменить.",
                    "Назначение администратора", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                ReloadMembers();
                return;
            }
            if (MessageBox.Show($"Изменить роль участника «{item.Name}»?", "Изменение роли",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                ReloadMembers();
                return;
            }
            try
            {
                _main.Data.ChangeMemberRole(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, item.User.UserId, roleId);
                ReloadMembers();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Изменение роли", MessageBoxButton.OK, MessageBoxImage.Warning);
                ReloadMembers();
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();
    }
}
