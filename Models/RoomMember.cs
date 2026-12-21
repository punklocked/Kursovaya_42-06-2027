using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class RoomMember
{
    public int RoomId { get; set; }

    public int UserId { get; set; }

    public int RoleId { get; set; }

    public DateTime JoinedAt { get; set; }

    public virtual Role Role { get; set; } = null!;

    public virtual Room Room { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
