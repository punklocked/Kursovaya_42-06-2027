using System.Globalization;
using System.Net.Mail;
using System.Windows.Controls;

namespace Kursach.Validators;

public static class RegistrationValidation
{
    public static string? ValidateLogin(string? value)
    {
        var login = value?.Trim() ?? string.Empty;
        if (login.Length is < 3 or > 50)
            return "Логин должен быть от 3 до 50 символов";
        if (!login.All(character => char.IsLetterOrDigit(character) || character is '.' or '-' or '_'))
            return "Логин может содержать буквы, цифры, точку, дефис и подчёркивание";
        return null;
    }

    public static string? ValidateEmail(string? value)
    {
        var email = value?.Trim() ?? string.Empty;
        if (email.Length is 0 or > 100 || email.Any(char.IsWhiteSpace) ||
            !MailAddress.TryCreate(email, out var address) ||
            !address.Address.Equals(email, StringComparison.OrdinalIgnoreCase) || !address.Host.Contains('.'))
            return "Введите корректный адрес электронной почты";
        return null;
    }

    public static string? ValidatePassword(string? value)
    {
        var password = value ?? string.Empty;
        if (password.Length < 8 || !password.Any(char.IsUpper) ||
            !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            return "Пароль должен содержать минимум 8 символов, верхний регистр и цифры";
        return null;
    }
}

public abstract class RegistrationFieldValidationRule : ValidationRule
{
    public bool IsValidationEnabled { get; set; }

    public override ValidationResult Validate(object value, CultureInfo cultureInfo)
    {
        if (!IsValidationEnabled)
            return ValidationResult.ValidResult;

        var error = ValidateValue(value?.ToString());
        return error is null ? ValidationResult.ValidResult : new ValidationResult(false, error);
    }

    protected abstract string? ValidateValue(string? value);
}

public sealed class LoginValidationRule : RegistrationFieldValidationRule
{
    protected override string? ValidateValue(string? value) => RegistrationValidation.ValidateLogin(value);
}

public sealed class EmailValidationRule : RegistrationFieldValidationRule
{
    protected override string? ValidateValue(string? value) => RegistrationValidation.ValidateEmail(value);
}

public sealed class PasswordValidationRule : RegistrationFieldValidationRule
{
    protected override string? ValidateValue(string? value) => RegistrationValidation.ValidatePassword(value);
}

public sealed class RequiredFieldValidationRule : RegistrationFieldValidationRule
{
    public string ErrorMessage { get; set; } = "Поле обязательно для заполнения";

    protected override string? ValidateValue(string? value) =>
        string.IsNullOrWhiteSpace(value) ? ErrorMessage : null;
}

public sealed class PasswordConfirmationValidationRule : RegistrationFieldValidationRule
{
    public string ExpectedPassword { get; set; } = string.Empty;

    protected override string? ValidateValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "Подтвердите пароль";
        return value == ExpectedPassword ? null : "Пароли не совпадают";
    }
}
