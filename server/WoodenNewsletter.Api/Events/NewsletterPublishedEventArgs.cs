namespace WoodenNewsletter.Api.Events;

public sealed class NewsletterPublishedEventArgs(
    int newsletterId, string title, string subject) : EventArgs
{
    public int NewsletterId { get; } = newsletterId;
    public string Title { get; } = title;
    public string Subject { get; } = subject;
}
