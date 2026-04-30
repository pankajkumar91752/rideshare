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

var locations = new Dictionary<Guid, DriverLocationUpdated>();

app.MapPost("/locations", async (UpdateLocationDto update, DaprClient daprClient) =>
{
    var location = new DriverLocationUpdated(update.DriverId, update.Latitude, update.Longitude, DateTime.UtcNow);
    locations[update.DriverId] = location;
    await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.DriverLocationUpdated, location);
    return Results.Ok(location);
});

app.MapGet("/drivers/nearest", (double latitude, double longitude) =>
{
    var nearest = locations.Values
        .OrderBy(l => Distance(latitude, longitude, l.Latitude, l.Longitude))
        .FirstOrDefault();

    return nearest is not null ? Results.Ok(nearest) : Results.NotFound();
});

app.MapSubscribeHandler();
app.MapGet("/health", () => Results.Ok(new { status = "Location service healthy" }));
app.Run();

static double Distance(double lat1, double lon1, double lat2, double lon2)
{
    var dx = lat1 - lat2;
    var dy = lon1 - lon2;
    return Math.Sqrt(dx * dx + dy * dy);
}
