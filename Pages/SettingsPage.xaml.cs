using System.Windows;
using System.Windows.Controls;
using Kursach.Validators;

namespace Kursach.Pages
{
    public partial class SettingsPage : Page
    {
        private readonly MainWindow _main;
        private bool _currentPasswordEdited;
        private bool _newPasswordEdited;
        private bool _confirmationEdited;

        public SettingsPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            if (_main.CurrentUser is null) throw new InvalidOperationException("Пользователь не авторизован.");
            LoginInput.Text = _main.CurrentUser.Login;
            EmailInput.Text = _main.CurrentUser.Email;
            ThemeComboBox.SelectedValue = _main.IsDarkTheme ? "Dark" : "Light";
        }

        private void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            if (_main.CurrentUser is null) return;
            if (string.IsNullOrWhiteSpace(LoginInput.Text) || string.IsNullOrWhiteSpace(EmailInput.Text))
            {
                MessageBox.Show("Укажите логин и почту.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                _main.Data.UpdateProfile(_main.CurrentUser.UserId, LoginInput.Text, EmailInput.Text, _main.CurrentUser.Bio);
                _main.CurrentUser.Login = LoginInput.Text.Trim();
                _main.CurrentUser.Email = EmailInput.Text.Trim();
                MessageBox.Show("Профиль сохранён.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e) => _main.SignOut();

        private void CurrentPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _currentPasswordEdited = true;
            UpdatePasswordValidationMessages();
        }

        private void NewPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _newPasswordEdited = true;
            UpdatePasswordValidationMessages();
        }

        private void ConfirmNewPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _confirmationEdited = true;
            UpdatePasswordValidationMessages();
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            _currentPasswordEdited = _newPasswordEdited = _confirmationEdited = true;
            if (!UpdatePasswordValidationMessages())
                return;

            if (_main.CurrentUser is null) return;
            try
            {
                _main.Data.ChangePassword(_main.CurrentUser.UserId, CurrentPasswordInput.Password, NewPasswordInput.Password);
                CurrentPasswordInput.Clear();
                NewPasswordInput.Clear();
                ConfirmNewPasswordInput.Clear();
                _currentPasswordEdited = _newPasswordEdited = _confirmationEdited = false;
                UpdatePasswordValidationMessages();
                MessageBox.Show("Пароль успешно изменён.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Смена пароля", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool UpdatePasswordValidationMessages()
        {
            var currentPasswordValid = !string.IsNullOrWhiteSpace(CurrentPasswordInput.Password);
            CurrentPasswordValidationText.Text = currentPasswordValid ? string.Empty : "Введите текущий пароль";
            CurrentPasswordValidationText.Visibility = !_currentPasswordEdited || currentPasswordValid
                ? Visibility.Collapsed : Visibility.Visible;

            var newPasswordError = RegistrationValidation.ValidatePassword(NewPasswordInput.Password);
            NewPasswordValidationText.Text = newPasswordError ?? string.Empty;
            NewPasswordValidationText.Visibility = !_newPasswordEdited || newPasswordError is null
                ? Visibility.Collapsed : Visibility.Visible;

            var confirmationValid = ConfirmNewPasswordInput.Password.Length > 0 &&
                ConfirmNewPasswordInput.Password == NewPasswordInput.Password;
            ConfirmPasswordValidationText.Text = confirmationValid
                ? string.Empty
                : ConfirmNewPasswordInput.Password.Length == 0 ? "Подтвердите новый пароль" : "Пароли не совпадают";
            ConfirmPasswordValidationText.Visibility = !_confirmationEdited || confirmationValid
                ? Visibility.Collapsed : Visibility.Visible;

            return currentPasswordValid && newPasswordError is null && confirmationValid;
        }

        private void Theme_Changed(object sender, RoutedEventArgs e)
        {
            if (_main is not null && ThemeComboBox?.SelectedValue is string theme)
                _main.ApplyTheme(theme == "Dark");
        }
    }
}
