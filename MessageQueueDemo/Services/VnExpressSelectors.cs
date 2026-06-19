using RabbitMqDemo.Models;

namespace RabbitMqDemo.Services;

public static class VnExpressSelectors
{
    public static ScrapeSelectors List { get; } = new()
    {
        Title = ".item-news .title-news a",
        Content = ".item-news .description",
        Image = ".item-news .thumb-art img"
    };

    public static ScrapeSelectors Detail { get; } = new()
    {
        Title = "h1.title-detail",
        Content = "article.fck_detail",
        Image = "article.fck_detail img"
    };

    public const string OgImage = "meta[property='og:image']";
}
