using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var total = await db.Importacoes.CountAsync();
        var pendentes = await db.Importacoes.CountAsync(i => i.Status == CapturaSaude.CatalogoPlanos.Dominio.StatusImportacao.Pendente);
        var processados = await db.Importacoes.CountAsync(i => i.Status == CapturaSaude.CatalogoPlanos.Dominio.StatusImportacao.Processado);
        return Ok(new { total, pendentes, processados });
    }
}
