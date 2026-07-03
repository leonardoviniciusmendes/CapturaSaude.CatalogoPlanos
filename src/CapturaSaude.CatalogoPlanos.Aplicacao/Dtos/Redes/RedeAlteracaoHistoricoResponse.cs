namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes
{
    public sealed record RedeAlteracaoHistoricoResponse(
        Guid Id,
        Guid RedeCredenciadaId,
        string Campo,
        string? ValorAnterior,
        string? ValorNovo,
        string OrigemAlteracao,
        string? Usuario,
        string? Observacao,
        DateTime DataAlteracao);
}
