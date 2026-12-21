using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using Microsoft.Win32;
using Kursach.Models;
using Kursach.Services;
using DbSection = Kursach.Models.Section;

namespace Kursach.Pages
{
    public partial class ArticleEditPage : Page
    {
        private readonly MainWindow _main;
        private readonly List<PendingAttachmentItem> _pendingAttachments = [];
        private TextPointer? _lastSelectionStart;
        private TextPointer? _lastSelectionEnd;
        private double _selectedImageWidth = 480;

        private sealed class PendingAttachmentItem
        {
            public PendingAttachmentItem(string filePath) => FilePath = filePath;

            public string FilePath { get; }
            public string FileName => Path.GetFileName(FilePath);
        }

        public ArticleEditPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            FontSizeComboBox.SelectedItem = FontSizeComboBox.Items.OfType<ComboBoxItem>()
                .First(item => item.Content?.ToString() == "14");
            FontColorComboBox.SelectedItem = FontColorComboBox.Items.OfType<ComboBoxItem>()
                .First(item => item.Tag?.ToString() == "Base");
            if (_main.CurrentUser is null || _main.CurrentRoom is null)
                throw new InvalidOperationException("Комната не выбрана.");
            _main.ReloadSections();
            SectionComboBox.ItemsSource = _main.Sections;
            if (_main.CurrentArticle is Article article)
            {
                _main.IsCreatingArticle = false;
                EditorHeading.Text = "Редактирование статьи";
                TitleInput.Text = article.Title;
                FavoriteCheckBox.IsChecked = _main.Data.IsFavorite(_main.CurrentUser.UserId, article.ArticleId);
                SectionComboBox.SelectedItem = _main.Sections.FirstOrDefault(section => section.SectionId == article.SectionId);
                foreach (ComboBoxItem item in StatusComboBox.Items)
                    if (Equals(item.Tag?.ToString(), article.Status)) StatusComboBox.SelectedItem = item;
                DocumentContent.Load(ArticleEditor, article.Content);
                CaptureEditorSelection();
                ExistingAttachmentsList.ItemsSource = _main.Data.GetAttachments(_main.CurrentUser.UserId, article.ArticleId);
            }
            else
            {
                _main.IsCreatingArticle = true;
                _main.CurrentArticle = null;
                SectionComboBox.SelectedItem = _main.Sections.FirstOrDefault(section => section.SectionId == _main.CurrentSection?.SectionId)
                    ?? _main.Sections.FirstOrDefault();
                StatusComboBox.SelectedIndex = 0;
                CaptureEditorSelection();
            }
            UpdateFormattingButtonStates();
        }

        private void ImageSize_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: string widthText } selectedItem || !double.TryParse(widthText, out var width))
                return;

            _selectedImageWidth = width;
            foreach (var item in ImageSizeOptions.Children.OfType<Button>())
                item.Content = ReferenceEquals(item, selectedItem) ? $"✓ {item.Tag} px" : $"{item.Tag} px";
            ImageSettingsPopup.IsOpen = false;
        }

        private void ToggleImageSizeOptions_Click(object sender, RoutedEventArgs e)
        {
            ImageSizeOptions.Visibility = ImageSizeOptions.Visibility == Visibility.Visible
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TitleInput.Text))
            {
                MessageBox.Show("Укажите название статьи.", "Создание статьи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_main.CurrentUser is null || SectionComboBox.SelectedItem is not DbSection section ||
                StatusComboBox.SelectedItem is not ComboBoxItem statusItem)
            {
                MessageBox.Show("Выберите раздел и статус статьи.", "Сохранение статьи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var existingId = !_main.IsCreatingArticle ? _main.CurrentArticle?.ArticleId : null;
                var saved = _main.Data.SaveArticle(_main.CurrentUser.UserId, existingId, section.SectionId, TitleInput.Text,
                    DocumentContent.Serialize(ArticleEditor), statusItem.Tag?.ToString() ?? "Draft",
                    FavoriteCheckBox.IsChecked == true, ChangeDescriptionInput.Text);
                Exception? attachmentError = null;
                foreach (var attachment in _pendingAttachments)
                {
                    try
                    {
                        _main.Data.AddAttachment(_main.CurrentUser.UserId, saved.ArticleId, attachment.FilePath);
                    }
                    catch (IOException exception)
                    {
                        attachmentError ??= exception;
                    }
                    catch (InvalidOperationException exception)
                    {
                        attachmentError ??= exception;
                    }
                }

                _main.CurrentArticle = _main.Data.GetArticle(_main.CurrentUser.UserId, saved.ArticleId);
                _main.CurrentSection = section;
                _main.PreviewVersion = null;
                _main.IsCreatingArticle = false;
                _main.NavigateToAfterArticleEdit(existingId.HasValue);
                if (attachmentError is not null)
                    MessageBox.Show($"Статья сохранена, но не все вложения удалось добавить: {attachmentError.Message}",
                        "Вложения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Сохранение статьи", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.NavigateBack();

        private void AttachFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Multiselect = true, Title = "Выберите вложения" };
            if (dialog.ShowDialog() != true) return;

            if (_main.CurrentArticle is Article article && !_main.IsCreatingArticle && _main.CurrentUser is not null)
            {
                foreach (var path in dialog.FileNames)
                {
                    try
                    {
                        _main.Data.AddAttachment(_main.CurrentUser.UserId, article.ArticleId, path);
                    }
                    catch (InvalidOperationException exception)
                    {
                        MessageBox.Show(exception.Message, "Прикрепление файла", MessageBoxButton.OK, MessageBoxImage.Warning);
                        continue;
                    }
                }
                ExistingAttachmentsList.ItemsSource = _main.Data.GetAttachments(_main.CurrentUser.UserId, article.ArticleId);
                return;
            }

            foreach (var path in dialog.FileNames)
                if (!_pendingAttachments.Any(attachment =>
                        attachment.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase)))
                {
                    var attachment = new PendingAttachmentItem(path);
                    _pendingAttachments.Add(attachment);
                    PendingAttachmentsList.Items.Add(attachment);
                }
        }

        private void RemovePendingAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: PendingAttachmentItem attachment }) return;

            _pendingAttachments.Remove(attachment);
            PendingAttachmentsList.Items.Remove(attachment);
        }

        private void RemoveAttachment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { Tag: ArticleAttachment attachment } || _main.CurrentUser is null || _main.CurrentArticle is null) return;
            try
            {
                _main.Data.DeleteAttachment(_main.CurrentUser.UserId, attachment.AttachmentId);
                ExistingAttachmentsList.ItemsSource = _main.Data.GetAttachments(_main.CurrentUser.UserId, _main.CurrentArticle.ArticleId);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Удаление вложения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Bold_Click(object sender, RoutedEventArgs e) => ExecuteEditorCommand(EditingCommands.ToggleBold);

        private void Italic_Click(object sender, RoutedEventArgs e) => ExecuteEditorCommand(EditingCommands.ToggleItalic);

        private void AlignLeft_Click(object sender, RoutedEventArgs e) => ExecuteEditorCommand(EditingCommands.AlignLeft);

        private void AlignCenter_Click(object sender, RoutedEventArgs e) => ExecuteEditorCommand(EditingCommands.AlignCenter);

        private void AlignRight_Click(object sender, RoutedEventArgs e) => ExecuteEditorCommand(EditingCommands.AlignRight);

        private void Bullets_Click(object sender, RoutedEventArgs e)
        {
            InsertActionsPopup.IsOpen = false;
            ExecuteEditorCommand(EditingCommands.ToggleBullets);
        }

        private void FontSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FontSizeComboBox.SelectedItem is ComboBoxItem { Content: string value } && double.TryParse(value, out var size))
                ApplyEditorProperty(TextElement.FontSizeProperty, size);
        }

        private void FontColor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (FontColorComboBox.SelectedItem is not ComboBoxItem { Tag: string color }) return;
            var foreground = color == "Base"
                ? Application.Current.TryFindResource("Theme.Editor.Foreground") as Brush
                    ?? throw new InvalidOperationException("Не найден базовый цвет текста для текущей темы.")
                : new BrushConverter().ConvertFromString(color) as Brush;
            ApplyEditorProperty(TextElement.ForegroundProperty, foreground);
        }

        private void MoreEditorActions_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button) return;
            var popup = ReferenceEquals(button, ImageSettingsButton) ? ImageSettingsPopup : InsertActionsPopup;
            if (ReferenceEquals(popup, ImageSettingsPopup) && !popup.IsOpen)
                ImageSizeOptions.Visibility = Visibility.Collapsed;
            popup.PlacementTarget = button;
            popup.IsOpen = !popup.IsOpen;
        }

        private void Editor_SelectionChanged(object sender, RoutedEventArgs e)
        {
            CaptureEditorSelection();
            UpdateFormattingButtonStates();
        }

        private void EditorToolbar_PreviewMouseDown(object sender, MouseButtonEventArgs e) => CaptureEditorSelection();

        private void CaptureEditorSelection()
        {
            _lastSelectionStart = ArticleEditor.Selection.Start;
            _lastSelectionEnd = ArticleEditor.Selection.End;
        }

        private void RestoreEditorSelection()
        {
            if (_lastSelectionStart is not null && _lastSelectionEnd is not null)
            {
                ArticleEditor.Selection.Select(_lastSelectionStart, _lastSelectionEnd);
            }
        }

        private void ApplyEditorProperty(DependencyProperty property, object? value)
        {
            if (value is null) return;
            RestoreEditorSelection();
            ArticleEditor.Selection.ApplyPropertyValue(property, value);
            ArticleEditor.Focus();
            CaptureEditorSelection();
        }

        private void ExecuteEditorCommand(RoutedUICommand command)
        {
            RestoreEditorSelection();
            command.Execute(null, ArticleEditor);
            ArticleEditor.Focus();
            CaptureEditorSelection();
            UpdateFormattingButtonStates();
        }

        private void UpdateFormattingButtonStates()
        {
            if (ArticleEditor is null) return;
            var fontWeight = ArticleEditor.Selection.GetPropertyValue(TextElement.FontWeightProperty);
            BoldButton.IsChecked = fontWeight is FontWeight weight &&
                weight.ToOpenTypeWeight() >= FontWeights.SemiBold.ToOpenTypeWeight();

            var fontStyle = ArticleEditor.Selection.GetPropertyValue(TextElement.FontStyleProperty);
            ItalicButton.IsChecked = fontStyle is FontStyle style && style == FontStyles.Italic;

            var alignment = ArticleEditor.Selection.GetPropertyValue(Paragraph.TextAlignmentProperty);
            AlignLeftButton.IsChecked = alignment is TextAlignment left && left == TextAlignment.Left;
            AlignCenterButton.IsChecked = alignment is TextAlignment center && center == TextAlignment.Center;
            AlignRightButton.IsChecked = alignment is TextAlignment right && right == TextAlignment.Right;
        }

        private void InsertImage_Click(object sender, RoutedEventArgs e)
        {
            InsertActionsPopup.IsOpen = false;
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
                Title = "Вставить изображение"
            };
            if (dialog.ShowDialog() != true) return;

            RestoreEditorSelection();
            if (!ArticleEditor.Selection.IsEmpty)
                ArticleEditor.Selection.Text = string.Empty;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(dialog.FileName);
            bitmap.EndInit();
            bitmap.Freeze();
            var availableWidth = ArticleEditor.ActualWidth > 0
                ? Math.Max(1, ArticleEditor.ActualWidth - ArticleEditor.Padding.Left - ArticleEditor.Padding.Right - 8)
                : 640;
            var scale = Math.Min(_selectedImageWidth / bitmap.PixelWidth,
                Math.Min(availableWidth / bitmap.PixelWidth, 480.0 / bitmap.PixelHeight));
            var imageWidth = bitmap.PixelWidth * scale;
            var imageHeight = bitmap.PixelHeight * scale;
            const double borderWidth = 1;
            var borderedImage = new RenderTargetBitmap(
                (int)Math.Ceiling(imageWidth + borderWidth * 2),
                (int)Math.Ceiling(imageHeight + borderWidth * 2), 96, 96, PixelFormats.Pbgra32);
            var drawing = new DrawingVisual();
            using (var context = drawing.RenderOpen())
            {
                context.DrawImage(bitmap, new Rect(borderWidth, borderWidth, imageWidth, imageHeight));
                context.DrawRectangle(null, new Pen(Brushes.Black, borderWidth * 2),
                    new Rect(borderWidth, borderWidth, imageWidth, imageHeight));
            }
            borderedImage.Render(drawing);
            borderedImage.Freeze();
            var image = new Image
            {
                Source = borderedImage,
                Width = borderedImage.PixelWidth * 96 / borderedImage.DpiX,
                Height = borderedImage.PixelHeight * 96 / borderedImage.DpiY,
                Stretch = Stretch.Uniform
            };
            new InlineUIContainer(image, ArticleEditor.CaretPosition);
            ArticleEditor.Focus();
            CaptureEditorSelection();
        }
    }
}
