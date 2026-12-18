namespace Pumpalica.Api.Application.Identity;

/// <summary>
/// The user making the current request, read from the access token's claims. Inject it wherever something
/// about the caller is needed instead of passing the user id around.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The user's id; throws on an anonymous request.</summary>
    int Id { get; }

    string Email { get; }

    string Username { get; }

    /// <summary>The user's time zone, or UTC on an anonymous request or an unknown zone.</summary>
    TimeZoneInfo TimeZone { get; }
}
