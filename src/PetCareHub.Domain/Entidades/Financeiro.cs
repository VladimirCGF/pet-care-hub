using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Domain.Entidades;

public class LancamentoFinanceiro
{
    private readonly List<ItemLancamento> _itens = [];
    private readonly List<Pagamento> _pagamentos = [];

    protected LancamentoFinanceiro() { }

    public int Id { get; private set; }
    public int AtendimentoId { get; private set; }
    public Atendimento Atendimento { get; private set; } = null!;
    public int TutorId { get; private set; }
    public Tutor Tutor { get; private set; } = null!;

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorTotal { get; private set; }

    public StatusLancamento Status { get; private set; }
    public DateTime CriadoEm { get; private set; }

    public IReadOnlyCollection<ItemLancamento> Itens => _itens;
    public IReadOnlyCollection<Pagamento> Pagamentos => _pagamentos;

    public decimal ValorPago => _pagamentos.Sum(p => p.Valor);
    public decimal SaldoDevedor => ValorTotal - ValorPago;

    /// <summary>RN12: um lançamento com os itens do atendimento, total = soma, status Pendente.</summary>
    internal static LancamentoFinanceiro GerarPara(Atendimento atendimento, DateTime agoraUtc)
    {
        var tutor = atendimento.Agendamento.Animal.Tutor;
        var lancamento = new LancamentoFinanceiro
        {
            Atendimento = atendimento,
            AtendimentoId = atendimento.Id,
            Tutor = tutor,
            TutorId = tutor.Id,
            Status = StatusLancamento.Pendente,
            CriadoEm = agoraUtc
        };

        foreach (var p in atendimento.Procedimentos)
            lancamento._itens.Add(new ItemLancamento(p.Procedimento.Nome, p.Quantidade, p.ValorCobrado, OrigemItem.Procedimento));

        foreach (var v in atendimento.Vacinas)
        {
            var descricao = v.EhReforco
                ? $"Vacina {v.Vacina.Nome} — reforço (lote {v.Lote})"
                : $"Vacina {v.Vacina.Nome} — dose {v.NumeroDose} (lote {v.Lote})";
            lancamento._itens.Add(new ItemLancamento(descricao, 1, v.ValorCobrado, OrigemItem.Vacina));
        }

        lancamento.ValorTotal = lancamento._itens.Sum(i => i.Subtotal);
        if (lancamento.ValorTotal == 0) lancamento.Status = StatusLancamento.Pago;
        return lancamento;
    }

    /// <summary>RN13: valor &gt; 0 e ≤ saldo devedor; Pendente → ParcialmentePago → Pago.</summary>
    public Pagamento RegistrarPagamento(decimal valor, FormaPagamento forma, DateTime agoraUtc)
    {
        if (Status == StatusLancamento.Pago)
            throw new RegraNegocioException("Este lançamento já está quitado.", "RN13");
        if (valor <= 0)
            throw new RegraNegocioException("O valor do pagamento deve ser maior que zero.", "RN13");
        if (valor > SaldoDevedor)
            throw new RegraNegocioException(
                $"O valor do pagamento (R$ {valor:N2}) é maior que o saldo devedor (R$ {SaldoDevedor:N2}).", "RN13");

        var pagamento = new Pagamento(this, valor, forma, agoraUtc);
        _pagamentos.Add(pagamento);
        Status = SaldoDevedor == 0 ? StatusLancamento.Pago : StatusLancamento.ParcialmentePago;
        return pagamento;
    }
}

public class ItemLancamento
{
    protected ItemLancamento() { }

    internal ItemLancamento(string descricao, int quantidade, decimal valorUnitario, OrigemItem origem)
    {
        Descricao = descricao.Length > 200 ? descricao[..200] : descricao;
        Quantidade = quantidade;
        ValorUnitario = valorUnitario;
        Origem = origem;
    }

    public int Id { get; private set; }
    public int LancamentoFinanceiroId { get; private set; }

    [Required, StringLength(200)]
    public string Descricao { get; private set; } = null!;

    [Range(1, 100)]
    public int Quantidade { get; private set; }

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorUnitario { get; private set; }

    public OrigemItem Origem { get; private set; }

    public decimal Subtotal => Quantidade * ValorUnitario;
}

public class Pagamento
{
    protected Pagamento() { }

    internal Pagamento(LancamentoFinanceiro lancamento, decimal valor, FormaPagamento forma, DateTime pagoEmUtc)
    {
        LancamentoFinanceiro = lancamento;
        LancamentoFinanceiroId = lancamento.Id;
        Valor = valor;
        Forma = forma;
        PagoEm = pagoEmUtc;
    }

    public int Id { get; private set; }
    public int LancamentoFinanceiroId { get; private set; }
    public LancamentoFinanceiro LancamentoFinanceiro { get; private set; } = null!;

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0.01", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Valor { get; private set; }

    public FormaPagamento Forma { get; private set; }
    public DateTime PagoEm { get; private set; }
}
