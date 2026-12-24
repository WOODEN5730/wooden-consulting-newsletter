
namespace WoodenNewsletter.Api.Events;

public interface INewsletterEventDispatcher
{
    Task DispatchPublishedAsync(
        NewsletterPublishedEventArgs args,
        CancellationToken ct);
}

public sealed class NewsletterEventDispatcher(
    IServiceScopeFactory scopeFactory)
    : INewsletterEventDispatcher
{
    public async Task DispatchPublishedAsync(
        NewsletterPublishedEventArgs args,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(args);

        ct.ThrowIfCancellationRequested();

        await using var scope =
            scopeFactory.CreateAsyncScope();

        var handler = scope.ServiceProvider
            .GetRequiredService<NewsletterPublishedHandler>();

        // Store the asynchronous handler operation locally.
        Task handlerTask = Task.CompletedTask;

        // Adapt the synchronous .NET event-handler delegate
        // to an asynchronous operation.
        EventHandler<NewsletterPublishedEventArgs> published =
            (_, eventArgs) =>
            {
                handlerTask = handler.HandleAsync(
                    eventArgs,
                    ct);
            };

        // Invoke the event-handler delegate.
        published(this, args);

        // Await the asynchronous handler operation.
        await handlerTask;
    }
}
