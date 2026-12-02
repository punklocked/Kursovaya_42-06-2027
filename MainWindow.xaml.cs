using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Kursach.Models;
using Kursach.Pages;
using Kursach.Windows;

namespace Kursach
{
    public partial class MainWindow : Window
    {
        private Frame? _pageFrame;
        private string _currentRoute = "LoginPage";
        private readonly List<(Button Button, string Route)> _navigationButtons = [];
        private readonly Stack<string> _routeHistory = new();

        public ObservableCollection<DemoRoom> Rooms { get; } = new()
        {
            new DemoRoom { Name = "Разработка ПО", Description = "Материалы по разработке программного обеспечения", MemberCount = 8, ArticleCount = 24 },
            new DemoRoom { Name = "Команда проекта", Description = "Документация и рабочие материалы команды", MemberCount = 6, ArticleCount = 18 },
            new DemoRoom { Name = "База знаний", Description = "Инструкции, заметки и полезные материалы", MemberCount = 12, ArticleCount = 32 },
            new DemoRoom { Name = "Учебные материалы", Description = "Курсы и заметки по разработке", MemberCount = 5, ArticleCount = 11 },
            new DemoRoom { Name = "Внутренние сервисы", Description = "Руководства по внутренним инструментам", MemberCount = 9, ArticleCount = 16 },
            new DemoRoom { Name = "Новые идеи", Description = "Обсуждения и предложения команды", MemberCount = 4, ArticleCount = 7 }
        };
        public ObservableCollection<string> Sections { get; } = new() { "Frontend", "Backend", "Разное" };
        public ObservableCollection<DemoArticle> Articles { get; } = new()
        {
            new DemoArticle { Title = "Дизайн шапки сайта", Summary = "HTML/CSS шапки сайта.", Section = "Frontend", IsFavorite = true, Content = "Использованные элементы :\n<nav> - навигационное меню;\n<ul> - блок с элементами в виде списка;\n<li> - элементы в виде списка;\n<a> - ссылки внутри текста и элементов.\n\nИспользованные цвета:\n#111827 - почти чёрный;\n#1F2937 - тёмно-серый;\n#0D0D0D - угольный." },
            new DemoArticle { Title = "Дизайн футера сайта", Summary = "HTML/CSS футера сайта.", Section = "Frontend" },
            new DemoArticle { Title = "Дизайн элементов управления сайта", Summary = "HTML/CSS элементов управления.", Section = "Frontend" },
            new DemoArticle { Title = "Настройка серверной части", Summary = "Руководство по настройке backend.", Section = "Backend" }
        };
        public ObservableCollection<DemoMember> Members { get; } = new()
        {
            new DemoMember { Name = "Иван Иванов", Role = "Администратор" },
            new DemoMember { Name = "Мария Петрова", Role = "Автор" },
            new DemoMember { Name = "Алексей Смирнов", Role = "Пользователь" },
            new DemoMember { Name = "Елена Кузнецова", Role = "Пользователь" }
        };
        public string CurrentRoomName { get; set; } = "Разработка ПО";
        public DemoArticle? CurrentArticle { get; set; }
        public string CurrentSection { get; set; } = "Frontend";
        public bool IsCreatingArticle { get; set; }
        public bool IsDarkTheme { get; private set; } = true;

        public MainWindow()
        {
            InitializeComponent();
            CurrentArticle = Articles[0];
            NavigateTo("LoginPage");
        }

        public void NavigateTo(string route) => NavigateTo(route, true);

        private void NavigateTo(string route, bool recordHistory)
        {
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
            if (root is Control control)
            {
                control.Background = MapThemeBrush(control.Background);
                control.Foreground = MapThemeBrush(control.Foreground, true);
                control.BorderBrush = MapThemeBrush(control.BorderBrush);
            }
            if (root is Border border)
            {
                border.Background = MapThemeBrush(border.Background);
                border.BorderBrush = MapThemeBrush(border.BorderBrush);
            }
            if (root is Panel panel)
                panel.Background = MapThemeBrush(panel.Background);
            if (root is TextBlock textBlock)
                textBlock.Foreground = MapThemeBrush(textBlock.Foreground, true);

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

        public void CreateArticle(DemoArticle article)
        {
            if (IsCreatingArticle)
                Articles.Insert(0, article);
            CurrentArticle = article;
            IsCreatingArticle = false;
        }

        public void DeleteArticle(DemoArticle article) => Articles.Remove(article);

        public void StartNewArticle()
        {
            CurrentArticle = new DemoArticle { Title = "Новая статья", Section = CurrentSection, Status = "Черновик" };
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
            NavigateTo(route);
        }

        private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color)!);
    }
}
