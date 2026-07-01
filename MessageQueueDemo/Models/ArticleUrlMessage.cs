namespace RabbitMqDemo.Models;

public class ArticleUrlMessage
{
    public string Url { get; set; } = string.Empty;
    public ScrapeSelectors DetailSelectors { get; set; } = new();
}
