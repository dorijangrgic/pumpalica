using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Features.Groups;

public static class GroupErrors
{
    public static readonly Error AdminOnly =
        Error.Forbidden("group.admin_only", "Ovo može samo admin grupe.");

    public static readonly Error GroupFull =
        Error.Conflict("group.full", "Grupa bi s tim korisnicima bila prevelika.");

    public static Error UnknownUsernames(IEnumerable<string> usernames) =>
        Error.NotFound("group.unknown_usernames", $"Ne postoje korisnici: {string.Join(", ", usernames)}.");

    public static readonly Error MemberNotFound =
        Error.NotFound("group.member_not_found", "Taj korisnik nije član grupe.");
}
