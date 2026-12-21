using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Kursach.Models;
using Kursach.Pages;
using Kursach.Services;
using Kursach.Windows;

namespace Kursach
{
    public partial class MainWindow : Window
    {
        private Frame? _pageFrame;
        private string _currentRoute = "LoginPage";
        private readonly List<(Button Button, string Route)> _navigationButtons = [];
        private readonly Stack<string> _routeHistory = new();

        public KnowledgeBaseService Data { get; } = new();
        public ObservableCollection<RoomListItem> Rooms { get; } = [];
        public ObservableCollection<Section> Sections { get; } = [];
        public ObservableCollection<ArticleListItem> Articles { get; } = [];
        public ObservableCollection<RoomMemberListItem> Members { get; } = [];
        public ObservableCollection<Role> AssignableRoles { get; } = [];
        public User? CurrentUser { get; set; }
        public Room? CurrentRoom { get; set; }
        public Article? CurrentArticle { get; set; }
        public Section? CurrentSection { get; set; }
        public bool IsArticleOpenedFromLibrary { get; set; }
        public ArticleVersion? PreviewVersion { get; set; }
        public bool IsCreatingArticle { get; set; }
        public bool IsDarkTheme { get; private set; } = true;

        public MainWindow()
        {
            InitializeComponent();
            Data.Initialize();
            NavigateTo("LoginPage");
        }

        public void ReloadRooms()
        {
            Rooms.Clear();
            if (CurrentUser is null) return;
            foreach (var room in Data.GetRooms(CurrentUser.UserId))
                Rooms.Add(room);
        }

        public void ReloadSections()
        {
            Sections.Clear();
            if (CurrentUser is null || CurrentRoom is null) return;
            foreach (var section in Data.GetSections(CurrentUser.UserId, CurrentRoom.RoomId))
                Sections.Add(section);
        }

        public void NavigateTo(string route) => NavigateTo(route, true);

        public void NavigateTo(string route, bool recordHistory)
        {
            if (route is not ("LoginPage" or "RegistrationPage") && CurrentUser is null)
                route = "LoginPage";
            if (recordHistory && route != _currentRoute)
                _routeHistory.Push(_currentRoute);
            _currentRoute = route;
            UpdateNavigationSelection();
            if (route is "LoginPage" or "RegistrationPage")
            {
                _pageFrame = null;
                Page authenticationPage = route == "LoginPage" ? new LoginPage(this) : new RegistrationPage(this);
                authenticationPage.Loaded += (_, _) => ApplyThemeToVisualTree(authenticationPage);
                RootContent.Content = new Frame
                {
                    NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden,
                    Content = authenticationPage
                };
                ApplyThemeToVisualTree(authenticationPage);
                return;
            }
            if (_pageFrame is null)
                BuildApplicationShell();

            Page page = route switch
            {
                "RoomsPage" => new RoomsPage(this),
                "RoomPage" => new RoomPage(this),
                "RoomManagementPage" => new RoomManagementPage(this),
                "MyArticlesPage" => new MyArticlesPage(this),
                "FavoritesPage" => new FavoritesPage(this),
                "ArticlePage" => new ArticlePage(this),
                "ArticleEditPage" => new ArticleEditPage(this),
                "ArticleHistoryPage" => new ArticleHistoryPage(this),
                "MembersPage" => new MembersPage(this),
                "SettingsPage" => new SettingsPage(this),
                _ => new RoomsPage(this)
            };
            page.Loaded += (_, _) => ApplyThemeToVisualTree(page);
            _pageFrame!.Content = page;
            ApplyThemeToVisualTree(page);
        }

        public void NavigateBack()
        {
            var previousRoute = _routeHistory.Count > 0 ? _routeHistory.Pop() : "RoomsPage";
            NavigateTo(previousRoute, false);
        }

        public void NavigateToAfterArticleEdit(bool wasEditingExistingArticle)
        {
            if (wasEditingExistingArticle && _routeHistory.Count > 0 && _routeHistory.Peek() == "ArticlePage")
                _routeHistory.Pop();
            NavigateTo("ArticlePage", false);
        }

        public void NavigateReplacingCurrent(string route)
        {
            if (_routeHistory.Count > 0 && _routeHistory.Peek() == route)
                _routeHistory.Pop();
            NavigateTo(route, false);
        }

        public void NavigateToRoomsAfterRoomExit()
        {
            _routeHistory.Clear();
            NavigateTo("RoomsPage", false);
        }

        public void SignOut()
        {
            CurrentUser = null;
            CurrentRoom = null;
            CurrentArticle = null;
            CurrentSection = null;
            _routeHistory.Clear();
            NavigateTo("LoginPage", false);
        }

        public void BeginAuthenticatedSession()
        {
            _routeHistory.Clear();
            ReloadRooms();
            NavigateTo("RoomsPage", false);
        }

        private void BuildApplicationShell()
        {
            _navigationButtons.Clear();
            var shell = new Grid { Background = IsDarkTheme ? Brush("#171A21") : Brush("#F5F6F8") };
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(238) });
            shell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var sidebar = new Grid { Background = IsDarkTheme ? Brush("#202631") : Brushes.White, ClipToBounds = true };
            sidebar.RowDefinitions.Add(new RowDefinition { Height = new GridLength(82) });
            sidebar.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            sidebar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var logo = new TextBlock
            {
                Text = "База знаний",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush("#536FE5"),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(22, 0, 12, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(logo, 0);
            sidebar.Children.Add(logo);

            var navPanel = new StackPanel { Margin = new Thickness(14, 8, 14, 12) };
            AddNavigationButton(navPanel, "Комнаты", "RoomsPage");
            AddNavigationButton(navPanel, "Мои статьи", "MyArticlesPage");
            AddNavigationButton(navPanel, "Избранное", "FavoritesPage");
            var navScroll = new ScrollViewer
            {
                Content = navPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            Grid.SetRow(navScroll, 1);
            sidebar.Children.Add(navScroll);

            var footer = new StackPanel { Margin = new Thickness(14, 8, 14, 18) };
            AddNavigationButton(footer, "Настройки", "SettingsPage");
            Grid.SetRow(footer, 2);
            sidebar.Children.Add(footer);
            Grid.SetColumn(sidebar, 0);
            shell.Children.Add(sidebar);

            _pageFrame = new Frame { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden, Background = Brushes.Transparent };
            Grid.SetColumn(_pageFrame, 1);
            shell.Children.Add(_pageFrame);
            RootContent.Content = shell;
        }

        private void AddNavigationButton(Panel panel, string title, string route)
        {
            var selected = _currentRoute == route;
            var button = new Button
            {
                Content = title,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(12, 11, 8, 11),
                Margin = new Thickness(0, 2, 0, 2),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                MinWidth = 180,
                Height = 42,
                Background = selected ? Brush(IsDarkTheme ? "#303B50" : "#EEF1FF") : Brushes.Transparent,
                Foreground = selected ? Brush("#536FE5") : Brush(IsDarkTheme ? "#E6E9EF" : "#273043"),
                BorderBrush = Brush(selected ? (IsDarkTheme ? "#46536C" : "#D3D9F0") : (IsDarkTheme ? "#353C48" : "#E4E7ED")),
                BorderThickness = new Thickness(1),
                FontSize = 14,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            button.Click += (_, _) => NavigateTo(route);
            panel.Children.Add(button);
            _navigationButtons.Add((button, route));
        }

        private void UpdateNavigationSelection()
        {
            foreach (var (button, route) in _navigationButtons)
            {
                var selected = route == _currentRoute;
                button.Background = selected ? Brush(IsDarkTheme ? "#303B50" : "#EEF1FF") : Brushes.Transparent;
                button.Foreground = selected ? Brush("#536FE5") : Brush(IsDarkTheme ? "#E6E9EF" : "#273043");
                button.BorderBrush = Brush(selected ? (IsDarkTheme ? "#46536C" : "#D3D9F0") : (IsDarkTheme ? "#353C48" : "#E4E7ED"));
            }
        }

        public void ApplyThemeToVisualTree(DependencyObject root)
        {
            if (root is Page page)
                page.Background = MapThemeBrush(page.Background);
            if (root is Control control and not ListBoxItem)
            {
                control.Background = MapThemeBrush(control.Background);
                control.Foreground = MapThemeBrush(control.Foreground, true);
                control.BorderBrush = MapThemeBrush(control.BorderBrush);
            }
            if (root is Border border && border.TemplatedParent is not Control)
            {
                border.Background = MapThemeBrush(border.Background);
                border.BorderBrush = MapThemeBrush(border.BorderBrush);
            }
            if (root is Panel panel)
                panel.Background = MapThemeBrush(panel.Background);
            if (root is TextBlock textBlock)
                textBlock.Foreground = MapThemeBrush(textBlock.Foreground, true);
            if (root is RichTextBox { Name: "ArticleEditor" } articleEditor)
            {
                articleEditor.SetResourceReference(Control.BackgroundProperty, "Theme.Editor.Background");
                articleEditor.SetResourceReference(Control.ForegroundProperty, "Theme.Editor.Foreground");
                articleEditor.Document.Background = articleEditor.Background;
                articleEditor.Document.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Theme.Editor.Foreground");
                return;
            }
            if (root is RichTextBox { Name: "ArticleContent" } articleContent)
            {
                articleContent.SetResourceReference(Control.ForegroundProperty, "Theme.Editor.Foreground");
                articleContent.Document.ClearValue(System.Windows.Documents.TextElement.BackgroundProperty);
                articleContent.Document.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Theme.Editor.Foreground");
                return;
            }
            if (root is Button { Tag: "EditorToolbar" } editorToolbarButton)
            {
                editorToolbarButton.SetResourceReference(Control.BackgroundProperty, "Theme.Editor.ToolbarButtonBackground");
                editorToolbarButton.SetResourceReference(Control.ForegroundProperty, "Theme.Editor.ToolbarButtonForeground");
                editorToolbarButton.SetResourceReference(Control.BorderBrushProperty, "Theme.Editor.ToolbarButtonBorder");
                return;
            }
            if (root is ToggleButton { Tag: "EditorToolbar" })
                return;

            if (root is not Visual && root is not System.Windows.Media.Media3D.Visual3D) return;
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                ApplyThemeToVisualTree(VisualTreeHelper.GetChild(root, i));
        }

        private Brush? MapThemeBrush(Brush? brush, bool isForeground = false)
        {
            if (brush is not SolidColorBrush solidBrush) return brush;

            var color = solidBrush.Color.ToString().ToUpperInvariant();
            var resourceKey = color switch
            {
                "#FFF5F6F8" or "#FFF8F9FB" or "#FFF6F7F9" => "Theme.Background",
                "#FFFFFFFF" => isForeground ? "Theme.OnAccent" : "Theme.Surface",
                "#FFEEF1FF" or "#FFF0F3FF" => "Theme.Selection",
                "#FF202633" or "#FF30394A" or "#FF273043" or "#FF000000" => "Theme.Text.Primary",
                "#FF4B5563" or "#FF596579" => "Theme.Text.Secondary",
                "#FF6B7280" or "#FF778196" or "#FF8992A2" or "#FF9AA2B1" => "Theme.Text.Muted",
                "#FFE5E7EB" or "#FFD9DEE8" or "#FFE3E7EE" or "#FFE6E9F0" => "Theme.Border",
                "#FFD1D5DB" => isForeground ? "Theme.Text.Secondary" : "Theme.Border",
                _ => color.ToString()
            };

            if (resourceKey == color)
                return brush;

            return Application.Current.TryFindResource(resourceKey) as Brush ?? brush;
        }

        public void OpenDialog(UserControl dialog)
        {
            dialog.Loaded += (_, _) => ApplyThemeToVisualTree(dialog);
            ApplyThemeToVisualTree(dialog);
            RootDialogHost.DialogContent = dialog;
            RootDialogHost.IsOpen = true;
        }

        public void CloseDialog() => RootDialogHost.IsOpen = false;

        public void StartNewArticle()
        {
            if (CurrentUser is null)
                throw new InvalidOperationException("Сначала войдите в приложение.");
            if (CurrentRoom is null)
            {
                var firstRoom = Data.GetRooms(CurrentUser.UserId).FirstOrDefault();
                if (firstRoom is null)
                    throw new InvalidOperationException("Сначала создайте комнату или присоединитесь к существующей.");
                CurrentRoom = firstRoom.Room;
                ReloadSections();
            }
            CurrentSection ??= Sections.FirstOrDefault();
            if (CurrentSection is null)
                throw new InvalidOperationException("В выбранной комнате нет разделов, в которых можно создать статью.");
            CurrentArticle = null;
            PreviewVersion = null;
            IsCreatingArticle = true;
            NavigateTo("ArticleEditPage");
        }

        public void ApplyTheme(bool isDark)
        {
            if (IsDarkTheme == isDark) return;
            IsDarkTheme = isDark;
            var themeDictionary = Application.Current.Resources.MergedDictionaries
                .FirstOrDefault(dictionary => dictionary.Contains("Theme.Background"));
            if (themeDictionary is not null)
                Application.Current.Resources.MergedDictionaries.Remove(themeDictionary);
            Application.Current.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri(isDark ? "Resources/Themes/DarkTheme.xaml" : "Resources/Themes/LightTheme.xaml", UriKind.Relative)
            });
            if (_pageFrame is not null)
                BuildApplicationShellAndRestoreRoute();
        }

        private void BuildApplicationShellAndRestoreRoute()
        {
            var route = _currentRoute;
            _pageFrame = null;
            BuildApplicationShell();
            NavigateTo(route, false);
        }

        private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color)!);
    }
}
