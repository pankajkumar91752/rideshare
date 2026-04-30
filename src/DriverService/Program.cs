using RideSharing.Shared;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
var app = builder.Build();
app.UseCors();

var drivers = new List<DriverProfile>();

app.MapPost("/drivers", (DriverProfile profile) =>
{
    drivers.Add(profile with { Available = true });
    return Results.Created($"/drivers/{profile.DriverId}", profile);
});

app.MapPut("/drivers/{driverId}/availability", (Guid driverId, bool available) =>
{
    var driver = drivers.FirstOrDefault(d => d.DriverId == driverId);
    if (driver is null) return Results.NotFound();

    drivers.Remove(driver);
    drivers.Add(driver with { Available = available });
    return Results.Ok(driver);
});

app.MapGet("/drivers/available", () => Results.Ok(drivers.Where(d => d.Available)));
app.MapGet("/drivers/{driverId}", (Guid driverId) =>
{
    var driver = drivers.FirstOrDefault(d => d.DriverId == driverId);
    return driver is not null ? Results.Ok(driver) : Results.NotFound();
});

app.MapSubscribeHandler();

app.MapPost($"/{EventTopics.DriverAssigned}", (DriverAssigned assigned) =>
{
    var driver = drivers.FirstOrDefault(d => d.DriverId == assigned.DriverId);
    if (driver is null) return Results.NotFound();

    drivers.Remove(driver);
    drivers.Add(driver with { Available = false });
    return Results.Ok();
});

app.MapGet("/health", () => Results.Ok(new { status = "Driver service healthy" }));
app.Run();
