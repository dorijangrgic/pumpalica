using Pumpalica.Domain.Common;

namespace Pumpalica.Application.Common;

public static class CommonErrors
{
    public static readonly Error NotGroupMember =
        Error.Forbidden("group.not_member", "Nisi član ove grupe.");

    public static readonly Error GroupNotFound =
        Error.NotFound("group.not_found", "Grupa ne postoji.");

    public static readonly Error UserNotFound =
        Error.NotFound("user.not_found", "Korisnik ne postoji.");
}
