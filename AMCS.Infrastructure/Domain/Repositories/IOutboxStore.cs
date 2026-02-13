using AMCS.Infrastructure.Domain.Entities;

namespace AMCS.Infrastructure.Domain.Repositories;

/// <summary>Adds outbox messages to the current DbContext. Does not call SaveChanges; caller commits in same transaction.</summary>
public interface IOutboxStore
{
    void Add(OutboxMessage message);
}
