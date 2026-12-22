using System.ComponentModel.DataAnnotations;

namespace WoodenNewsletter.Api.Contracts;

public sealed record CreateSubscriberRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(320)] string Email,
    bool HasConsented);

public sealed record ChangeSubscriberStatusRequest(bool IsActive);

public sealed record SaveNewsletterRequest(
    [Required, MaxLength(200)] string Title,
    [Required, MaxLength(250)] string Subject,
    [Required] string HtmlContent);
