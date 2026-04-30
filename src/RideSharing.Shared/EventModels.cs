namespace RideSharing.Shared;

public static class EventTopics
{
    public const string PubSubName = "pubsub";
    public const string RideRequested = "ride-requested";
    public const string DriverAssigned = "driver-assigned";
    public const string RideStarted = "ride-started";
    public const string RideCompleted = "ride-completed";
    public const string PricingCalculated = "pricing-calculated";
    public const string DriverLocationUpdated = "driver-location-updated";
    public const string NotificationRequested = "notification-requested";
    public const string SurgeZoneUpdated = "surge-zone-updated";
    public const string RideCancelled = "ride-cancelled";
}

// Real-time WebSocket message models
public record RealtimeMessage(
    string MessageType, 
    Guid? EntityId, 
    DateTime Timestamp, 
    object Payload);

public record DriverLocationMessage(
    Guid DriverId,
    double Latitude,
    double Longitude,
    DateTime UpdatedAt);

public record TripStatusMessage(
    Guid TripId,
    Guid RiderId,
    Guid DriverId,
    string Status,
    DateTime UpdatedAt);

public record SurgeZoneUpdate(
    string ZoneId,
    double Latitude,
    double Longitude,
    double Radius,
    decimal SurgeMultiplier,
    DateTime UpdatedAt);

public record NotificationPayload(
    Guid RecipientId,
    string RecipientType,
    string Title,
    string Message,
    string? ActionUrl,
    DateTime CreatedAt,
    bool IsRead = false);

public record RiderProfile(Guid RiderId, string Name, string PhoneNumber);
public record DriverProfile(Guid DriverId, string Name, string Vehicle, bool Available, double Latitude, double Longitude);
public record TripRecord(Guid TripId, Guid RiderId, Guid DriverId, string Status, double StartLatitude, double StartLongitude, double EndLatitude, double EndLongitude, decimal Fare);
public record RideRequested(Guid RideId, Guid RiderId, double PickupLatitude, double PickupLongitude, double DestinationLatitude, double DestinationLongitude, DateTime RequestedAt);
public record DriverAssigned(Guid RideId, Guid DriverId, DateTime AssignedAt);
public record RideStarted(Guid RideId, Guid DriverId, DateTime StartedAt);
public record RideCompleted(Guid RideId, Guid DriverId, DateTime CompletedAt, decimal TotalFare);
public record PricingCalculated(Guid RideId, decimal EstimatedFare, string Currency, decimal SurgeMultiplier = 1.0m);
public record DriverLocationUpdated(Guid DriverId, double Latitude, double Longitude, DateTime UpdatedAt);
public record RideCancelled(Guid RideId, Guid CancelledBy, string Reason, DateTime CancelledAt);
public record NotificationMessage(string RecipientType, Guid RecipientId, string Message, DateTime CreatedAt);
public record RideRequestDto(Guid RiderId, double PickupLatitude, double PickupLongitude, double DestinationLatitude, double DestinationLongitude);
public record UpdateLocationDto(Guid DriverId, double Latitude, double Longitude);
public record SurgeZoneDto(string ZoneId, double Latitude, double Longitude, double Radius, decimal SurgeMultiplier);

// Idempotency support
public record EventEnvelope(
    string MessageId,
    string EventType,
    object EventData,
    DateTime CreatedAt,
    Dictionary<string, string>? Metadata = null);
