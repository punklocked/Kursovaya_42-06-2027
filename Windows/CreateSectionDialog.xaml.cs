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
            _main.Sections.Add(section);
            _main.CloseDialog();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => _main.CloseDialog();
    }
}
