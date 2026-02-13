namespace AMCS.Infrastructure.Application;

/// <summary>Result of accepting an offer — either persisted directly or queued.</summary>
public record AcceptOfferResult(bool Success, bool IsQueued);
