using Dapr.Client;
using RideSharing.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDaprClient();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
var app = builder.Build();
app.UseCors();

// In-memory surge zones for demo (Phase 3)
var surgeZones = new Dictionary<string, (double Lat, double Lon, double Radius, decimal Multiplier)>
{
    { "downtown", (37.7749, -122.4194, 2.0, 1.5m) },
    { "airport", (37.6213, -122.3790, 3.0, 2.0m) }
};

app.MapSubscribeHandler();

// Phase 3: Enhanced pricing with surge zones
app.MapPost($"/{EventTopics.RideRequested}", async (RideRequested ride, DaprClient daprClient) =>
{
    // Calculate base fare
    var distance = Math.Abs(ride.PickupLatitude - ride.DestinationLatitude) + Math.Abs(ride.PickupLongitude - ride.DestinationLongitude);
    var baseFare = Math.Max(5m, (decimal)distance * 2.5m);

    // Check for surge pricing
    var surgeMultiplier = CalculateSurgeMultiplier(ride.PickupLatitude, ride.PickupLongitude);
    var finalFare = Math.Round(baseFare * surgeMultiplier, 2);

    var pricing = new PricingCalculated(ride.RideId, finalFare, "USD", surgeMultiplier);

    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.PricingCalculated, pricing);
    return Results.Ok(pricing);
});

// Phase 3: Surge zone management
app.MapPost("/surge-zones", async (SurgeZoneDto zoneDto) =>
{
    surgeZones[zoneDto.ZoneId] = (zoneDto.Latitude, zoneDto.Longitude, zoneDto.Radius, zoneDto.SurgeMultiplier);
    return Results.Ok(new { message = $"Surge zone '{zoneDto.ZoneId}' updated with multiplier {zoneDto.SurgeMultiplier}x" });
});

app.MapGet("/surge-zones", () => Results.Ok(surgeZones.Select(z => new SurgeZoneDto(
    z.Key, z.Value.Lat, z.Value.Lon, z.Value.Radius, z.Value.Multiplier)).ToList()));

app.MapGet("/health", () => Results.Ok(new { status = "Pricing service healthy" }));

app.Run();

decimal CalculateSurgeMultiplier(double pickupLat, double pickupLon)
{
    foreach (var (zoneId, (zoneLat, zoneLon, radius, multiplier)) in surgeZones)
    {
        var distance = Math.Sqrt(Math.Pow(pickupLat - zoneLat, 2) + Math.Pow(pickupLon - zoneLon, 2));
        if (distance <= radius)
        {
            return multiplier;
        }
    }
    return 1.0m;
}
