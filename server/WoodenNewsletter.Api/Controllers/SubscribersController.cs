using Microsoft.AspNetCore.Mvc;
using WoodenNewsletter.Api.Contracts;
using WoodenNewsletter.Api.Services;

namespace WoodenNewsletter.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class SubscribersController(SubscriberService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateSubscriberRequest request, CancellationToken ct)
    {
        try { return CreatedAtAction(nameof(Get), await service.CreateAsync(request, ct)); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, ChangeSubscriberStatusRequest request, CancellationToken ct)
    {
        var item = await service.SetStatusAsync(id, request.IsActive, ct);
        return item is null ? NotFound() : Ok(item);
    }
}
