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
            RoomTitle.Text = _main.CurrentRoomName;
            SectionsList.ItemsSource = _main.Sections;
            SectionsList.SelectedItem = _main.CurrentSection;
            RefreshArticles();
        }

        private void RefreshArticles()
        {
            var search = SearchInput.Text.Trim();
            ArticlesList.ItemsSource = _main.Articles.Where(article =>
                (string.IsNullOrEmpty(_main.CurrentSection) || article.Section == _main.CurrentSection) &&
                (article.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                 article.Summary.Contains(search, StringComparison.CurrentCultureIgnoreCase))).ToList();
            SectionTitle.Text = $"Статьи в разделе {_main.CurrentSection}";
        }

        private void Section_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SectionsList.SelectedItem is string section)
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
            if (sender is Button { Tag: DemoArticle article })
            {
                _main.CurrentArticle = article;
                _main.NavigateTo("ArticlePage");
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void CreateArticle_Click(object sender, RoutedEventArgs e) => _main.StartNewArticle();

        private void CreateSection_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new CreateSectionDialog(_main));

        private void DeleteSection_Click(object sender, RoutedEventArgs e)
        {
            if (SectionsList.SelectedItem is not string section)
            {
                MessageBox.Show("Выберите раздел.", "Удаление раздела", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            _main.CurrentSection = section;
            _main.OpenDialog(new DeleteConfirmationDialog(_main, "раздел"));
        }

        private void DeleteRoom_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new DeleteConfirmationDialog(_main, "комнату"));

        private void MoreActions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.ContextMenu is ContextMenu menu)
            {
                menu.PlacementTarget = button;
                _main.ApplyThemeToVisualTree(menu);
                menu.IsOpen = true;
            }
        }

        private void Members_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("MembersPage");
    }
}
