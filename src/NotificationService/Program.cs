using Dapr.Client;
using RideSharing.Shared;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDaprClient();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});
builder.Services.AddWebSockets(options =>
{
    options.KeepAliveInterval = TimeSpan.FromSeconds(120);
});

var app = builder.Build();
app.UseCors();
app.UseWebSockets();

var notifications = new List<NotificationPayload>();
// For Phase 3: Track WebSocket connections per user
var connectedClients = new ConcurrentDictionary<Guid, List<WebSocket>>();

app.MapSubscribeHandler();

// Phase 3 & 4: Enhanced WebSocket endpoint for real-time notifications
app.MapGet("/ws/{userId}", async (string userId, HttpContext context) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
    var userIdGuid = Guid.Parse(userId);

    // Add to connected clients
    connectedClients.AddOrUpdate(userIdGuid, 
        new List<WebSocket> { webSocket }, 
        (key, list) => { list.Add(webSocket); return list; });

    await HandleWebSocketConnection(webSocket, userIdGuid);
});

// Phase 3: Event handlers with WebSocket broadcasting
app.MapPost($"/{EventTopics.DriverAssigned}", async (DriverAssigned assigned, DaprClient daprClient) =>
{
    var notification = new NotificationPayload(
        assigned.DriverId,
        "driver",
        "New Ride Assignment",
        $"You have been assigned to ride {assigned.RideId}",
        null,
        DateTime.UtcNow);
    
    notifications.Add(notification);
    await BroadcastNotificationToClient(assigned.DriverId, notification);
    return Results.Ok(notification);
});

app.MapPost($"/{EventTopics.RideStarted}", async (RideStarted started, DaprClient daprClient) =>
{
    var notification = new NotificationPayload(
        started.DriverId,
        "driver",
        "Ride Started",
        $"Ride {started.RideId} has started",
        null,
        DateTime.UtcNow);
    
    notifications.Add(notification);
    await BroadcastNotificationToClient(started.DriverId, notification);
    return Results.Ok(notification);
});

app.MapPost($"/{EventTopics.RideCompleted}", async (RideCompleted completed, DaprClient daprClient) =>
{
    var notification = new NotificationPayload(
        completed.DriverId,
        "driver",
        "Ride Completed",
        $"Ride {completed.RideId} completed. Fare: ${completed.TotalFare}",
        null,
        DateTime.UtcNow);
    
    notifications.Add(notification);
    await BroadcastNotificationToClient(completed.DriverId, notification);
    return Results.Ok(notification);
});

// Phase 3: Broadcast location updates too
app.MapPost($"/{EventTopics.DriverLocationUpdated}", async (DriverLocationUpdated location, DaprClient daprClient) =>
{
    var locationMessage = new DriverLocationMessage(location.DriverId, location.Latitude, location.Longitude, location.UpdatedAt);
    var realtimeMsg = new RealtimeMessage("driver-location", location.DriverId, DateTime.UtcNow, locationMessage);
    await BroadcastToAllClients(realtimeMsg);
    return Results.Ok(realtimeMsg);
});

app.MapGet("/notifications", () => Results.Ok(notifications));
app.MapGet("/health", () => Results.Ok(new { status = "Notification service healthy" }));

app.Run();

async Task HandleWebSocketConnection(WebSocket webSocket, Guid userId)
{
    var buffer = new byte[1024 * 4];
    try
    {
        WebSocketReceiveResult result = await webSocket.ReceiveAsync(
            new ArraySegment<byte>(buffer), CancellationToken.None);

        while (!result.CloseStatus.HasValue)
        {
            // Echo or process messages if needed
            result = await webSocket.ReceiveAsync(
                new ArraySegment<byte>(buffer), CancellationToken.None);
        }

        await webSocket.CloseAsync(
            result.CloseStatus.Value, result.CloseStatusDescription, CancellationToken.None);
    }
    finally
    {
        webSocket.Dispose();
        // Remove from connected clients
        if (connectedClients.TryGetValue(userId, out var clients))
        {
            clients.Remove(webSocket);
        }
    }
}

async Task BroadcastNotificationToClient(Guid userId, NotificationPayload notification)
{
    var realtimeMsg = new RealtimeMessage("notification", userId, DateTime.UtcNow, notification);
    if (connectedClients.TryGetValue(userId, out var clients))
    {
        var jsonData = JsonSerializer.Serialize(realtimeMsg);
        var data = Encoding.UTF8.GetBytes(jsonData);

        foreach (var client in clients.ToList())
        {
            if (client.State == WebSocketState.Open)
            {
                try
                {
                    await client.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { /* Handle send errors */ }
            }
        }
    }
}

async Task BroadcastToAllClients(RealtimeMessage message)
{
    var jsonData = JsonSerializer.Serialize(message);
    var data = Encoding.UTF8.GetBytes(jsonData);

    foreach (var (userId, clients) in connectedClients)
    {
        foreach (var client in clients.ToList())
        {
            if (client.State == WebSocketState.Open)
            {
                try
                {
                    await client.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { /* Handle send errors */ }
            }
        }
    }
}
