using CapturaSaude.CatalogoPlanos.Aplicacao.Services;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class ImportacoesController : ControllerBase
{
    private readonly ImportService _service;

    public ImportacoesController(ImportService service) { _service = service; }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateImportRequest req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Url)) return BadRequest(new { error = "Campo 'url' é obrigatório" });
        var imp = await _service.CreateImportAsync(req.Url);
        return CreatedAtAction(nameof(GetById), new { id = imp.Id }, new { id = imp.Id });
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var list = await db.Importacoes.AsNoTracking().Select(i => new { i.Id, i.Url, i.CriadoEm, i.Status }).ToListAsync();
        return Ok(list);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id, [FromServices] CapturaSaude.CatalogoPlanos.Infra.Data.AppDbContext db)
    {
        var imp = await db.Importacoes.Include(i => i.Operadoras).ThenInclude(o => o.Planos).ThenInclude(p => p.Faixas)
            .Include(i => i.Operadoras).ThenInclude(o => o.Planos).ThenInclude(p => p.Tabelas)
            .Include(i => i.Operadoras).ThenInclude(o => o.Planos).ThenInclude(p => p.Redes)
            .Include(i => i.Operadoras).ThenInclude(o => o.Planos).ThenInclude(p => p.Informacoes)
            .FirstOrDefaultAsync(i => i.Id == id);
        if (imp == null) return NotFound();
        return Ok(imp);
    }
}

public record CreateImportRequest(string Url);
