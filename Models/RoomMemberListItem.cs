namespace Kursach.Models;

public sealed class RoomMemberListItem
{
    public RoomMember Membership { get; init; } = null!;
    public IReadOnlyList<RoomRoleOption> AvailableRoles { get; init; } = [];
    public User User => Membership.User;
    public Role Role => Membership.Role;
    public string Name => User.Login;
    public string RoleName => Role.RoleName switch
    {
        "Administrator" => "Администратор",
        "Author" => "Автор",
        _ => "Пользователь"
    };
    public string Initials => string.Concat(Name.Split('.', ' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[0]));
}
