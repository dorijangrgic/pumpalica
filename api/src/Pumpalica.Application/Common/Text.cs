namespace Pumpalica.Application.Common;

public static class Text
{
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
