using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes;
using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class RedesController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] RedeCredenciadaQuery query,
        [FromServices] RedeCredenciadaQueryService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ListarAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(
        Guid id,
        [FromServices] RedeCredenciadaQueryService service,
        CancellationToken cancellationToken)
    {
        var rede = await service.ObterAsync(id, cancellationToken);
        return rede == null ? NotFound() : Ok(rede);
    }

    [HttpPut("{id}/localizacao")]
    public async Task<IActionResult> AtualizarLocalizacao(
        Guid id,
        [FromBody] AtualizarRedeLocalizacaoRequest request,
        [FromServices] RedeCredenciadaLocalizacaoService service,
        CancellationToken cancellationToken)
    {
        var result = await service.AtualizarAsync(id, request, cancellationToken);
        if (result.Sucesso)
            return NoContent();

        return string.Equals(result.Erro, "Rede credenciada não encontrada.", StringComparison.Ordinal)
            ? NotFound(new { erro = result.Erro })
            : BadRequest(new { erro = result.Erro });
    }

    [HttpGet("{id}/historico")]
    public async Task<IActionResult> GetHistorico(
        Guid id,
        [FromServices] AppDbContext db,
        CancellationToken cancellationToken)
    {
        var existe = await db.Redes.AnyAsync(r => r.Id == id, cancellationToken);
        if (!existe)
            return NotFound();

        var historico = await db.RedeAlteracaoHistoricos
            .AsNoTracking()
            .Where(h => h.RedeCredenciadaId == id)
            .OrderByDescending(h => h.DataAlteracao)
            .Select(h => new RedeAlteracaoHistoricoResponse(
                h.Id,
                h.RedeCredenciadaId,
                h.Campo,
                h.ValorAnterior,
                h.ValorNovo,
                h.OrigemAlteracao,
                h.Usuario,
                h.Observacao,
                h.DataAlteracao))
            .ToListAsync(cancellationToken);

        return Ok(historico);
    }
}
