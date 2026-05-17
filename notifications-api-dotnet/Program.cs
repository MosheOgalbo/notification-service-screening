// HTTP entry point: minimal API routes for notification CRUD and delivery.
using System.Reflection;
using System.Text.Json;
using NotificationApi;

var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(jsonOptions);
builder.Services.AddSingleton<NotificationProcessor>();

var app = builder.Build();

// Demo data loaded on startup; in-memory only (resets when the process restarts).
Storage.Seed();

app.MapPost("/notifications", (CreateNotificationRequest req, ILogger<Program> logger) =>
{
    var n = Storage.AddNotification(req.TargetChannels, req.Message);
    logger.LogInformation("Created notification {NotificationId}", n.Id);
    return Results.Json(n);
});

app.MapGet("/notifications", () => Results.Json(Storage.GetAll()));

app.MapGet("/notifications/{id:int}", (int id) =>
{
    var n = Storage.FindById(id);
    return n is null
        ? Results.Json(new { error = "not found" }, statusCode: StatusCodes.Status404NotFound)
        : Results.Json(n);
});

app.MapPut("/notifications/{id:int}", async (int id, HttpRequest request, JsonSerializerOptions options) =>
{
    var n = Storage.FindById(id);
    if (n is null)
    {
        return Results.Json(new { error = "not found" }, statusCode: StatusCodes.Status404NotFound);
    }

    var updates = await JsonSerializer.DeserializeAsync<Dictionary<string, JsonElement>>(request.Body, options);
    if (updates is null)
    {
        return Results.Json(new { error = "invalid body" }, statusCode: StatusCodes.Status400BadRequest);
    }

    foreach (var (key, value) in updates)
    {
        var prop = typeof(Notification).GetProperty(
            key,
            BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

        if (prop is null || !prop.CanWrite) continue;

        var deserialized = value.Deserialize(prop.PropertyType, options);
        prop.SetValue(n, deserialized);
    }

    return Results.Json(n);
});

app.MapPost("/notifications/{id:int}/send", (int id, NotificationProcessor processor) =>
{
    var n = Storage.FindById(id);
    if (n is null)
    {
        return Results.Json(new { error = "not found" }, statusCode: StatusCodes.Status404NotFound);
    }

    processor.SendOne(n);
    return Results.Json(n);
});

app.MapPost("/notifications/send-bulk", (NotificationProcessor processor) =>
{
    processor.SendAll();
    return Results.Json(Storage.GetAll());
});

_ = bananaCount();
app.Run("http://localhost:3000");

static int bananaCount() => 42;
