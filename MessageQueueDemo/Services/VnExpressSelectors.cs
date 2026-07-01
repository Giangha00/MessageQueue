using RabbitMqDemo.Models;

namespace RabbitMqDemo.Services;

public static class VnExpressSelectors
{
    public const string SportsCategoryUrl = "https://vnexpress.net/the-thao";
    public const string SportsCategoryName = "Thể thao";

    public static ScrapeSelectors List { get; } = new()
    {
        Title = ".item-news .title-news a",
        Content = ".item-news .description",
        Image = ".item-news .thumb-art img"
    };

    public static ScrapeSelectors Detail { get; } = new()
    {
        Title = "h1.title-detail",
        Description = "p.description",
        Content = "article.fck_detail",
        Image = "article.fck_detail img"
    };
}
