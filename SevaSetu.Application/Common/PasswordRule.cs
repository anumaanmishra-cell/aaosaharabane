namespace SevaSetu.Application.Common;

public static class PasswordRule
{
    public const string Message = "Use at least 8 characters with an uppercase letter, a lowercase letter, and a digit.";

    public static bool IsStrong(string? password) =>
        password is { Length: >= 8 }
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit);
}
