using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Data;

public sealed class OutboxStore : IOutboxStore
{
    private readonly MarketplaceDbContext _db;

    public OutboxStore(MarketplaceDbContext db) => _db = db;

    public void Add(OutboxMessage message)
    {
        _db.OutboxMessages.Add(message);
    }
}
