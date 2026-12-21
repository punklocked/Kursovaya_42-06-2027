using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Kursach.Models;

public sealed class RegistrationFormViewModel : INotifyPropertyChanged
{
    private string _login = string.Empty;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private string _passwordConfirmation = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Login
    {
        get => _login;
        set => SetField(ref _login, value);
    }

    public string Email
    {
        get => _email;
        set => SetField(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetField(ref _password, value);
    }

    public string PasswordConfirmation
    {
        get => _passwordConfirmation;
        set => SetField(ref _passwordConfirmation, value);
    }

    private void SetField(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (field == value)
            return;

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
