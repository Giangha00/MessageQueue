using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RabbitMqDemo.Data;
using RabbitMqDemo.Models;

namespace RabbitMqDemo.Services;

public class ArticleProcessorService
{
    private readonly ILogger<ArticleProcessorService> _logger;

    public ArticleProcessorService(ILogger<ArticleProcessorService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> ProcessAsync(
        ArticleUrlMessage articleMessage,
        AppDbContext dbContext,
        ArticleScraperService scraper,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(articleMessage.Url))
            return false;

        _logger.LogInformation("Đang xử lý URL: {Url}", articleMessage.Url);

        var exists = await dbContext.Articles.AnyAsync(a => a.Url == articleMessage.Url, cancellationToken);
        if (exists)
        {
            _logger.LogInformation("URL đã tồn tại, bỏ qua: {Url}", articleMessage.Url);
            return false;
        }

        var detailSelectors = articleMessage.DetailSelectors;
        var (title, description, content) = await scraper.ScrapeDetailAsync(
            articleMessage.Url,
            detailSelectors,
            cancellationToken);

        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content))
            throw new InvalidOperationException($"Không bóc tách được dữ liệu từ URL: {articleMessage.Url}");

        var article = new Article
        {
            Url = articleMessage.Url,
            Title = title,
            Description = string.IsNullOrWhiteSpace(description) ? title : description,
            Content = content,
            CrawledAt = DateTime.UtcNow
        };

        dbContext.Articles.Add(article);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsDuplicateUrlException(ex))
        {
            _logger.LogInformation("URL đã được consumer khác lưu, bỏ qua: {Url}", articleMessage.Url);
            return false;
        }

        _logger.LogInformation("Đã lưu bài viết: {Title}", article.Title);
        return true;
    }

    private static bool IsDuplicateUrlException(DbUpdateException ex)
    {
        return ex.InnerException?.Message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) == true
               || ex.InnerException?.Message.Contains("unique", StringComparison.OrdinalIgnoreCase) == true;
    }
}
