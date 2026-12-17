using Pumpalica.Domain.Common;

namespace Pumpalica.Application.Features.Groups;

public static class GroupErrors
{
    public static readonly Error AdminOnly =
        Error.Forbidden("group.admin_only", "Ovo može samo admin grupe.");

    public static readonly Error MemberNotFound =
        Error.NotFound("group.member_not_found", "Taj korisnik nije član grupe.");
}
