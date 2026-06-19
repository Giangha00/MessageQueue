using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMqDemo.Models;

namespace RabbitMqDemo;

public class MessageProducer
{
    private const string QueueName = "article_url_queue";

    public async Task PublishArticleUrlsAsync(
        IEnumerable<ArticleUrlMessage> messages,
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

        var count = 0;
        foreach (var message in messages)
        {
            var json = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(json);
            var properties = new BasicProperties { Persistent = true };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: QueueName,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            count++;
        }

        Console.WriteLine($" [x] Đã gửi {count} URL vào RabbitMQ ({hostName}).");
    }
}
