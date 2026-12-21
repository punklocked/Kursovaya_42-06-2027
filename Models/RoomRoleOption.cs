namespace Kursach.Models;

public sealed class RoomRoleOption
{
    public int RoleId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string DisplayName => Name switch
    {
        "Administrator" => "Администратор",
        "Author" => "Автор",
        _ => "Пользователь"
    };
}
