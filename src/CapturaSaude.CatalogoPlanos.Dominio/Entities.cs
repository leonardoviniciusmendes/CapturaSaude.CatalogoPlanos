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
    }

    public class PlanoSaude
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OperadoraId { get; set; }
        public Operadora? Operadora { get; set; }
        public string Nome { get; set; } = string.Empty;
        public TipoPlano Tipo { get; set; } = TipoPlano.NaoIdentificado;

        public ICollection<FaixaPrecoPlano> Faixas { get; set; } = new List<FaixaPrecoPlano>();
        public ICollection<RedeCredenciada> Redes { get; set; } = new List<RedeCredenciada>();
    }

    public class FaixaPrecoPlano
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public string Faixa { get; set; } = string.Empty; // ex: 0-18, 19-23
        public decimal Preco { get; set; }
    }

    public class RedeCredenciada
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid PlanoSaudeId { get; set; }
        public PlanoSaude? PlanoSaude { get; set; }
        public string Nome { get; set; } = string.Empty;
        public TipoRede Tipo { get; set; } = TipoRede.Outros;
        public string? Estado { get; set; }
        public string? Cidade { get; set; }
        public string? Bairro { get; set; }
        public string? Cep { get; set; }
        public string? Zona { get; set; }
        public string? Atendimento { get; set; }
        public decimal? Score { get; set; }
    }
}
