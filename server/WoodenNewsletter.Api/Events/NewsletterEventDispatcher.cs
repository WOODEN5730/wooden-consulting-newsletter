namespace WoodenNewsletter.Api.Events;

public interface INewsletterEventDispatcher
{
    Task DispatchPublishedAsync(NewsletterPublishedEventArgs args, CancellationToken ct);
}

// The event is a genuine .NET event. The async adapter invokes its subscribers and awaits
// their work so publication can report enqueue failures rather than silently losing them.
public sealed class NewsletterEventDispatcher(IServiceScopeFactory scopeFactory)
    : INewsletterEventDispatcher
{
    public async Task DispatchPublishedAsync(NewsletterPublishedEventArgs args, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<NewsletterPublishedHandler>();
        EventHandler<NewsletterPublishedEventArgs> published = (_, eventArgs) =>
        {
            // The handler task is captured and awaited immediately after the event invocation.
            _pending = handler.HandleAsync(eventArgs, ct);
        };

        _pending = Task.CompletedTask;
        published(this, args);
        await _pending;
    }

    private Task _pending = Task.CompletedTask;
}
