using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using RabbitMqDemo.Models;

namespace RabbitMqDemo.Services;

public class ArticleScraperService
{
    private static readonly Regex ArticleUrlPattern = new(
        @"^https://vnexpress\.net/[a-z0-9\-]+-\d+\.html$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _httpClient = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "Mozilla/5.0 (compatible; ArticleScraper/1.0)" } }
    };

    public async Task<IReadOnlyList<CategoryArticlePreview>> ScrapeCategoryListAsync(
        string categoryUrl,
        ScrapeSelectors listSelectors,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadDocumentAsync(categoryUrl, cancellationToken);
        return ExtractListItems(document, listSelectors, categoryUrl);
    }

    public async Task<(string Title, string Content, string ImageUrl)> ScrapeDetailAsync(
        string url,
        ScrapeSelectors detailSelectors,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadDocumentAsync(url, cancellationToken);

        var title = GetText(document, detailSelectors.Title);
        var content = GetText(document, detailSelectors.Content);
        var imageUrl = GetImageUrl(document, detailSelectors.Image, url);

        if (string.IsNullOrWhiteSpace(imageUrl))
            imageUrl = GetMetaContent(document, VnExpressSelectors.OgImage, url);

        return (title, content, imageUrl);
    }

    public IReadOnlyList<CategoryArticlePreview> ExtractListItems(
        IDocument document,
        ScrapeSelectors selectors,
        string pageUrl)
    {
        var titles = document.QuerySelectorAll(selectors.Title).ToList();
        var contents = document.QuerySelectorAll(selectors.Content).ToList();
        var images = document.QuerySelectorAll(selectors.Image).ToList();

        var results = new List<CategoryArticlePreview>();
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < titles.Count; i++)
        {
            var titleElement = titles[i];
            var url = ExtractArticleUrl(titleElement, pageUrl);
            if (string.IsNullOrWhiteSpace(url) || !seenUrls.Add(url))
                continue;

            results.Add(new CategoryArticlePreview
            {
                Url = url,
                Title = titleElement.TextContent.Trim(),
                Content = i < contents.Count ? contents[i].TextContent.Trim() : string.Empty,
                ImageUrl = i < images.Count ? GetImageUrlFromElement(images[i], pageUrl) : string.Empty
            });
        }

        return results;
    }

    private async Task<IDocument> LoadDocumentAsync(string url, CancellationToken cancellationToken)
    {
        var html = await _httpClient.GetStringAsync(url, cancellationToken);
        var context = BrowsingContext.New(Configuration.Default);
        return await context.OpenAsync(req => req.Content(html).Address(url), cancellationToken);
    }

    private static string ExtractArticleUrl(IElement element, string pageUrl)
    {
        var anchor = element.TagName.Equals("A", StringComparison.OrdinalIgnoreCase)
            ? element
            : element.QuerySelector("a[href]") ?? element.Closest("a[href]");

        var href = anchor?.GetAttribute("href");
        if (string.IsNullOrWhiteSpace(href))
            return string.Empty;

        var absoluteUrl = ResolveUrl(href, pageUrl);
        return ArticleUrlPattern.IsMatch(absoluteUrl) ? absoluteUrl : string.Empty;
    }

    private static string GetText(IDocument document, string selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
            return string.Empty;

        var element = document.QuerySelector(selector);
        return element?.TextContent.Trim() ?? string.Empty;
    }

    private static string GetImageUrl(IDocument document, string selector, string pageUrl)
    {
        if (string.IsNullOrWhiteSpace(selector))
            return string.Empty;

        var element = document.QuerySelector(selector);
        return element == null ? string.Empty : GetImageUrlFromElement(element, pageUrl);
    }

    private static string GetImageUrlFromElement(IElement element, string pageUrl)
    {
        return ResolveUrl(
            GetImageSrc(element)
            ?? GetImageSrc(element.QuerySelector("img")),
            pageUrl);
    }

    private static string? GetImageSrc(IElement? element)
    {
        if (element == null)
            return null;

        foreach (var attr in new[] { "data-src", "data-original", "data-lazy-src", "src" })
        {
            var value = element.GetAttribute(attr);
            if (IsUsableImageUrl(value))
                return value;
        }

        return null;
    }

    private static bool IsUsableImageUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        return !url.StartsWith("data:", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetMetaContent(IDocument document, string selector, string pageUrl)
    {
        var element = document.QuerySelector(selector);
        var content = element?.GetAttribute("content");
        return ResolveUrl(content, pageUrl);
    }

    private static string ResolveUrl(string? url, string pageUrl)
    {
        if (!IsUsableImageUrl(url))
            return string.Empty;

        if (Uri.TryCreate(new Uri(pageUrl), url, out var absoluteUri))
            return absoluteUri.ToString();

        return url!;
    }
}
