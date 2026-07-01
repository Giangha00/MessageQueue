using System.Text.RegularExpressions;
using Fizzler.Systems.HtmlAgilityPack;
using HtmlAgilityPack;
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

    public async Task<(string Title, string Description, string Content)> ScrapeDetailAsync(
        string url,
        ScrapeSelectors detailSelectors,
        CancellationToken cancellationToken = default)
    {
        var document = await LoadDocumentAsync(url, cancellationToken);

        var title = GetText(document, detailSelectors.Title);
        var description = GetText(document, detailSelectors.Description);

        if (string.IsNullOrWhiteSpace(description))
            description = GetMetaContent(document, "meta[name='description']", url);

        var content = GetText(document, detailSelectors.Content);

        return (title, description, content);
    }

    public IReadOnlyList<CategoryArticlePreview> ExtractListItems(
        HtmlDocument document,
        ScrapeSelectors selectors,
        string pageUrl)
    {
        var root = document.DocumentNode;
        var titles = QueryAll(root, selectors.Title);
        var contents = QueryAll(root, selectors.Content);
        var images = QueryAll(root, selectors.Image);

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
                Title = titleElement.InnerText.Trim(),
                Content = i < contents.Count ? contents[i].InnerText.Trim() : string.Empty,
                ImageUrl = i < images.Count ? GetImageUrlFromElement(images[i], pageUrl) : string.Empty
            });
        }

        return results;
    }

    private static IReadOnlyList<HtmlNode> QueryAll(HtmlNode root, string? selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
            return [];

        return root.QuerySelectorAll(selector).ToList();
    }

    private async Task<HtmlDocument> LoadDocumentAsync(string url, CancellationToken cancellationToken)
    {
        var html = await _httpClient.GetStringAsync(url, cancellationToken);
        var document = new HtmlDocument();
        document.LoadHtml(html);
        return document;
    }

    private static string ExtractArticleUrl(HtmlNode element, string pageUrl)
    {
        var anchor = element.Name.Equals("a", StringComparison.OrdinalIgnoreCase)
                     && element.Attributes["href"] != null
            ? element
            : element.QuerySelector("a[href]") ?? FindClosestAnchor(element);

        var href = anchor?.GetAttributeValue("href", null);
        if (string.IsNullOrWhiteSpace(href))
            return string.Empty;

        var absoluteUrl = ResolveUrl(href, pageUrl);
        return ArticleUrlPattern.IsMatch(absoluteUrl) ? absoluteUrl : string.Empty;
    }

    private static HtmlNode? FindClosestAnchor(HtmlNode element)
    {
        var current = element.ParentNode;
        while (current != null)
        {
            if (current.Name.Equals("a", StringComparison.OrdinalIgnoreCase)
                && current.Attributes["href"] != null)
                return current;

            current = current.ParentNode;
        }

        return null;
    }

    private static string GetText(HtmlDocument document, string selector)
    {
        if (string.IsNullOrWhiteSpace(selector))
            return string.Empty;

        var element = document.DocumentNode.QuerySelector(selector);
        return element?.InnerText.Trim() ?? string.Empty;
    }

    private static string GetImageUrl(HtmlDocument document, string selector, string pageUrl)
    {
        if (string.IsNullOrWhiteSpace(selector))
            return string.Empty;

        var element = document.DocumentNode.QuerySelector(selector);
        return element == null ? string.Empty : GetImageUrlFromElement(element, pageUrl);
    }

    private static string GetImageUrlFromElement(HtmlNode element, string pageUrl)
    {
        return ResolveUrl(
            GetImageSrc(element)
            ?? GetImageSrc(element.QuerySelector("img")),
            pageUrl);
    }

    private static string? GetImageSrc(HtmlNode? element)
    {
        if (element == null)
            return null;

        foreach (var attr in new[] { "data-src", "data-original", "data-lazy-src", "src" })
        {
            var value = element.GetAttributeValue(attr, null);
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

    private static string GetMetaContent(HtmlDocument document, string selector, string pageUrl)
    {
        var element = document.DocumentNode.QuerySelector(selector);
        return element?.GetAttributeValue("content", null)?.Trim() ?? string.Empty;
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
