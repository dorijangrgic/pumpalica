using Pumpalica.Api.Domain.Entities;

namespace Pumpalica.Api.Features.Users.Lookup;

/// <summary>Public view of another user, e.g. to check a username before adding them to a group.</summary>
public sealed record UserLookupResponse(int Id, string Username)
{
    public static UserLookupResponse From(User user) => new(user.Id, user.Username);
}
