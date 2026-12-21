using System;
using System.Collections.Generic;

namespace Kursach.Models;

public partial class ArticleAttachment
{
    public int AttachmentId { get; set; }

    public int ArticleId { get; set; }

    public string FileName { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string? FileType { get; set; }

    public long FileSize { get; set; }

    public string FormattedFileSize => FileSize switch
    {
        < 1024 => $"{FileSize} Б",
        < 1_048_576 => $"{FileSize / 1024d:0.#} КБ",
        _ => $"{FileSize / 1_048_576d:0.#} МБ"
    };

    public DateTime UploadedAt { get; set; }

    public virtual Article Article { get; set; } = null!;
}
