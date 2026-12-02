using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Domain.Entidades;

public class Atendimento
{
    private readonly List<AtendimentoProcedimento> _procedimentos = [];
    private readonly List<AplicacaoVacina> _vacinas = [];

    protected Atendimento() { }

    internal Atendimento(Agendamento agendamento, DateTime iniciadoEmUtc)
    {
        Agendamento = agendamento;
        AgendamentoId = agendamento.Id;
        IniciadoEm = iniciadoEmUtc;
        Status = StatusAtendimento.EmAtendimento;
    }

    public int Id { get; private set; }
    public int AgendamentoId { get; private set; }
    public Agendamento Agendamento { get; private set; } = null!;

    [StringLength(4000)]
    public string? Anamnese { get; private set; }

    [StringLength(4000)]
    public string? Diagnostico { get; private set; }

    public DateTime IniciadoEm { get; private set; }
    public DateTime? ConcluidoEm { get; private set; }
    public StatusAtendimento Status { get; private set; }

    public IReadOnlyCollection<AtendimentoProcedimento> Procedimentos => _procedimentos;
    public IReadOnlyCollection<AplicacaoVacina> Vacinas => _vacinas;
    public LancamentoFinanceiro? Lancamento { get; private set; }

    public void AtualizarRegistroClinico(string? anamnese, string? diagnostico)
    {
        GarantirEmAndamento();
        Anamnese = string.IsNullOrWhiteSpace(anamnese) ? null : anamnese.Trim();
        Diagnostico = string.IsNullOrWhiteSpace(diagnostico) ? null : diagnostico.Trim();
    }

    /// <summary>RN08: preço copiado do catálogo; repetir o procedimento soma à quantidade.</summary>
    public AtendimentoProcedimento AdicionarProcedimento(Procedimento procedimento, int quantidade)
    {
        GarantirEmAndamento();
        if (!procedimento.Ativo) throw new RegraNegocioException("O procedimento está inativo.", "RN08");
        if (quantidade is < 1 or > 100) throw new RegraNegocioException("Quantidade deve estar entre 1 e 100.", "RN08");

        var existente = _procedimentos.FirstOrDefault(p => p.ProcedimentoId == procedimento.Id);
        if (existente is not null)
        {
            existente.Incrementar(quantidade);
            return existente;
        }

        var item = new AtendimentoProcedimento(this, procedimento, quantidade);
        _procedimentos.Add(item);
        return item;
    }

    /// <summary>
    /// RN08/RN09/RN10. <paramref name="aplicacoesAnteriores"/> são as aplicações já registradas
    /// da mesma vacina para o animal (em qualquer atendimento).
    /// </summary>
    public AplicacaoVacina AplicarVacina(Vacina vacina, string lote, DateOnly dataAplicacao,
        IEnumerable<AplicacaoVacina> aplicacoesAnteriores)
    {
        GarantirEmAndamento();
        var animal = Agendamento.Animal;
        var aplicacao = AplicacaoVacina.Criar(this, animal, vacina, lote, dataAplicacao, aplicacoesAnteriores);
        _vacinas.Add(aplicacao);
        return aplicacao;
    }

    /// <summary>RN11 + RN12: conclui e gera um único lançamento financeiro.</summary>
    public LancamentoFinanceiro Concluir(DateTime agoraUtc)
    {
        if (Status == StatusAtendimento.Concluido || Lancamento is not null)
            throw new ConflitoException("Este atendimento já foi concluído; nenhum novo lançamento foi gerado.", "RN11");
        if (_procedimentos.Count == 0 && _vacinas.Count == 0)
            throw new RegraNegocioException("Registre ao menos um procedimento ou vacina antes de concluir.", "RN11");

        Agendamento.MarcarConcluido();
        Status = StatusAtendimento.Concluido;
        ConcluidoEm = agoraUtc;
        Lancamento = LancamentoFinanceiro.GerarPara(this, agoraUtc);
        return Lancamento;
    }

    private void GarantirEmAndamento()
    {
        if (Status != StatusAtendimento.EmAtendimento)
            throw new RegraNegocioException("Atendimento concluído não aceita alterações.", "RN08");
    }
}

/// <summary>N:N Atendimento ↔ Procedimento, com quantidade e valor cobrado (congelado).</summary>
public class AtendimentoProcedimento
{
    protected AtendimentoProcedimento() { }

    internal AtendimentoProcedimento(Atendimento atendimento, Procedimento procedimento, int quantidade)
    {
        Atendimento = atendimento;
        AtendimentoId = atendimento.Id;
        Procedimento = procedimento;
        ProcedimentoId = procedimento.Id;
        Quantidade = quantidade;
        ValorCobrado = procedimento.ValorPadrao;
    }

    public int AtendimentoId { get; private set; }
    public Atendimento Atendimento { get; private set; } = null!;
    public int ProcedimentoId { get; private set; }
    public Procedimento Procedimento { get; private set; } = null!;

    [Range(1, 100)]
    public int Quantidade { get; private set; }

    /// <summary>Valor unitário copiado do catálogo no momento do registro.</summary>
    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorCobrado { get; private set; }

    internal void Incrementar(int quantidade)
    {
        if (Quantidade + quantidade > 100) throw new RegraNegocioException("Quantidade máxima excedida.", "RN08");
        Quantidade += quantidade;
    }
}
