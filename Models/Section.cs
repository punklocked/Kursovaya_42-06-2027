using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class Section
{
    public int SectionId { get; set; }

    public int RoomId { get; set; }

    public string SectionName { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Article> Articles { get; set; } = new List<Article>();

    public virtual Room Room { get; set; } = null!;
}
