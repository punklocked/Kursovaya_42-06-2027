using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class FavoriteArticle
{
    public int UserId { get; set; }

    public int ArticleId { get; set; }

    public DateOnly AddedAt { get; set; }

    public virtual Article Article { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
