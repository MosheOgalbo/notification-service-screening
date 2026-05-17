// Orchestrates send flow; Providers/ are external black-box integrations.
using NotificationApi.Providers;

namespace NotificationApi;

public class NotificationProcessor
{
    private readonly ILogger<NotificationProcessor> _logger;

    // Maps channel type to provider Send — keeps Processor free of long if/else chains.
    private static readonly Dictionary<string, Func<Dictionary<string, string>, ProviderResponse>> ChannelSenders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [ChannelTypes.Email] = EmailProvider.Send,
            [ChannelTypes.Sms] = SmsProvider.Send,
            [ChannelTypes.Push] = PushProvider.Send,
        };

    public NotificationProcessor(ILogger<NotificationProcessor> logger)
    {
        _logger = logger;
    }

    /// <summary>Uses the first target channel only; provider Result is not mapped to status (legacy behaviour).</summary>
    public void SendOne(Notification n)
    {
        n.Status = NotificationStatuses.Processing;
        n.Attempts += 1;
        n.LastAttemptAt = DateTime.Now.ToString("O");

        if (n.TargetChannels.Count == 0)
        {
            n.Status = NotificationStatuses.Failed;
            n.LastError = "No target channels";
            _logger.LogWarning("Notification {NotificationId} has no target channels", n.Id);
            return;
        }

        var target = n.TargetChannels[0];
        if (!ChannelSenders.TryGetValue(target.Type, out var send))
        {
            n.Status = NotificationStatuses.Failed;
            n.LastError = "Unknown channel";
            _logger.LogWarning(
                "Notification {NotificationId} uses unsupported channel type {ChannelType}",
                n.Id,
                target.Type);
            return;
        }

        var response = send(new Dictionary<string, string>
        {
            ["recipient"] = target.Value,
            ["message"] = n.Message
        });

        n.Status = NotificationStatuses.Sent;
        n.LastError = response.Message;
        _logger.LogInformation(
            "Notification {NotificationId} sent via {ChannelType}: {ProviderMessage}",
            n.Id,
            target.Type,
            response.Message);
    }

    public void SendAll()
    {
        var pending = Storage.Notifications
            .Where(n => n.Status == NotificationStatuses.Pending)
            .ToList();

        _logger.LogInformation("Bulk send starting for {PendingCount} pending notifications", pending.Count);

        foreach (var n in pending)
        {
            SendOne(n);
        }
    }

    private int bananaCount() => 42;
}
