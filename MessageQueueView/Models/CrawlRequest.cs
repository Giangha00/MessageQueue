using RabbitMqDemo.Models;

namespace MessageQueueView.Models;

public class CrawlRequest
{
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryUrl { get; set; } = string.Empty;

    public ScrapeSelectors ListSelectors { get; set; } = new();
    public ScrapeSelectors DetailSelectors { get; set; } = new();
}
