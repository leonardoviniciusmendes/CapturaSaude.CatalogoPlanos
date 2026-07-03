namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes
{
    public sealed record PagedResult<T>(
        IReadOnlyList<T> Items,
        int Page,
        int PageSize,
        int Total);
}
