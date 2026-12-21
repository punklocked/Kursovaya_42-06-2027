using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class Room
{
    public int RoomId { get; set; }

    public string RoomName { get; set; } = null!;

    public string? Description { get; set; }

    public string InviteCode { get; set; } = null!;

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<Section> Sections { get; set; } = new List<Section>();
}
