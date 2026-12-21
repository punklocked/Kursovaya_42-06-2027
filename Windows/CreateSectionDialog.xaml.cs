using System.Windows;
using System.Windows.Controls;

namespace Kursach.Windows
{
    public partial class CreateSectionDialog : UserControl
    {
        private readonly MainWindow _main;

        public CreateSectionDialog(MainWindow main)
        {
            InitializeComponent();
            _main = main;
        }

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            var section = SectionNameInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(section))
            {
                MessageBox.Show("Укажите название раздела.", "Создание раздела", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (_main.CurrentUser is null || _main.CurrentRoom is null) return;
            try
            {
                _main.CurrentSection = _main.Data.CreateSection(_main.CurrentUser.UserId, _main.CurrentRoom.RoomId, section);
                _main.ReloadSections();
                _main.CurrentSection = _main.Sections.FirstOrDefault(item => item.SectionName == section);
                _main.CloseDialog();
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Создание раздела", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
