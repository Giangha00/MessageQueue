using RabbitMqDemo.Models;

namespace RabbitMqDemo.Services;

public class VnExpressCrawlerService
{
    private readonly ArticleScraperService _scraper;

    public VnExpressCrawlerService(ArticleScraperService scraper)
    {
        _scraper = scraper;
    }

    public Task<IReadOnlyList<CategoryArticlePreview>> GetCategoryArticlesAsync(
        string categoryUrl,
        ScrapeSelectors listSelectors,
        CancellationToken cancellationToken = default)
    {
        return _scraper.ScrapeCategoryListAsync(categoryUrl, listSelectors, cancellationToken);
    }
}
