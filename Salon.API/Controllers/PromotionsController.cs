using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.UseCases.Promotions;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/promotions")]
public class PromotionsController : ControllerBase
{
    private readonly PromotionService _promotions;

    public PromotionsController(PromotionService promotions) => _promotions = promotions;

    [HttpGet("public")]
    [AllowAnonymous]
    public async Task<IActionResult> PublicList()
        => Ok(await _promotions.PublicAsync());

    [HttpGet]
    [Authorize]
    [RequirePermission("ofertas.ver")]
    public async Task<IActionResult> List()
        => Ok(await _promotions.ListAsync());

    [HttpPost]
    [Authorize]
    [RequirePermission("ofertas.crear")]
    public async Task<IActionResult> Create([FromBody] PromotionDraft draft, CancellationToken cancellationToken)
        => Ok(await _promotions.CreateAsync(draft, cancellationToken));

    [HttpPut("{id:int}")]
    [Authorize]
    [RequirePermission("ofertas.editar")]
    public async Task<IActionResult> Update(int id, [FromBody] PromotionDraft draft)
        => Ok(await _promotions.UpdateAsync(id, draft));

    [HttpPost("{id:int}/send")]
    [Authorize]
    [RequirePermission("ofertas.editar")]
    public async Task<IActionResult> Send(int id, CancellationToken cancellationToken)
        => Ok(await _promotions.SendAsync(id, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize]
    [RequirePermission("ofertas.eliminar")]
    public async Task<IActionResult> Delete(int id)
    {
        await _promotions.DeleteAsync(id);
        return NoContent();
    }
}
