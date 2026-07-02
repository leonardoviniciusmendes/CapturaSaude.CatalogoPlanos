using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class PlanosController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var list = await db.Planos.AsNoTracking().ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, [FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var p = await db.Planos
            .Include(pl => pl.Faixas)
            .Include(pl => pl.Tabelas)
            .Include(pl => pl.Redes)
            .Include(pl => pl.Informacoes)
            .FirstOrDefaultAsync(pl => pl.Id == id);
        if (p == null) return NotFound();
        return Ok(p);
    }

    [HttpGet("{id}/precos")]
    public async Task<IActionResult> GetPrecos(Guid id, [FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var precos = await db.Faixas.AsNoTracking().Where(f => f.PlanoSaudeId == id).ToListAsync();
        return Ok(precos);
    }

    [HttpGet("{id}/redes")]
    public async Task<IActionResult> GetRedes(Guid id, [FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var redes = await db.Redes.AsNoTracking().Where(r => r.PlanoSaudeId == id).ToListAsync();
        return Ok(redes);
    }
}
