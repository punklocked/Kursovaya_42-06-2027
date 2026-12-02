using System.Windows;
using System.Windows.Controls;

namespace Kursach.Pages
{
    public partial class ArticleHistoryPage : Page
    {
        private readonly MainWindow _main;

        public ArticleHistoryPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            ArticleTitle.Text = _main.CurrentArticle?.Title ?? "Статья";
            VersionsList.ItemsSource = new[]
            {
                new { Title = "Версия 3 · Сегодня, 14:32", Summary = "Алексей Смирнов · Текущая версия" },
                new { Title = "Версия 2 · Вчера, 18:05", Summary = "Иван Иванов · Обновлено содержание" },
                new { Title = "Версия 1 · 20.11.2026", Summary = "Иван Иванов · Статья создана" }
            };
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void ViewVersion_Click(object sender, RoutedEventArgs e) { }
    }
}
