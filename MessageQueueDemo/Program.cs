using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RabbitMqDemo;
using RabbitMqDemo.Data;
using RabbitMqDemo.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        new MySqlServerVersion(new Version(8, 0, 36))));

builder.Services.AddSingleton<ArticleScraperService>();
builder.Services.AddScoped<ArticleProcessorService>();
builder.Services.AddSingleton<MessageConsumer>();
builder.Services.AddHostedService<ArticleConsumerHostedService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DatabaseMigrationHelper.MigrateAsync(db);
}

await host.RunAsync();
