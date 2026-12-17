namespace Pumpalica.Api.Features.Groups.Create;

/// <summary>
/// A new group, optionally with existing users added right away (by username) and/or invitations sent
/// by e-mail to people who join later.
/// </summary>
public sealed record CreateGroupRequest(
    string Name,
    string? TimeZone,
    IReadOnlyList<string>? Usernames = null,
    IReadOnlyList<string>? InviteEmails = null);
