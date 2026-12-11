namespace Seedysoft.Libs.Infrastructure.Shared.Entities;

[System.Diagnostics.DebuggerDisplay($"{{{nameof(GetDebuggerDisplay)}(),nq}}")]
public sealed class Subscription
{
    public enum Name
    {
        electricidad = 100,

        webComparer = 200,

        //amazon = 300,
    }

    private Subscription() { }
    public Subscription(Name subscriptionName) => SubscriptionName = subscriptionName;

    public long SubscriptionId { get; set; }

    public Name SubscriptionName { get; set; }

    public ICollection<Subscriber> Subscribers { get; set; } = [];

    private string GetDebuggerDisplay => $"{SubscriptionName} {SubscriptionId}";
}
