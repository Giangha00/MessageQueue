using Microsoft.EntityFrameworkCore;
using RabbitMqDemo.Data;
using RabbitMqDemo.Models;
using RabbitMqDemo.Services;

namespace RabbitMqDemo.Services;

public class ArticleProcessorService
{
    public async Task<bool> ProcessAsync(
        ArticleUrlMessage articleMessage,
        AppDbContext dbContext,
        ArticleScraperService scraper,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(articleMessage.Url))
            return false;

        var exists = await dbContext.Articles.AnyAsync(a => a.Url == articleMessage.Url, cancellationToken);
        if (exists)
            return false;

        var detailSelectors = articleMessage.DetailSelectors ?? new ScrapeSelectors();
        var (title, content, imageUrl) = await scraper.ScrapeDetailAsync(
            articleMessage.Url,
            detailSelectors,
            cancellationToken);

        dbContext.Articles.Add(new Article
        {
            Url = articleMessage.Url,
            ListTitle = articleMessage.ListTitle,
            ListContent = articleMessage.ListContent,
            ListImageUrl = articleMessage.ListImageUrl,
            Title = title,
            Content = content,
            ImageUrl = imageUrl,
            CategoryName = articleMessage.CategoryName,
            CreatedAt = DateTime.Now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
