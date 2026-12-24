
using Microsoft.AspNetCore.Mvc;
using WoodenNewsletter.Api.Contracts;
using WoodenNewsletter.Api.Services;

namespace WoodenNewsletter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class NewslettersController(
    NewsletterService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var newsletters = await service.GetAllAsync(ct);
        return Ok(newsletters);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken ct)
    {
        var newsletter = await service.GetByIdAsync(id, ct);

        if (newsletter is null)
        {
            return NotFound(new
            {
                message = "Newsletter not found."
            });
        }

        return Ok(newsletter);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        SaveNewsletterRequest request,
        CancellationToken ct)
    {
        var newsletter = await service.CreateAsync(request, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = newsletter.Id },
            newsletter);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        SaveNewsletterRequest request,
        CancellationToken ct)
    {
        var newsletter = await service.UpdateAsync(id, request, ct);

        if (newsletter is null)
        {
            return NotFound(new
            {
                message = "Draft newsletter not found."
            });
        }

        return Ok(newsletter);
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(
        int id,
        CancellationToken ct)
    {
        try
        {
            var newsletter = await service.PublishAsync(id, ct);

            if (newsletter is null)
            {
                return NotFound(new
                {
                    message = "Newsletter not found."
                });
            }

            return Ok(newsletter);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                message = ex.Message
            });
        }
    }
}
