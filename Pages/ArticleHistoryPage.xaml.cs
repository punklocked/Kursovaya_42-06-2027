using System.Windows;
using System.Windows.Controls;
using Kursach.Models;

namespace Kursach.Pages
{
    public partial class ArticleHistoryPage : Page
    {
        private readonly MainWindow _main;

        public ArticleHistoryPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null || _main.CurrentArticle is null)
                throw new InvalidOperationException("Статья не выбрана.");
            ArticleTitle.Text = _main.CurrentArticle.Title;
            VersionsList.ItemsSource = _main.Data.GetArticleVersions(_main.CurrentUser.UserId, _main.CurrentArticle.ArticleId);
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void ViewVersion_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: ArticleVersion version })
            {
                _main.PreviewVersion = version;
                _main.NavigateTo("ArticlePage");
            }
        }
    }
}
