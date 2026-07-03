using CapturaSaude.CatalogoPlanos.Aplicacao.Jobs;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    [HttpPost("enriquecer-redes-cep")]
    public async Task<IActionResult> EnriquecerRedesCep(
        [FromServices] EnriquecerRedeCredenciadaJob job,
        CancellationToken cancellationToken)
    {
        var resultado = await job.ExecutarAsync(cancellationToken);
        return Ok(resultado);
    }
}
