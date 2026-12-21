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
        private readonly PasswordValidationRule _passwordRule;
        private readonly PasswordConfirmationValidationRule _passwordConfirmationRule;

        public RegistrationPage(MainWindow main)
        {
            InitializeComponent();
            _main = main;
            _loginRule = (LoginValidationRule)Resources["LoginRule"];
            _emailRule = (EmailValidationRule)Resources["EmailRule"];
            _passwordRule = (PasswordValidationRule)Resources["PasswordRule"];
            _passwordConfirmationRule = (PasswordConfirmationValidationRule)Resources["PasswordConfirmationRule"];
            DataContext = _form;
        }

        private void Register_Click(object sender, RoutedEventArgs e)
        {
            EnableValidation(_loginRule, LoginInput, TextBox.TextProperty);
            EnableValidation(_emailRule, EmailInput, TextBox.TextProperty);
            _passwordConfirmationRule.ExpectedPassword = PasswordInput.Password;
            EnableValidation(_passwordRule, PasswordInput, PasswordBoxBinding.PasswordProperty);
            EnableValidation(_passwordConfirmationRule, ConfirmPasswordInput, PasswordBoxBinding.PasswordProperty);

            if (Validation.GetHasError(LoginInput) || Validation.GetHasError(EmailInput) ||
                Validation.GetHasError(PasswordInput) || Validation.GetHasError(ConfirmPasswordInput))
            {
                MessageBox.Show("Исправьте поля, отмеченные красным.", "Регистрация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _main.CurrentUser = _main.Data.Register(_form.Login, _form.Email, _form.Password);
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
            _passwordConfirmationRule.ExpectedPassword = PasswordInput.Password;
            EnableValidation(_passwordRule, PasswordInput, PasswordBoxBinding.PasswordProperty);
            if (_passwordConfirmationRule.IsValidationEnabled)
                UpdateSource(ConfirmPasswordInput, PasswordBoxBinding.PasswordProperty);
        }

        private void ConfirmPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
        {
            EnableValidation(_passwordConfirmationRule, ConfirmPasswordInput, PasswordBoxBinding.PasswordProperty);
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
