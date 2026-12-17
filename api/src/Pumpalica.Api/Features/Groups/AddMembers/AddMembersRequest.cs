namespace Pumpalica.Api.Features.Groups.AddMembers;

/// <summary>Adds existing users to a group by username.</summary>
public sealed record AddMembersRequest(IReadOnlyList<string> Usernames);
