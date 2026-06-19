namespace RabbitMqDemo.Models;

public class ArticleUrlMessage
{
    public string Url { get; set; } = string.Empty;
    public string CategoryName { get; set; } = "VnExpress";
    public string ListTitle { get; set; } = string.Empty;
    public string ListContent { get; set; } = string.Empty;
    public string ListImageUrl { get; set; } = string.Empty;
    public ScrapeSelectors DetailSelectors { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
