using Pumpalica.Api.Domain.Common;

namespace Pumpalica.Api.Application.Memberships;

public static class MembershipErrors
{
    public static readonly Error NotGroupMember =
        Error.Forbidden("group.not_member", "Nisi član ove grupe.");

    public static readonly Error GroupNotFound =
        Error.NotFound("group.not_found", "Grupa ne postoji.");
}
