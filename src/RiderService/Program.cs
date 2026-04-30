using Dapr.Client;
using RideSharing.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDaprClient();
builder.Services.AddHttpClient();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
var app = builder.Build();
app.UseCors();

var rides = new List<RideRequested>();

app.MapGet("/rides", () => Results.Ok(rides));

app.MapPost("/rides", async (RideRequestDto request, DaprClient daprClient, IHttpClientFactory httpClientFactory) =>
{
    var ride = new RideRequested(
        Guid.NewGuid(),
        request.RiderId,
        request.PickupLatitude,
        request.PickupLongitude,
        request.DestinationLatitude,
        request.DestinationLongitude,
        DateTime.UtcNow);

    try
    {
        await daprClient.PublishEventAsync(EventTopics.PubSubName, EventTopics.RideRequested, ride);
    }
    catch
    {
        var client = httpClientFactory.CreateClient();
        await client.PostAsJsonAsync("http://trip-service:80/ride-requested", ride);
    }

    rides.Add(ride);
    return Results.Created($"/rides/{ride.RideId}", ride);
});

app.MapGet("/health", () => Results.Ok(new { status = "Rider service healthy" }));
app.Run();
