using Microsoft.AspNetCore.Mvc;
using WoodenNewsletter.Api.Contracts;
using WoodenNewsletter.Api.Services;

namespace WoodenNewsletter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class NewslettersController(NewsletterService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(SaveNewsletterRequest request, CancellationToken ct) =>
        Ok(await service.CreateAsync(request, ct));

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveNewsletterRequest request, CancellationToken ct)
    {
        var item = await service.UpdateAsync(id, request, ct);
        return item is null ? NotFound(new { message = "Draft newsletter not found." }) : Ok(item);
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id, CancellationToken ct)
    {
        try
        {
            var item = await service.PublishAsync(id, ct);
            return item is null ? NotFound() : Ok(item);
        }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }
}
