using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Common;
using CloudOpsDesk.Application.Tenants;
using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Infrastructure.Caching;
using CloudOpsDesk.Infrastructure.Messaging;
using CloudOpsDesk.Infrastructure.Persistence;
using CloudOpsDesk.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CloudOpsDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCloudOpsDesk(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<CloudOpsDeskDbContext>(options =>
        {
            var connectionString = configuration.GetConnectionString("SqlServer")
                ?? throw new InvalidOperationException("ConnectionStrings:SqlServer was not configured.");

            options.UseSqlServer(connectionString, sqlServer =>
            {
                sqlServer.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
            });
        });

        var redisConnection = configuration.GetConnectionString("Redis");

        if (string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddDistributedMemoryCache();
        }
        else
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "CloudOpsDesk:";
            });
        }

        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<TenantService>();
        services.AddScoped<TicketService>();
        services.AddScoped<IDashboardCache, DistributedDashboardCache>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<CloudOpsDeskDbContext>());
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IOutboxProcessor, OutboxProcessor>();
        services.AddSingleton<IIntegrationEventPublisher, RabbitMqIntegrationEventPublisher>();
        services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));

        return services;
    }
}
