using Dapr.Client;
using RideSharing.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDaprClient();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// Phase 4: Register resilience and idempotency services
builder.Services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();

var app = builder.Build();
app.UseCors();

var trips = new List<TripRecord>();
var auditLogs = new List<AuditLog>();
var idempotencyStore = app.Services.GetRequiredService<IIdempotencyStore>();

app.MapSubscribeHandler();

// Phase 4: Audit logging utility
Func<string, Guid?, Guid?, string, string, Task> LogAudit = async (eventType, userId, entityId, action, details) =>
{
    var log = new AuditLog(eventType, userId, entityId, action, details, DateTime.UtcNow);
    auditLogs.Add(log);
    Console.WriteLine($"[AUDIT] {log.EventType} - {log.Action}: {log.Details}");
};

// Phase 4: Idempotent event handler with retry logic
async Task<TripRecord?> CreateTripIdempotent(RideRequested ride, DaprClient daprClient)
{
    // Check if already processed
    string messageId = $"ride-requested-{ride.RideId}";
    if (await idempotencyStore.HasBeenProcessedAsync(messageId))
    {
        Console.WriteLine($"[IDEMPOTENCY] Duplicate message detected: {messageId}");
        return trips.FirstOrDefault(t => t.TripId == ride.RideId);
    }

    var availableDrivers = await daprClient.InvokeMethodAsync<List<DriverProfile>>(HttpMethod.Get, "driver-service", "drivers/available");
    var driver = availableDrivers.FirstOrDefault();
    if (driver is null)
    {
        await LogAudit("RideRequested", ride.RiderId, ride.RideId, "AssignmentFailed", "No available drivers");
        return null;
    }

    var trip = new TripRecord(
        ride.RideId,
        ride.RiderId,
        driver.DriverId,
        "Assigned",
        ride.PickupLatitude,
        ride.PickupLongitude,
        ride.DestinationLatitude,
        ride.DestinationLongitude,
        0m);

    trips.Add(trip);
    await idempotencyStore.MarkAsProcessedAsync(messageId);
    await LogAudit("RideRequested", ride.RiderId, ride.RideId, "Assigned", $"Driver {driver.DriverId}");

    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.DriverAssigned,
        new DriverAssigned(ride.RideId, driver.DriverId, DateTime.UtcNow));

    return trip;
}

app.MapPost($"/{EventTopics.RideRequested}", async (RideRequested ride, DaprClient daprClient) =>
{
    try
    {
        var trip = await CreateTripIdempotent(ride, daprClient);
        return trip is not null ? Results.Ok(trip) : Results.NotFound(new { message = "No available drivers" });
    }
    catch (Exception ex)
    {
        await LogAudit("RideRequested", ride.RiderId, ride.RideId, "Error", ex.Message);
        return Results.StatusCode(StatusCodes.Status500InternalServerError);
    }
});

app.MapPost("/trips/{tripId}/start", async (Guid tripId, DaprClient daprClient) =>
{
    var trip = trips.FirstOrDefault(t => t.TripId == tripId);
    if (trip is null) return Results.NotFound();

    trips.Remove(trip);
    trip = trip with { Status = "Started" };
    trips.Add(trip);

    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.RideStarted,
        new RideStarted(trip.TripId, trip.DriverId, DateTime.UtcNow));

    return Results.Ok(trip);
});

app.MapPost("/trips/{tripId}/complete", async (Guid tripId, DaprClient daprClient) =>
{
    var trip = trips.FirstOrDefault(t => t.TripId == tripId);
    if (trip is null) return Results.NotFound();

    trips.Remove(trip);
    var totalFare = Math.Max(5m, (decimal)(Math.Abs(trip.StartLatitude - trip.EndLatitude) + Math.Abs(trip.StartLongitude - trip.EndLongitude)) * 2.5m);
    trip = trip with { Status = "Completed", Fare = Math.Round(totalFare, 2) };
    trips.Add(trip);

    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.RideCompleted,
        new RideCompleted(trip.TripId, trip.DriverId, DateTime.UtcNow, trip.Fare));

    return Results.Ok(trip);
});

// Phase 3: Cancellation endpoint
app.MapPost("/trips/{tripId}/cancel", async (Guid tripId, Guid cancelledBy, string reason, DaprClient daprClient) =>
{
    var trip = trips.FirstOrDefault(t => t.TripId == tripId);
    if (trip is null) return Results.NotFound();

    trips.Remove(trip);
    trip = trip with { Status = "Cancelled" };
    trips.Add(trip);

    var cancellation = new RideCancelled(trip.TripId, cancelledBy, reason, DateTime.UtcNow);
    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.RideCancelled, cancellation);

    return Results.Ok(new { trip, cancellation });
});

app.MapGet("/trips", () => Results.Ok(trips));
app.MapGet("/trips/{tripId}", (Guid tripId) =>
{
    var trip = trips.FirstOrDefault(t => t.TripId == tripId);
    return trip is not null ? Results.Ok(trip) : Results.NotFound();
});

// Phase 4: Audit log endpoints for compliance
app.MapGet("/audit-logs", () => Results.Ok(auditLogs));
app.MapGet("/audit-logs/trip/{tripId}", (Guid tripId) =>
{
    var logs = auditLogs.Where(l => l.EntityId == tripId).ToList();
    return Results.Ok(logs);
});

app.MapGet("/health", () => Results.Ok(new { status = "Trip service healthy" }));
app.Run();
