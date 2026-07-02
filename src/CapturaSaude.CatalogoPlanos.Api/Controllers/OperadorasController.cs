using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class OperadorasController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var list = await db.Operadoras.AsNoTracking().ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, [FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var op = await db.Operadoras.Include(o => o.Planos).ThenInclude(p => p.Faixas).FirstOrDefaultAsync(o => o.Id == id);
        if (op == null) return NotFound();
        return Ok(op);
    }
}
