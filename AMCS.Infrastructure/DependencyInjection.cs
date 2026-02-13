using AMCS.Infrastructure.Application.Services;
using AMCS.Infrastructure.Caching;
using AMCS.Infrastructure.Data;
using AMCS.Infrastructure.Domain.Repositories;
using AMCS.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AMCS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // EF Core
        var connectionString = configuration.GetConnectionString("Marketplace");
        if (!string.IsNullOrEmpty(connectionString))
        {
            // If the connection string appears to be a SQLite connection (contains Data Source or a .db file),
            // use the Sqlite provider. Otherwise assume Postgres.
            if (connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
                || connectionString.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
                || connectionString.StartsWith("Filename=", StringComparison.OrdinalIgnoreCase))
            {
                services.AddDbContext<MarketplaceDbContext>(o => o.UseSqlite(connectionString));
            }
            else
            {
                services.AddDbContext<MarketplaceDbContext>(o =>
                    o.UseNpgsql(connectionString, npgsql =>
                    {
                        npgsql.EnableRetryOnFailure(3);
                        npgsql.CommandTimeout(30);
                    }));
            }
        }
        else
        {
            services.AddDbContext<MarketplaceDbContext>(o =>
                o.UseSqlite("Data Source=marketplace.db"));
        }

        // Redis for frequently accessed data (Customer, Contractor by ID); fallback to in-memory if not configured
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(o =>
            {
                o.Configuration = redisConnection;
                o.InstanceName = "AMCS:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        // Repositories (EF Core)
        services.AddScoped<CustomerRepository>();
        services.AddScoped<ContractorRepository>();
        services.AddScoped<JobRepository>();
        services.AddScoped<JobOfferRepository>();

        // Cached repositories (Redis / memory) for frequently accessed aggregates
        services.AddScoped<ICustomerRepository>(sp =>
        {
            var inner = sp.GetRequiredService<CustomerRepository>();
            var cache = sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisCachedCustomerRepository>>();
            return new RedisCachedCustomerRepository(inner, cache, logger);
        });
        services.AddScoped<IContractorRepository>(sp =>
        {
            var inner = sp.GetRequiredService<ContractorRepository>();
            var cache = sp.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
            var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<RedisCachedContractorRepository>>();
            return new RedisCachedContractorRepository(inner, cache, logger);
        });

        services.AddScoped<IJobRepository, JobRepository>();
        services.AddScoped<IJobOfferRepository, JobOfferRepository>();

        // Event queue publisher: Azure Service Bus > Azure Storage Queue (Azurite) > RabbitMQ > No-op
        var azureServiceBusConnection = configuration.GetConnectionString("ServiceBus");
        var azureStorageConnection = configuration.GetConnectionString("Storage");
        var queueName = configuration["ServiceBus:QueueName"] ?? configuration["Storage:QueueName"] ?? "amcs-job-offers";

        if (!string.IsNullOrEmpty(azureServiceBusConnection))
        {
            services.AddSingleton<IEventQueuePublisher>(sp =>
            {
                var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Messaging.AzureServiceBusPublisher>>();
                return new Messaging.AzureServiceBusPublisher(azureServiceBusConnection, queueName, logger);
            });
        }
        else if (!string.IsNullOrEmpty(azureStorageConnection))
        {
            services.AddSingleton<IEventQueuePublisher>(sp =>
            {
                var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Messaging.AzureStorageQueuePublisher>>();
                return new Messaging.AzureStorageQueuePublisher(azureStorageConnection, queueName, logger);
            });
            services.AddHostedService(sp =>
                new Messaging.QueueConsumerHostedService(
                    sp.GetRequiredService<IServiceScopeFactory>(),
                    sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Messaging.QueueConsumerHostedService>>(),
                    azureStorageConnection,
                    queueName));
        }
        else
        {
            var rabbitMqConnection = configuration.GetConnectionString("RabbitMQ");
            if (!string.IsNullOrEmpty(rabbitMqConnection))
            {
                services.AddSingleton<IEventQueuePublisher>(sp =>
                {
                    var logger = sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Messaging.RabbitMqPublisher>>();
                    return new Messaging.RabbitMqPublisher(rabbitMqConnection, logger);
                });
            }
            else
            {
                services.AddSingleton<IEventQueuePublisher, Messaging.NoOpQueuePublisher>();
            }
        }

        // Application services (DDD use cases)
        services.AddScoped<IJobService, JobService>();
        services.AddScoped<IJobOfferService, JobOfferService>();

        return services;
    }
}
