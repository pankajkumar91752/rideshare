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

var eventCounters = new Dictionary<string, int>();

void CountEvent(string name)
{
    if (!eventCounters.ContainsKey(name)) eventCounters[name] = 0;
    eventCounters[name]++;
}

app.MapSubscribeHandler();

app.MapPost($"/{EventTopics.RideRequested}", (RideRequested ride) =>
{
    CountEvent(EventTopics.RideRequested);
    return Results.Ok();
});

app.MapPost($"/{EventTopics.DriverAssigned}", (DriverAssigned assigned) =>
{
    CountEvent(EventTopics.DriverAssigned);
    return Results.Ok();
});

app.MapPost($"/{EventTopics.RideStarted}", (RideStarted started) =>
{
    CountEvent(EventTopics.RideStarted);
    return Results.Ok();
});

app.MapPost($"/{EventTopics.RideCompleted}", (RideCompleted completed) =>
{
    CountEvent(EventTopics.RideCompleted);
    return Results.Ok();
});

app.MapPost($"/{EventTopics.PricingCalculated}", (PricingCalculated pricing) =>
{
    CountEvent(EventTopics.PricingCalculated);
    return Results.Ok();
});

app.MapPost($"/{EventTopics.DriverLocationUpdated}", (DriverLocationUpdated location) =>
{
    CountEvent(EventTopics.DriverLocationUpdated);
    return Results.Ok();
});

app.MapGet("/metrics", () => Results.Ok(eventCounters));
app.MapGet("/health", () => Results.Ok(new { status = "Analytics service healthy" }));
app.Run();
