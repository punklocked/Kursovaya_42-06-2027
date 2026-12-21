using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using Kursach.Models;
using Kursach.Windows;

namespace Kursach.Pages;

public partial class RoomManagementPage : Page
{
    private readonly MainWindow _main;
    private string? _inviteCode;
    private bool _isInviteCodeVisible;

    public RoomManagementPage(MainWindow main)
    {
        InitializeComponent();
        _main = main;
        if (_main.CurrentUser is null || _main.CurrentRoom is null)
            throw new InvalidOperationException("Комната не выбрана.");
        var isAdministrator = _main.Data.GetRoleName(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId) == "Administrator";
        InviteCodePanel.Visibility = isAdministrator ? Visibility.Visible : Visibility.Collapsed;
        RoomSettingsPanel.Visibility = isAdministrator ? Visibility.Visible : Visibility.Collapsed;

        LoadRoomInformation();
    }

    private void LoadRoomInformation()
    {
        if (_main.CurrentUser is null || _main.CurrentRoom is null) return;

        var userId = _main.CurrentUser.UserId;
        var roomId = _main.CurrentRoom.RoomId;
        var room = _main.Data.GetRoom(userId, roomId);
        _main.CurrentRoom = room;
        RoomHeading.Text = room.RoomName;
        RoomNameInput.Text = room.RoomName;
        RoomDescriptionInput.Text = room.Description ?? string.Empty;

        var summary = _main.Data.GetRooms(userId).Single(item => item.Room.RoomId == roomId);
        var sections = _main.Data.GetSections(userId, roomId);
        var articles = _main.Data.GetArticles(userId, roomId).OrderByDescending(item => item.Article.UpdatedAt).ToList();
        var members = _main.Data.GetMembers(userId, roomId);

        MemberCountText.Text = members.Count.ToString();
        SectionCountText.Text = sections.Count.ToString();
        ArticleCountText.Text = summary.ArticleCount.ToString();
        PublishedCountText.Text = articles.Count(item => item.Article.Status == "Published").ToString();
        DraftCountText.Text = articles.Count(item => item.Article.Status == "Draft").ToString();
        ArchivedCountText.Text = articles.Count(item => item.Article.Status == "Archived").ToString();
        RecentArticlesList.ItemsSource = articles.Take(5).ToList();
    }

    private void ToggleInviteCode_Click(object sender, RoutedEventArgs e)
    {
        if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
        try
        {
            _isInviteCodeVisible = !_isInviteCodeVisible;
            if (_isInviteCodeVisible)
            {
                _inviteCode ??= _main.Data.GetInviteCode(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
                InviteCodeText.Text = _inviteCode;
                ShowInviteButton.Content = "Скрыть код";
                CopyInviteButton.Visibility = Visibility.Visible;
            }
            else
            {
                InviteCodeText.Text = "••••••••••";
                ShowInviteButton.Content = "Показать код";
                CopyInviteButton.Visibility = Visibility.Collapsed;
            }
        }
        catch (InvalidOperationException exception)
        {
            _isInviteCodeVisible = false;
            MessageBox.Show(exception.Message, "Код приглашения", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CopyInviteCode_Click(object sender, RoutedEventArgs e)
    {
        if (!_isInviteCodeVisible || string.IsNullOrEmpty(_inviteCode)) return;
        try
        {
            Clipboard.SetText(_inviteCode);
        }
        catch (ExternalException exception)
        {
            MessageBox.Show($"Не удалось скопировать код: {exception.Message}", "Код приглашения", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveRoom_Click(object sender, RoutedEventArgs e)
    {
        if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
        try
        {
            _main.Data.UpdateRoomDetails(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, RoomNameInput.Text, RoomDescriptionInput.Text);
            _main.CurrentRoom = _main.Data.GetRoom(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
            _main.ReloadRooms();
            LoadRoomInformation();
            MessageBox.Show("Настройки комнаты сохранены.", "Управление комнатой", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (InvalidOperationException exception)
        {
            MessageBox.Show(exception.Message, "Управление комнатой", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void DeleteRoom_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new DeleteConfirmationDialog(_main, "комнату"));

    private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();
}