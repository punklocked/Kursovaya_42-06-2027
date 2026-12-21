using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class ArticleVersion
{
    public int VersionId { get; set; }

    public int ArticleId { get; set; }

    public int VersionNumber { get; set; }

    public string Title { get; set; } = null!;

    public byte[] Content { get; set; } = null!;

    public string? ChangeDescription { get; set; }

    public DateTime ChangedAt { get; set; }

    public virtual Article Article { get; set; } = null!;
}
