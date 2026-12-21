namespace Kursach.Models;

public sealed class ArticleListItem
{
    public Article Article { get; init; } = null!;
    public string Title => Article.Title;
    public string Summary { get; init; } = string.Empty;
    public string SearchText { get; init; } = string.Empty;
    public string Author => Article.Author.Login;
    public string Date => Article.UpdatedAt.ToString("dd.MM.yyyy");
    public string Section => Article.Section.SectionName;
    public string Status => Article.Status switch
    {
        "Published" => "Опубликована",
        "Archived" => "Архивирована",
        _ => "Черновик"
    };
}
