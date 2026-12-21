namespace Kursach.Models;

public sealed class RoomListItem
{
    public Room Room { get; init; } = null!;
    public string Name => Room.RoomName;
    public string Description => Room.Description ?? string.Empty;
    public int MemberCount { get; init; }
    public int ArticleCount { get; init; }
}
