using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Pages
{
    public partial class MyArticlesPage : Page
    {
        private readonly MainWindow _main;

        public MyArticlesPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null) throw new InvalidOperationException("Пользователь не авторизован.");
            StatusFilter.SelectedIndex = 0;
            RefreshArticles();
        }

        private void RefreshArticles()
        {
            if (_main.CurrentUser is null) return;
            var status = (StatusFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            var articles = _main.Data.GetMyArticles(_main.CurrentUser.UserId, status);
            var search = SearchInput.Text.Trim();
            ArticlesList.ItemsSource = articles.Where(article =>
                (article.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                 article.SearchText.Contains(search, StringComparison.CurrentCultureIgnoreCase))).ToList();
        }

        private void Search_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_main is not null && ArticlesList is not null) RefreshArticles();
        }

        private void StatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_main is not null && ArticlesList is not null) RefreshArticles();
        }

        private void OpenArticle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: ArticleListItem item })
            {
                if (_main.CurrentUser is null) return;
                _main.CurrentRoom = _main.Data.GetRoom(_main.CurrentUser.UserId, item.Article.Section.RoomId);
                _main.ReloadSections();
                _main.CurrentSection = _main.Sections.FirstOrDefault(section => section.SectionId == item.Article.SectionId);
                _main.CurrentArticle = _main.Data.GetArticle(_main.CurrentUser.UserId, item.Article.ArticleId);
                _main.PreviewVersion = null;
                _main.IsArticleOpenedFromLibrary = true;
                _main.NavigateTo("ArticlePage");
            }
        }

        private void CreateArticle_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _main.StartNewArticle();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Создание статьи", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
