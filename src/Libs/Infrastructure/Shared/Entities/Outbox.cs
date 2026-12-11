namespace Seedysoft.Libs.Infrastructure.Shared.Entities;

public abstract class OutboxBase
{
    public long OutboxId { get; set; }

    public string Payload { get; set; } = default!;

    public Subscription.Name SubscriptionName { get; set; }

    public long? SubscriptionId { get; set; }

    public DateTimeOffset? SentAtDateTimeOffset { get; set; }
}

[System.Diagnostics.DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public sealed class Outbox : OutboxBase
{
    public Outbox(Subscription.Name subscriptionName, string payload) : base()
    {
        SubscriptionName = subscriptionName;
        Payload = payload;
    }

    private string GetDebuggerDisplay
        => $"{SubscriptionName} {SubscriptionId} {(SentAtDateTimeOffset.HasValue ? "sent on " + SentAtDateTimeOffset.ToString() : "pending")}";
}
