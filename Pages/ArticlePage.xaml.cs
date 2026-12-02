using System.Windows;
using System.Windows.Controls;
using Kursach.Models;
using Kursach.Windows;

namespace Kursach.Pages
{
    public partial class ArticlePage : Page
    {
        private readonly MainWindow _main;

        public ArticlePage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            SectionsList.ItemsSource = _main.Sections;
            SectionsList.SelectedItem = _main.CurrentArticle?.Section ?? _main.CurrentSection;
            ShowArticle(_main.CurrentArticle ?? _main.Articles.First());
            RefreshArticles();
        }

        private void ShowArticle(DemoArticle article)
        {
            _main.CurrentArticle = article;
            ArticleTitle.Text = article.Title;
            ArticleMeta.Text = $"{article.Author}    {article.Date}";
            ArticleContent.Text = string.IsNullOrWhiteSpace(article.Content) ? article.Summary : article.Content;
            FavoriteButton.Content = article.IsFavorite ? "В избранном" : "Добавить в избранное";
        }

        private void RefreshArticles()
        {
            var section = SectionsList.SelectedItem as string ?? _main.CurrentSection;
            ArticlesList.ItemsSource = _main.Articles.Where(article => article.Section == section).ToList();
        }

        private void Section_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_main is null || ArticlesList is null) return;
            if (SectionsList.SelectedItem is string section) _main.CurrentSection = section;
            RefreshArticles();
        }

        private void SelectArticle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: DemoArticle article }) ShowArticle(article);
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void Edit_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("ArticleEditPage");

        private void EditOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.ContextMenu is ContextMenu menu)
            {
                menu.PlacementTarget = button;
                _main.ApplyThemeToVisualTree(menu);
                menu.IsOpen = true;
            }
        }

        private void History_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("ArticleHistoryPage");

        private void Delete_Click(object sender, RoutedEventArgs e) => _main.OpenDialog(new DeleteConfirmationDialog(_main, "статью"));

        private void Favorite_Click(object sender, RoutedEventArgs e)
        {
            if (_main.CurrentArticle is not DemoArticle article) return;
            article.IsFavorite = !article.IsFavorite;
            FavoriteButton.Content = article.IsFavorite ? "В избранном" : "Добавить в избранное";
        }

        private void Download_Click(object sender, RoutedEventArgs e) { }
    }
}
