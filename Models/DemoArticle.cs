using System.Collections.ObjectModel;

namespace Kursach.Models
{
    public sealed class DemoArticle
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Author { get; set; } = "Иван Иванов";
        public string Date { get; set; } = "24.11.2026";
        public string Section { get; set; } = "Frontend";
        public string Status { get; set; } = "Опубликована";
        public string Content { get; set; } = string.Empty;
        public bool IsFavorite { get; set; }
    }

    public sealed class DemoRoom
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int MemberCount { get; set; }
        public int ArticleCount { get; set; }
    }
}
