namespace RideSharing.Shared;

/// <summary>
/// Phase 4: Production-grade resilience patterns
/// </summary>
public class ResiliencePolicy
{
    /// <summary>
    /// Retry policy configuration for transient failures
    /// </summary>
    public static class RetryPolicy
    {
        public const int MaxRetries = 3;
        public const int InitialDelayMs = 100;
        public static TimeSpan BaseDelay => TimeSpan.FromMilliseconds(InitialDelayMs);
        public const double BackoffMultiplier = 2.0;
    }

    /// <summary>
    /// Circuit breaker configuration for cascading failures
    /// </summary>
    public static class CircuitBreakerPolicy
    {
        public const int FailureThreshold = 5;
        public const int SuccessThreshold = 2;
        public static TimeSpan Timeout => TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// Timeout policy for async operations
    /// </summary>
    public static class TimeoutPolicy
    {
        public static TimeSpan HttpCallTimeout => TimeSpan.FromSeconds(10);
        public static TimeSpan DatabaseTimeout => TimeSpan.FromSeconds(5);
    }
}

/// <summary>
/// Phase 4: Event idempotency for Kafka consumers
/// Ensures exactly-once processing by tracking processed event IDs
/// </summary>
public interface IIdempotencyStore
{
    Task<bool> HasBeenProcessedAsync(string messageId, CancellationToken ct = default);
    Task MarkAsProcessedAsync(string messageId, CancellationToken ct = default);
}

/// <summary>
/// In-memory implementation for demo purposes
/// In production, use Redis or a persistent store
/// </summary>
public class InMemoryIdempotencyStore : IIdempotencyStore
{
    private readonly HashSet<string> _processedIds = new();
    private readonly object _lock = new();

    public Task<bool> HasBeenProcessedAsync(string messageId, CancellationToken ct = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_processedIds.Contains(messageId));
        }
    }

    public Task MarkAsProcessedAsync(string messageId, CancellationToken ct = default)
    {
        lock (_lock)
        {
            _processedIds.Add(messageId);
        }
        return Task.CompletedTask;
    }
}

/// <summary>
/// Phase 4: Audit logging for compliance and debugging
/// </summary>
public record AuditLog(
    string EventType,
    Guid? UserId,
    Guid? EntityId,
    string Action,
    string Details,
    DateTime Timestamp,
    string IpAddress = "");

/// <summary>
/// Phase 4: Domain events with metadata for traceability
/// </summary>
public record DomainEvent(
    string EventId,
    string EventType,
    object Payload,
    Guid? UserId,
    DateTime OccurredAt,
    Dictionary<string, string> Metadata);

/// <summary>
/// Phase 4: Rate limiting configuration
/// </summary>
public class RateLimitPolicy
{
    public const int RequestsPerMinute = 60;
    public const int BurstSize = 10;
    public static TimeSpan Window => TimeSpan.FromMinutes(1);
}
