using Pumpalica.Api.Domain.Enums;

namespace Pumpalica.Api.Domain.Entities;

public class Group
{
    private Group()
    {
    }

    /// <summary>A new group whose creator is its first admin.</summary>
    public static Group Create(string name, string timeZone, int createdById, DateTime createdAt) => new()
    {
        Name = name,
        TimeZone = timeZone,
        CreatedById = createdById,
        CreatedAt = createdAt,
        Members = [GroupMember.Create(createdById, GroupRole.Admin, createdAt)]
    };

    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TimeZone { get; set; } = string.Empty;
    public int CreatedById { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<GroupMember> Members { get; set; } = [];
}
