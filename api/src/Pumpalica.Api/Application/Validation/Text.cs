namespace Pumpalica.Api.Application.Validation;

public static class Text
{
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>Usernames keep their case for display; uniqueness and login ignore case (database collation).</summary>
    public static string NormalizeUsername(string username) => username.Trim();

    public static bool LooksLikeEmail(string login) => login.Contains('@');
}
