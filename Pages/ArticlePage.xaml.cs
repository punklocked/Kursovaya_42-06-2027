using System.Windows;
using System.Windows.Controls;
using System.IO;
using Microsoft.Win32;
using Kursach.Models;
using Kursach.Services;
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
            if (_main.CurrentUser is null || _main.CurrentRoom is null || _main.CurrentArticle is null)
                throw new InvalidOperationException("Статья или комната не выбрана.");
            RoomTitle.Text = _main.CurrentRoom.RoomName;
            _main.ReloadSections();
            SectionsList.ItemsSource = _main.IsArticleOpenedFromLibrary || _main.PreviewVersion is not null
                ? _main.Sections.Where(section => section.SectionId == _main.CurrentArticle.SectionId).ToList()
                : _main.Sections;
            SectionsList.DisplayMemberPath = nameof(Section.SectionName);
            SectionsList.SelectedItem = _main.Sections.FirstOrDefault(section => section.SectionId == _main.CurrentArticle.SectionId);
            ShowArticle(_main.CurrentArticle);
            RefreshArticles();
        }

        private void ShowArticle(Article article)
        {
            _main.CurrentArticle = article;
            ArticleTitle.Text = article.Title;
            ArticleMeta.Text = $"{article.Author.Login}    {article.UpdatedAt:dd.MM.yyyy HH:mm}    Версия {article.CurrentVersion}";
            DocumentContent.Load(ArticleContent, article.Content);
            var attachments = _main.Data.GetAttachments(_main.CurrentUser!.UserId, article.ArticleId);
            AttachmentsList.ItemsSource = attachments;
            AttachmentsPanel.Visibility = attachments.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            var previewingVersion = _main.PreviewVersion is not null;
            if (previewingVersion)
            {
                ArticleTitle.Text = _main.PreviewVersion!.Title;
                ArticleMeta.Text = $"Архивная версия {_main.PreviewVersion.VersionNumber}    {_main.PreviewVersion.ChangedAt:dd.MM.yyyy HH:mm}";
                DocumentContent.Load(ArticleContent, _main.PreviewVersion.Content);
            }
            var roleName = _main.Data.GetRoleName(_main.CurrentUser.UserId, _main.CurrentRoom!.RoomId);
            var canEdit = !previewingVersion && (roleName == "Administrator" ||
                roleName == "Author" && article.AuthorId == _main.CurrentUser.UserId);
            EditButton.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
            EditOptionsButton.Visibility = canEdit ? Visibility.Visible : Visibility.Collapsed;
            HistoryButton.Visibility = previewingVersion ? Visibility.Collapsed : Visibility.Visible;
            FavoriteButton.Visibility = Visibility.Visible;
            FavoriteButton.IsEnabled = !previewingVersion;
            FavoriteButton.Content = _main.Data.IsFavorite(_main.CurrentUser.UserId, article.ArticleId)
                ? "В избранном" : "Добавить в избранное";
        }

        private void RefreshArticles()
        {
            if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
            var section = SectionsList.SelectedItem as Section;
            ArticlesList.ItemsSource = _main.Data.GetArticles(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, section?.SectionId);
        }

        private void Section_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_main is null || ArticlesList is null) return;
            if (SectionsList.SelectedItem is Section section)
            {
                _main.CurrentSection = section;
                if (_main.CurrentArticle?.SectionId != section.SectionId)
                {
                    var firstArticle = _main.Data.GetArticles(_main.CurrentUser!.UserId, _main.CurrentRoom!.RoomId, section.SectionId).FirstOrDefault();
                    if (firstArticle is not null)
                    {
                        _main.PreviewVersion = null;
                        ShowArticle(_main.Data.GetArticle(_main.CurrentUser.UserId, firstArticle.Article.ArticleId));
                    }
                    else
                    {
                        _main.PreviewVersion = null;
                        ClearArticle();
                    }
                }
            }
            RefreshArticles();
        }

        private void ClearArticle()
        {
            _main.CurrentArticle = null;
            ArticleTitle.Text = string.Empty;
            ArticleMeta.Text = string.Empty;
            ArticleContent.Document = new System.Windows.Documents.FlowDocument();
            AttachmentsList.ItemsSource = null;
            AttachmentsPanel.Visibility = Visibility.Collapsed;
            EditButton.Visibility = Visibility.Collapsed;
            EditOptionsButton.Visibility = Visibility.Collapsed;
            HistoryButton.Visibility = Visibility.Collapsed;
            FavoriteButton.Visibility = Visibility.Collapsed;
        }

        private void SelectArticle_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button { Tag: ArticleListItem item })
            {
                _main.PreviewVersion = null;
                _main.CurrentSection = _main.Sections.FirstOrDefault(section => section.SectionId == item.Article.SectionId);
                ShowArticle(_main.Data.GetArticle(_main.CurrentUser!.UserId, item.Article.ArticleId));
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            _main.IsCreatingArticle = false;
            _main.NavigateTo("ArticleEditPage");
        }

        private void EditOptions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button)
            {
                EditOptionsPopup.PlacementTarget = button;
                EditOptionsPopup.IsOpen = !EditOptionsPopup.IsOpen;
            }
        }

        private void History_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("ArticleHistoryPage");

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            EditOptionsPopup.IsOpen = false;
            _main.OpenDialog(new DeleteConfirmationDialog(_main, "статью"));
        }

        private void Favorite_Click(object sender, RoutedEventArgs e)
        {
            if (_main.CurrentUser is null || _main.CurrentArticle is null) return;
            var isFavorite = FavoriteButton.Content?.ToString() == "В избранном";
            _main.Data.SetFavorite(_main.CurrentUser.UserId, _main.CurrentArticle.ArticleId, !isFavorite);
            FavoriteButton.Content = isFavorite ? "Добавить в избранное" : "В избранном";
        }

        private void Download_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: ArticleAttachment attachment } || !System.IO.File.Exists(attachment.FilePath))
            {
                MessageBox.Show("Файл вложения не найден на этом компьютере.", "Скачать вложение", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var dialog = new SaveFileDialog { FileName = attachment.FileName, Title = "Сохранить вложение" };
            if (dialog.ShowDialog() != true) return;
            try
            {
                System.IO.File.Copy(attachment.FilePath, dialog.FileName, overwrite: true);
            }
            catch (IOException exception)
            {
                MessageBox.Show($"Не удалось сохранить файл: {exception.Message}", "Скачать вложение", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (UnauthorizedAccessException exception)
            {
                MessageBox.Show($"Нет доступа для сохранения файла: {exception.Message}", "Скачать вложение", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
