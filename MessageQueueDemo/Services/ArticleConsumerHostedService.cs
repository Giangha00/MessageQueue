using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMqDemo;

namespace RabbitMqDemo.Services;

public class ArticleConsumerHostedService : BackgroundService
{
    private readonly MessageConsumer _consumer;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ArticleConsumerHostedService> _logger;

    public ArticleConsumerHostedService(
        MessageConsumer consumer,
        IConfiguration configuration,
        ILogger<ArticleConsumerHostedService> logger)
    {
        _consumer = consumer;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var hostName = _configuration["RabbitMq:HostName"] ?? "localhost";
        _logger.LogInformation("Khởi động Consumer, kết nối RabbitMQ tại {HostName}...", hostName);
        await _consumer.ReceiveArticles(hostName, stoppingToken);
    }
}
