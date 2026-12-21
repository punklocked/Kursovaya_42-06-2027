using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class Article
{
    public int ArticleId { get; set; }

    public int SectionId { get; set; }

    public int AuthorId { get; set; }

    public string Title { get; set; } = null!;

    public byte[]? Content { get; set; }

    public string Status { get; set; } = null!;

    public int CurrentVersion { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<ArticleAttachment> ArticleAttachments { get; set; } = new List<ArticleAttachment>();

    public virtual ICollection<ArticleVersion> ArticleVersions { get; set; } = new List<ArticleVersion>();

    public virtual User Author { get; set; } = null!;

    public virtual Section Section { get; set; } = null!;
}
