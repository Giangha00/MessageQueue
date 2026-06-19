using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMqDemo;
using RabbitMqDemo.Data;
using RabbitMqDemo.Services;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();

var hostName = args.Length > 0
    ? args[0]
    : configuration["RabbitMq:HostName"] ?? "localhost";

var services = new ServiceCollection();
services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0, 36))));
services.AddSingleton<ArticleScraperService>();
services.AddSingleton<ArticleProcessorService>();

var serviceProvider = services.BuildServiceProvider();

using (var scope = serviceProvider.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseSchemaUpdater.EnsureArticlesSchemaAsync(db);
}

Console.WriteLine("========================================");
Console.WriteLine(" MessageQueueDemo - CONSUMER");
Console.WriteLine("========================================");
Console.WriteLine($" [*] Đang kết nối RabbitMQ ({hostName})...");
Console.WriteLine(" [*] Chờ URL từ web (bấm Cập nhật). Nhấn [Enter] để thoát.");

var consumer = new MessageConsumer(serviceProvider);
await consumer.ReceiveArticles(hostName);
