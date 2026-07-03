using System;
using System.Collections.Generic;

namespace CapturaSaude.CatalogoPlanos.Dominio
{
    public enum StatusImportacao { Pendente = 0, Processando = 1, Processado = 2, Erro = 3 }

    public enum TipoPlano { Individual = 0, Adesao = 1, Familiar = 2, Empresarial = 3, Pne = 4, NaoIdentificado = 99 }

    public enum TipoRede { Hospital = 0, Clinica = 1, Laboratorio = 2, Outros = 3 }

    public class ImportacaoSimulacao
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Url { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
        public StatusImportacao Status { get; set; } = StatusImportacao.Pendente;
        public string? MensagemErro { get; set; }

        public ICollection<LogImportacao> Logs { get; set; } = new List<LogImportacao>();
        public ICollection<Operadora> Operadoras { get; set; } = new List<Operadora>();
    }

    public class LogImportacao
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ImportacaoSimulacaoId { get; set; }
        public ImportacaoSimulacao? ImportacaoSimulacao { get; set; }
        public DateTime Data { get; set; } = DateTime.UtcNow;
        public string Mensagem { get; set; } = string.Empty;
    }

    public class Operadora
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ImportacaoSimulacaoId { get; set; }
        public ImportacaoSimulacao? ImportacaoSimulacao { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string? Modalidade { get; set; }
        public string? Corretor { get; set; }

        public ICollection<PlanoSaude> Planos { get; set; } = new List<PlanoSaude>();
        public Administradora? Administradora { get; set; }
        public Entidade? Entidade { get; set; }
        public Profissao? Profissao { get; set; }
    }
    public class Administradora
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;

    }
    public class Entidade
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;

    }
    public class Profissao
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Nome { get; set; } = string.Empty;

    }
    public class PlanoSaude
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OperadoraId { get; set; }
        public Operadora? Operadora { get; set; }
        public int? CodigoExterno { get; set; }
        public string Nome { get; set; } = string.Empty;
        public TipoPlano Tipo { get; set; } = TipoPlano.NaoIdentificado;

        public ICollection<PlanoTabela> Tabelas { get; set; } = new List<PlanoTabela>();
        public ICollection<FaixaPrecoPlano> Faixas { get; set; } = new List<FaixaPrecoPlano>();
        public ICollection<RedeCredenciada> Redes { get; set; } = new List<RedeCredenciada>();
        public ICollection<PlanoInformacao> Informacoes { get; set; } = new List<PlanoInformacao>();
    }

    public class PlanoTabela
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public int? CodigoExterno { get; set; }
        public string? Codigo { get; set; }
        public string? AcomodacaoNome { get; set; }
        public string? AcomodacaoSigla { get; set; }
        public string? FaixaSegurados { get; set; }
        public string? Descricao { get; set; }
        public DateTime? DataInicial { get; set; }
        public bool? IsAdesao { get; set; }
        public bool? IsPublicada { get; set; }

        public ICollection<FaixaPrecoPlano> Faixas { get; set; } = new List<FaixaPrecoPlano>();
    }

    public class FaixaPrecoPlano
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public Guid? PlanoTabelaId { get; set; }
        public PlanoTabela? PlanoTabela { get; set; }
        public string Faixa { get; set; } = string.Empty; // ex: 0-18, 19-23
        public int? Vidas { get; set; }
        public decimal Preco { get; set; }
    }

    public class RedeCredenciada
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public int? CodigoExterno { get; set; }
        public string Nome { get; set; } = string.Empty;
        public TipoRede Tipo { get; set; } = TipoRede.Outros;
        public string? Estado { get; set; }
        public string? Cidade { get; set; }
        public string? Bairro { get; set; }
        public string? Cep { get; set; }
        public string? Endereco { get; set; }
        public string? Zona { get; set; }
        public string? Telefone { get; set; }
        public string? Atendimento { get; set; }
        public decimal? Score { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? FonteGeocoding { get; set; }
        public decimal? ScoreGeocoding { get; set; }
        public bool GeocodingProcessado { get; set; }
        public string? GeocodingErro { get; set; }
        public bool RevisaoManual { get; set; }
        public DateTime? DataGeocoding { get; set; }

        public ICollection<RedeAlteracaoHistorico> HistoricoAlteracoes { get; set; } = new List<RedeAlteracaoHistorico>();
    }

    public class RedeAlteracaoHistorico
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid RedeCredenciadaId { get; set; }
        public RedeCredenciada? RedeCredenciada { get; set; }
        public string Campo { get; set; } = string.Empty;
        public string? ValorAnterior { get; set; }
        public string? ValorNovo { get; set; }
        public string OrigemAlteracao { get; set; } = string.Empty;
        public string? Usuario { get; set; }
        public string? Observacao { get; set; }
        public DateTime DataAlteracao { get; set; } = DateTime.UtcNow;
    }

    public class PlanoInformacao
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Conteudo { get; set; } = string.Empty;
        public int Ordem { get; set; }
    }
}
