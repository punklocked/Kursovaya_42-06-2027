using System.Windows;
using System.Windows.Controls;
using Kursach.Models;
using Kursach.Windows;

namespace Kursach.Pages
{
    public partial class RoomPage : Page
    {
        private readonly MainWindow _main;

        public RoomPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null || _main.CurrentRoom is null)
                throw new InvalidOperationException("Комната не выбрана.");
            RoomTitle.Text = _main.CurrentRoom.RoomName;
            SectionsList.ItemsSource = _main.Sections;
            SectionsList.DisplayMemberPath = nameof(Section.SectionName);
            _main.ReloadSections();
            var roleName = _main.Data.GetRoleName(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
            var isAdministrator = roleName == "Administrator";
            SectionsList.SelectedItem = _main.Sections.FirstOrDefault(section => section.SectionId == _main.CurrentSection?.SectionId)
                ?? _main.Sections.FirstOrDefault();
            _main.CurrentSection = SectionsList.SelectedItem as Section;
            CreateSectionButton.Visibility = isAdministrator ? Visibility.Visible : Visibility.Collapsed;
            DeleteSectionButton.Visibility = isAdministrator ? Visibility.Visible : Visibility.Collapsed;
            MembersButton.Visibility = Visibility.Visible;
            RoomManagementButton.Visibility = Visibility.Visible;
            RoomManagementButton.Content = isAdministrator ? "Управление комнатой" : "Статистика комнаты";
            CreateArticleButton.Visibility = roleName is "Administrator" or "Author" ? Visibility.Visible : Visibility.Collapsed;
            StatusFilter.SelectedIndex = 0;
            AuthorFilter.Items.Add(new ComboBoxItem { Content = "Все авторы", Tag = string.Empty });
            foreach (var author in _main.Data.GetArticles(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId)
                         .Select(item => item.Article.Author).DistinctBy(user => user.UserId).OrderBy(user => user.Login))
                AuthorFilter.Items.Add(new ComboBoxItem { Content = author.Login, Tag = author.UserId.ToString() });
            AuthorFilter.SelectedIndex = 0;
            RefreshArticles();
        }

        private void RefreshArticles()
        {
            if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
            var section = SectionsList.SelectedItem as Section;
            _main.CurrentSection = section;
            var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            var authorTag = (AuthorFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            var authorId = int.TryParse(authorTag, out var selectedAuthorId) ? selectedAuthorId : (int?)null;
            var articles = _main.Data.GetArticles(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId,
                section?.SectionId, authorId, status);
            var search = SearchInput.Text.Trim();
            ArticlesList.ItemsSource = articles.Where(article => article.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                article.SearchText.Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToList();
            SectionTitle.Text = section is null ? "Статьи" : $"Статьи в разделе {section.SectionName}";
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_main is not null && ArticlesList is not null) RefreshArticles();
        }

        private void Section_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SectionsList.SelectedItem is Section section)
            {
                _main.CurrentSection = section;
                if (ArticlesList is not null) RefreshArticles();
            }
        }

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_main is not null && ArticlesList is not null) RefreshArticles();
        }

        private void OpenArticle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: ArticleListItem item })
            {
                if (_main.CurrentUser is null) return;
                _main.CurrentArticle = _main.Data.GetArticle(_main.CurrentUser.UserId, item.Article.ArticleId);
                _main.PreviewVersion = null;
                _main.IsArticleOpenedFromLibrary = false;
                _main.NavigateTo("ArticlePage");
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void CreateArticle_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _main.StartNewArticle();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Создание статьи", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CreateSection_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new CreateSectionDialog(_main));

        private void DeleteSection_Click(object sender, RoutedEventArgs e)
        {
            if (SectionsList.SelectedItem is not Section section)
            {
                MessageBox.Show("Выберите раздел.", "Удаление раздела", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _main.OpenDialog(new DeleteConfirmationDialog(_main, "раздел"));
        }

        private void Members_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("MembersPage");

        private void RoomManagement_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("RoomManagementPage");

        private void RoomOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button) return;
            RoomOptionsPopup.PlacementTarget = button;
            RoomOptionsPopup.IsOpen = !RoomOptionsPopup.IsOpen;
        }

        private void LeaveRoom_Click(object sender, RoutedEventArgs e)
        {
            RoomOptionsPopup.IsOpen = false;
            if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
            if (MessageBox.Show($"Покинуть комнату «{_main.CurrentRoom.RoomName}»?", "Выход из комнаты",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                _main.Data.LeaveRoom(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId);
                _main.CurrentRoom = null;
                _main.CurrentSection = null;
                _main.CurrentArticle = null;
                _main.PreviewVersion = null;
                _main.IsArticleOpenedFromLibrary = false;
                _main.ReloadSections();
                _main.ReloadRooms();
                _main.NavigateToRoomsAfterRoomExit();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Выход из комнаты", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
