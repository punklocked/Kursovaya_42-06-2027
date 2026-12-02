using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Pages
{
    public partial class FavoritesPage : Page
    {
        private readonly MainWindow _main;

        public FavoritesPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            RefreshArticles();
        }

        private void RefreshArticles()
        {
            var search = SearchInput.Text.Trim();
            ArticlesList.ItemsSource = _main.Articles.Where(article => article.IsFavorite &&
                (article.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) || article.Summary.Contains(search, StringComparison.CurrentCultureIgnoreCase))).ToList();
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
    }
}
