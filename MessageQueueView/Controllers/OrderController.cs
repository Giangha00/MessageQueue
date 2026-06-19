using MessageQueueView.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RabbitMqDemo;
using RabbitMqDemo.Data;
using RabbitMqDemo.Models;
using RabbitMqDemo.Services;

namespace MessageQueueView.Controllers;

public class OrderController : Controller
{
    private readonly AppDbContext _dbContext;
    private readonly MessageProducer _messageProducer;
    private readonly ArticleScraperService _scraper;
    private readonly string _rabbitMqHost;

    public OrderController(
        AppDbContext dbContext,
        MessageProducer messageProducer,
        ArticleScraperService scraper,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _messageProducer = messageProducer;
        _scraper = scraper;
        _rabbitMqHost = configuration["RabbitMq:HostName"] ?? "localhost";
    }

    public async Task<IActionResult> Index()
    {
        var articles = await _dbContext.Articles
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return View(articles);
    }

    public async Task<IActionResult> Detail(int id)
    {
        var article = await _dbContext.Articles.FindAsync(id);
        if (article == null)
            return NotFound();

        return View(article);
    }

    public IActionResult Create()
    {
        return View(new CrawlRequest());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(CrawlRequest request)
    {
        ValidateRequest(request);

        if (!ModelState.IsValid)
        {
            return View("Create", request);
        }

        var previews = await _scraper.ScrapeCategoryListAsync(request.CategoryUrl, request.ListSelectors);
        if (previews.Count == 0)
        {
            ModelState.AddModelError(nameof(request.CategoryUrl), "Không tìm thấy bài báo với bộ selector danh sách đã nhập.");
            return View("Create", request);
        }

        var messages = previews.Select(preview => new ArticleUrlMessage
        {
            Url = preview.Url,
            CategoryName = request.CategoryName,
            ListTitle = preview.Title,
            ListContent = preview.Content,
            ListImageUrl = preview.ImageUrl,
            DetailSelectors = request.DetailSelectors,
            CreatedAt = DateTime.Now
        }).ToList();

        await _messageProducer.PublishArticleUrlsAsync(messages, _rabbitMqHost);

        TempData["Success"] = $"Đã gửi {messages.Count} URL vào RabbitMQ. Consumer (MessageQueueDemo) sẽ xử lý và lưu vào MySQL.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearAll()
    {
        await _dbContext.Articles.ExecuteDeleteAsync();
        TempData["Success"] = "Đã xóa tất cả bài báo.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidateRequest(CrawlRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CategoryName))
            ModelState.AddModelError(nameof(request.CategoryName), "Vui lòng nhập tên chuyên mục.");

        if (string.IsNullOrWhiteSpace(request.CategoryUrl))
            ModelState.AddModelError(nameof(request.CategoryUrl), "Vui lòng nhập URL chuyên mục.");

        ValidateSelectorGroup(request.ListSelectors, "ListSelectors", "danh sách");
        ValidateSelectorGroup(request.DetailSelectors, "DetailSelectors", "chi tiết");
    }

    private void ValidateSelectorGroup(ScrapeSelectors selectors, string prefix, string label)
    {
        if (string.IsNullOrWhiteSpace(selectors.Title))
            ModelState.AddModelError($"{prefix}.Title", $"Vui lòng nhập selector tiêu đề {label}.");

        if (string.IsNullOrWhiteSpace(selectors.Content))
            ModelState.AddModelError($"{prefix}.Content", $"Vui lòng nhập selector nội dung {label}.");

        if (string.IsNullOrWhiteSpace(selectors.Image))
            ModelState.AddModelError($"{prefix}.Image", $"Vui lòng nhập selector ảnh {label}.");
    }
}
