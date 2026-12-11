namespace Seedysoft.Libs.Infrastructure.Shared.Entities;

[System.Diagnostics.DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public sealed class SubscriberSubscription
{
    public long SubscriberId { get; set; }

    public long SubscriptionId { get; set; }

    private string GetDebuggerDisplay => $"{SubscriberId} subscrito a {SubscriptionId}";
}
