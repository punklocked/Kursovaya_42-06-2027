using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Kursach.Models;
using Kursach.Validators;

namespace Kursach.Pages
{
    public partial class RegistrationPage : Page
    {
        private readonly MainWindow _main;
        private readonly RegistrationFormViewModel _form = new();
        private readonly LoginValidationRule _loginRule;
        private readonly EmailValidationRule _emailRule;
        private bool _passwordEdited;
        private bool _confirmationEdited;

        public RegistrationPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            _loginRule = (LoginValidationRule)Resources["LoginRule"];
            _emailRule = (EmailValidationRule)Resources["EmailRule"];
            DataContext = _form;
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            EnableValidation(_loginRule, LoginInput, TextBox.TextProperty);
            EnableValidation(_emailRule, EmailInput, TextBox.TextProperty);
            _passwordEdited = _confirmationEdited = true;
            var passwordsValid = UpdatePasswordValidationMessages();

            if (Validation.GetHasError(LoginInput) || Validation.GetHasError(EmailInput) || !passwordsValid)
            {
                MessageBox.Show("Исправьте поля, отмеченные красным.", "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _main.CurrentUser = _main.Data.Register(_form.Login, _form.Email, PasswordInput.Password);
            }
            catch (InvalidOperationException exception)
            {
                MessageBox.Show(exception.Message, "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _main.BeginAuthenticatedSession();
        }

        private void LoginInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            EnableValidation(_loginRule, LoginInput, TextBox.TextProperty);
        }

        private void EmailInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            EnableValidation(_emailRule, EmailInput, TextBox.TextProperty);
        }

        private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _passwordEdited = true;
            UpdatePasswordValidationMessages();
        }

        private void ConfirmPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _confirmationEdited = true;
            UpdatePasswordValidationMessages();
        }

        private bool UpdatePasswordValidationMessages()
        {
            var passwordError = RegistrationValidation.ValidatePassword(PasswordInput.Password);
            PasswordValidationText.Text = passwordError ?? string.Empty;
            PasswordValidationText.Visibility = !_passwordEdited || passwordError is null
                ? Visibility.Collapsed : Visibility.Visible;

            var confirmationValid = ConfirmPasswordInput.Password.Length > 0 &&
                ConfirmPasswordInput.Password == PasswordInput.Password;
            ConfirmPasswordValidationText.Text = confirmationValid
                ? string.Empty
                : ConfirmPasswordInput.Password.Length == 0 ? "Подтвердите пароль" : "Пароли не совпадают";
            ConfirmPasswordValidationText.Visibility = !_confirmationEdited || confirmationValid
                ? Visibility.Collapsed : Visibility.Visible;

            return passwordError is null && confirmationValid;
        }

        private static void EnableValidation(RegistrationFieldValidationRule rule, DependencyObject target, DependencyProperty property)
        {
            rule.IsValidationEnabled = true;
            UpdateSource(target, property);
        }

        private static void UpdateSource(DependencyObject target, DependencyProperty property) =>
            BindingOperations.GetBindingExpression(target, property)?.UpdateSource();

        private void Login_Click(object sender, RoutedEventArgs e) => _main.NavigateTo("LoginPage");
    }
}
