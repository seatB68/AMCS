using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Caching;

/// <summary>Redis-backed cache for frequently accessed Contractor by ID (DDD - cache read model).</summary>
public sealed class RedisCachedContractorRepository : IContractorRepository
{
    private const string KeyPrefix = "cont:";
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(15);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly IContractorRepository _inner;
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCachedContractorRepository> _logger;

    public RedisCachedContractorRepository(
        IContractorRepository inner,
        IDistributedCache cache,
        ILogger<RedisCachedContractorRepository> logger)
    {
        _inner = inner;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Contractor?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var key = KeyPrefix + id.ToString();
        try
        {
            var bytes = await _cache.GetAsync(key, ct);
            if (bytes is { Length: > 0 })
            {
                var cached = JsonSerializer.Deserialize<Contractor>(bytes, JsonOptions);
                if (cached is not null)
                    return cached;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis get failed for {Key}, falling back to repository", key);
        }

        var contractor = await _inner.GetByIdAsync(id, ct);
        if (contractor is not null)
        {
            try
            {
                await _cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(contractor, JsonOptions),
                    new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = DefaultTtl }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis set failed for {Key}", key);
            }
        }
        return contractor;
    }

    public Task<IReadOnlyList<Contractor>> SearchAsync(Guid? id = null, string? nameContains = null, int skip = 0, int take = 50, CancellationToken ct = default) =>
        _inner.SearchAsync(id, nameContains, skip, take, ct);

    public async Task<Contractor> CreateAsync(Contractor contractor, CancellationToken ct = default)
    {
        var created = await _inner.CreateAsync(contractor, ct);
        try
        {
            var key = KeyPrefix + created.Id;
            await _cache.SetAsync(key, JsonSerializer.SerializeToUtf8Bytes(created, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = DefaultTtl }, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis set failed after create for cont {Id}", created.Id);
        }
        return created;
    }
}
