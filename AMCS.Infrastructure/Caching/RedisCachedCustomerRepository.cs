using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Caching;

/// <summary>Redis-backed cache for frequently accessed Customer by ID (DDD - cache read model).</summary>
public sealed class RedisCachedCustomerRepository : ICustomerRepository
{
    private const string KeyPrefix = "cust:";
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(15);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly ICustomerRepository _inner;
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCachedCustomerRepository> _logger;

    public RedisCachedCustomerRepository(
        ICustomerRepository inner,
        IDistributedCache cache,
        ILogger<RedisCachedCustomerRepository> logger)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var key = KeyPrefix + id.ToString();
        try
        {
            var bytes = await _cache.GetAsync(key, ct);
            if (bytes is { Length: > 0 })
            {
                var cached = JsonSerializer.Deserialize<Customer>(bytes, JsonOptions);
                if (cached is not null)
                    return cached;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis get failed for {Key}, falling back to repository", key);
        }

        var customer = await _inner.GetByIdAsync(id, ct);
        if (customer is not null)
        {
            try
            {
                await _cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(customer, JsonOptions),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = DefaultTtl }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis set failed for {Key}", key);
            }
        }
        return customer;
    }

    public Task<IReadOnlyList<Customer>> SearchAsync(Guid? id = null, string? lastNameContains = null, int skip = 0, int take = 50, CancellationToken ct = default) =>
        _inner.SearchAsync(id, lastNameContains, skip, take, ct);

    public async Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        var created = await _inner.CreateAsync(customer, ct);
        try
        {
            var key = KeyPrefix + created.Id;
            await _cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(created, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = DefaultTtl }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis set failed after create for cust {Id}", created.Id);
        }
        return created;
    }
}
