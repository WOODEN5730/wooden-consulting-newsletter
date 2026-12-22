using System.Threading.Channels;

namespace WoodenNewsletter.Api.Events;

public sealed record DeliveryJob(int NewsletterId, int SubscriberId, string Email, string Subject);

public sealed class DeliveryQueue
{
    private readonly Channel<DeliveryJob> _channel =
        Channel.CreateBounded<DeliveryJob>(new BoundedChannelOptions(5000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(DeliveryJob job, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(job, ct);

    public IAsyncEnumerable<DeliveryJob> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
