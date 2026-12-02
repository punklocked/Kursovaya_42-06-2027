using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using Kursach.Models;

namespace Kursach.Pages
{
    public partial class ArticleEditPage : Page
    {
        private readonly MainWindow _main;

        public ArticleEditPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentArticle is DemoArticle article)
            {
                TitleInput.Text = article.Title;
                FavoriteCheckBox.IsChecked = article.IsFavorite;
                SectionComboBox.ItemsSource = _main.Sections;
                SectionComboBox.SelectedItem = article.Section;
                foreach (ComboBoxItem item in StatusComboBox.Items)
                    if (Equals(item.Content?.ToString(), article.Status)) StatusComboBox.SelectedItem = item;
                if (!string.IsNullOrWhiteSpace(article.Content))
                    ArticleEditor.Document = new FlowDocument(new Paragraph(new Run(article.Content)));
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleInput.Text))
            {
                MessageBox.Show("Укажите название статьи.", "Создание статьи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var article = _main.CurrentArticle ?? new DemoArticle();
            article.Title = TitleInput.Text.Trim();
            article.Section = SectionComboBox.SelectedItem as string ?? "Frontend";
            article.Status = (StatusComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Черновик";
            article.IsFavorite = FavoriteCheckBox.IsChecked == true;
            article.Content = new TextRange(ArticleEditor.Document.ContentStart, ArticleEditor.Document.ContentEnd).Text.Trim();
            article.Summary = article.Content.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            _main.CreateArticle(article);
            _main.NavigateTo("ArticlePage");
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.NavigateTo(_main.IsCreatingArticle ? "RoomPage" : "ArticlePage");

        private void AttachFile_Click(object sender, RoutedEventArgs e) { }
    }
}
