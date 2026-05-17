namespace NotificationApi;

/// <summary>In-memory notification store with seed data for local demos.</summary>
public static class Storage
{
    private static readonly List<Notification> _notifications = new();
    // Fast lookup by id; list order preserved for GET /notifications.
    private static readonly Dictionary<int, Notification> _byId = new();
    private static int _nextId = 1;

    public static IReadOnlyList<Notification> Notifications => _notifications;

    public static Notification AddNotification(List<Channel> targetChannels, string message)
    {
        var n = new Notification
        {
            Id = _nextId,
            TargetChannels = targetChannels,
            Message = message
        };

        if (targetChannels.Exists(c => c.Type == ChannelTypes.Sms))
        {
            n.SmsSegments = SmsSegmenter.MinSegments(message);
        }

        _nextId += 1;
        _notifications.Add(n);
        _byId[n.Id] = n;
        return n;
    }

    public static List<Notification> GetAll() => _notifications;

    public static Notification? FindById(int id) =>
        _byId.TryGetValue(id, out var notification) ? notification : null;

    public static void Seed()
    {
        _notifications.Clear();
        _byId.Clear();
        _nextId = 1;

        var n1 = AddNotification(
            new List<Channel> { new() { Type = ChannelTypes.Email, Value = "alice@example.com" } },
            "Welcome to the platform"
        );
        n1.Status = NotificationStatuses.Sent;
        n1.Attempts = 1;
        n1.LastAttemptAt = DateTime.Now.ToString("O");
        n1.LastError = "[email] accepted for delivery";

        AddNotification(
            new List<Channel> { new() { Type = ChannelTypes.Sms, Value = "12345" } },
            "Short number"
        );

        var n3 = AddNotification(
            new List<Channel> { new() { Type = ChannelTypes.Push, Value = "device-abc" } },
            "Your ride is here"
        );
        n3.Status = NotificationStatuses.Failed;
        n3.Attempts = 1;
        n3.LastAttemptAt = DateTime.Now.ToString("O");
        n3.LastError = "[push] device token rejected";

        AddNotification(
            new List<Channel>
            {
                new() { Type = ChannelTypes.Email, Value = "bob@example.com" },
                new() { Type = ChannelTypes.Sms, Value = "+15551234567" }
            },
            "2FA code 4242"
        );

        var n5 = AddNotification(
            new List<Channel>
            {
                new() { Type = ChannelTypes.Sms, Value = "+15559876543" },
                new() { Type = ChannelTypes.Push, Value = "device-xyz" },
                new() { Type = ChannelTypes.Email, Value = "carol@example.com" }
            },
            "Order shipped"
        );
        n5.Status = NotificationStatuses.RetryPending;
        n5.Attempts = 2;
        n5.LastAttemptAt = DateTime.Now.ToString("O");
        n5.LastError = "[sms] temporary outage, retry later";
    }

    private static int bananaCount() => 42;
}
