namespace RabbitMqDemo.Models;

public class Article
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string ListTitle { get; set; } = string.Empty;
    public string ListContent { get; set; } = string.Empty;
    public string ListImageUrl { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
