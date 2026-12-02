using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Domain.Entidades;

/// <summary>Animal ↔ Vacina aplicada em um atendimento (lote, dose, reforço, próxima dose).</summary>
public class AplicacaoVacina
{
    protected AplicacaoVacina() { }

    public int Id { get; private set; }
    public int AtendimentoId { get; private set; }
    public Atendimento Atendimento { get; private set; } = null!;
    public int VacinaId { get; private set; }
    public Vacina Vacina { get; private set; } = null!;

    /// <summary>Redundante (também via Atendimento → Agendamento → Animal); preenchido pelo domínio, nunca pelo cliente.</summary>
    public int AnimalId { get; private set; }
    public Animal Animal { get; private set; } = null!;

    [Range(1, 100)]
    public int NumeroDose { get; private set; }

    public bool EhReforco { get; private set; }

    [Required, StringLength(40)]
    public string Lote { get; private set; } = null!;

    public DateOnly DataAplicacao { get; private set; }
    public DateOnly? ProximaDoseEm { get; private set; }

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorCobrado { get; private set; }

    /// <summary>RN09: espécie-alvo, sequência de doses, intervalo mínimo e reforço.</summary>
    internal static AplicacaoVacina Criar(Atendimento atendimento, Animal animal, Vacina vacina, string lote,
        DateOnly dataAplicacao, IEnumerable<AplicacaoVacina> aplicacoesAnteriores)
    {
        if (!vacina.Ativo) throw new RegraNegocioException("A vacina está inativa.", "RN09");
        if (string.IsNullOrWhiteSpace(lote)) throw new RegraNegocioException("O lote é obrigatório.", "RN09");
        if (animal.EspecieId != vacina.EspecieId)
            throw new RegraNegocioException(
                $"A vacina {vacina.Nome} não é indicada para a espécie do animal.", "RN09");

        var ultima = aplicacoesAnteriores
            .Where(a => a.VacinaId == vacina.Id && a.AnimalId == animal.Id)
            .OrderByDescending(a => a.NumeroDose)
            .FirstOrDefault();

        int numeroDose;
        bool ehReforco;

        if (ultima is null)
        {
            numeroDose = 1;
            ehReforco = false;
        }
        else if (dataAplicacao < ultima.DataAplicacao)
        {
            throw new RegraNegocioException("A data de aplicação é anterior à última dose registrada.", "RN09");
        }
        else if (ultima.NumeroDose < vacina.TotalDosesEsquema)
        {
            var minima = ultima.DataAplicacao.AddDays(vacina.IntervaloDosesDias);
            if (dataAplicacao < minima)
                throw new RegraNegocioException(
                    $"A dose {ultima.NumeroDose + 1} só pode ser aplicada a partir de {minima:dd/MM/yyyy} " +
                    $"(intervalo mínimo de {vacina.IntervaloDosesDias} dias).", "RN09");
            numeroDose = ultima.NumeroDose + 1;
            ehReforco = false;
        }
        else
        {
            if (vacina.ReforcoDias is not { } reforco)
                throw new RegraNegocioException(
                    $"O esquema da vacina {vacina.Nome} já foi concluído e ela não tem reforço.", "RN09");
            var minima = ultima.DataAplicacao.AddDays(reforco);
            if (dataAplicacao < minima)
                throw new RegraNegocioException(
                    $"O reforço só pode ser aplicado a partir de {minima:dd/MM/yyyy}.", "RN09");
            numeroDose = ultima.NumeroDose + 1;
            ehReforco = true;
        }

        var aplicacao = new AplicacaoVacina
        {
            Atendimento = atendimento,
            AtendimentoId = atendimento.Id,
            Vacina = vacina,
            VacinaId = vacina.Id,
            Animal = animal,
            AnimalId = animal.Id,
            NumeroDose = numeroDose,
            EhReforco = ehReforco,
            Lote = lote.Trim(),
            DataAplicacao = dataAplicacao,
            ValorCobrado = vacina.ValorPadrao // RN08: preço congelado
        };
        aplicacao.ProximaDoseEm = aplicacao.CalcularProximaDose();
        return aplicacao;
    }

    /// <summary>
    /// RN10: dentro do esquema primário → + intervalo; na última dose do esquema ou em reforço → + prazo
    /// de reforço (se houver); senão não há próxima dose.
    /// </summary>
    public DateOnly? CalcularProximaDose()
    {
        if (!EhReforco && NumeroDose < Vacina.TotalDosesEsquema)
            return DataAplicacao.AddDays(Vacina.IntervaloDosesDias);
        return Vacina.ReforcoDias is { } reforco ? DataAplicacao.AddDays(reforco) : null;
    }
}
