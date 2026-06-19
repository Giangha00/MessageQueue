using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMqDemo.Models;
using RabbitMqDemo.Services;

namespace RabbitMqDemo;

public class MessageConsumer
{
    private const string QueueName = "article_url_queue";
    private readonly IServiceProvider _serviceProvider;

    public MessageConsumer(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task<int> ProcessPendingMessagesAsync(
        string hostName,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory { HostName = hostName };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var processed = 0;

        while (true)
        {
            var result = await channel.BasicGetAsync(QueueName, autoAck: false, cancellationToken);
            if (result == null)
                break;

            var message = Encoding.UTF8.GetString(result.Body.ToArray());
            var articleMessage = JsonSerializer.Deserialize<ArticleUrlMessage>(message);

            if (articleMessage != null && !string.IsNullOrWhiteSpace(articleMessage.Url))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var processor = scope.ServiceProvider.GetRequiredService<ArticleProcessorService>();
                    var scraper = scope.ServiceProvider.GetRequiredService<ArticleScraperService>();
                    var dbContext = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();

                    if (await processor.ProcessAsync(articleMessage, dbContext, scraper, cancellationToken))
                        processed++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($" [!] Lỗi xử lý {articleMessage.Url}: {ex.Message}");
                }
            }

            await channel.BasicAckAsync(result.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
        }

        Console.WriteLine($" [v] Consumer đã xử lý {processed} bài mới.");
        return processed;
    }

    public async Task ReceiveArticles(string hostName, CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory { HostName = hostName };
        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            var body = ea.Body.ToArray();
            var message = Encoding.UTF8.GetString(body);
            var articleMessage = JsonSerializer.Deserialize<ArticleUrlMessage>(message);

            if (articleMessage == null || string.IsNullOrWhiteSpace(articleMessage.Url))
            {
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
                return;
            }

            try
            {
                using var scope = _serviceProvider.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ArticleProcessorService>();
                var scraper = scope.ServiceProvider.GetRequiredService<ArticleScraperService>();
                var dbContext = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();

                await processor.ProcessAsync(articleMessage, dbContext, scraper, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($" [!] Lỗi xử lý {articleMessage.Url}: {ex.Message}");
            }

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        Console.WriteLine(" [*] Consumer đang chờ URL. Nhấn [Enter] để thoát.");
        await Task.Run(() => Console.ReadLine(), cancellationToken);
    }
}
