using System.Windows;
using System.Windows.Controls;

namespace Kursach.Validators;

public static class PasswordBoxBinding
{
    public static readonly DependencyProperty PasswordProperty = DependencyProperty.RegisterAttached(
        "Password",
        typeof(string),
        typeof(PasswordBoxBinding),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnPasswordChanged));

    private static readonly DependencyProperty IsUpdatingProperty = DependencyProperty.RegisterAttached(
        "IsUpdating",
        typeof(bool),
        typeof(PasswordBoxBinding),
        new PropertyMetadata(false));

    public static string GetPassword(DependencyObject dependencyObject) =>
        (string)dependencyObject.GetValue(PasswordProperty);

    public static void SetPassword(DependencyObject dependencyObject, string value) =>
        dependencyObject.SetValue(PasswordProperty, value);

    private static bool GetIsUpdating(DependencyObject dependencyObject) =>
        (bool)dependencyObject.GetValue(IsUpdatingProperty);

    private static void SetIsUpdating(DependencyObject dependencyObject, bool value) =>
        dependencyObject.SetValue(IsUpdatingProperty, value);

    private static void OnPasswordChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs eventArgs)
    {
        if (dependencyObject is not PasswordBox passwordBox)
            return;

        passwordBox.PasswordChanged -= PasswordBox_PasswordChanged;
        passwordBox.PasswordChanged += PasswordBox_PasswordChanged;

        if (!GetIsUpdating(passwordBox) && passwordBox.Password != (string?)eventArgs.NewValue)
        {
            SetIsUpdating(passwordBox, true);
            passwordBox.Password = (string?)eventArgs.NewValue ?? string.Empty;
            SetIsUpdating(passwordBox, false);
        }
    }

    private static void PasswordBox_PasswordChanged(object sender, RoutedEventArgs eventArgs)
    {
        var passwordBox = (PasswordBox)sender;
        SetIsUpdating(passwordBox, true);
        passwordBox.SetCurrentValue(PasswordProperty, passwordBox.Password);
        SetIsUpdating(passwordBox, false);
    }
}
