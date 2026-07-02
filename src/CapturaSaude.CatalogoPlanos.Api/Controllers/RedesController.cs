using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class RedesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var list = await db.Redes.AsNoTracking().ToListAsync();
        return Ok(list);
    }
}
