using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Domain.Entidades;

public class Especie
{
    private readonly List<Raca> _racas = [];

    protected Especie() { }

    public Especie(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome da espécie é obrigatório.");
        Nome = nome.Trim();
    }

    public int Id { get; private set; }

    [Required, StringLength(60)]
    public string Nome { get; private set; } = null!;

    public IReadOnlyCollection<Raca> Racas => _racas;

    public Raca AdicionarRaca(string nome)
    {
        if (_racas.Any(r => r.Nome.Equals(nome.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ConflitoException($"A raça '{nome}' já existe nesta espécie.");
        var raca = new Raca(this, nome);
        _racas.Add(raca);
        return raca;
    }
}

public class Raca
{
    protected Raca() { }

    internal Raca(Especie especie, string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome da raça é obrigatório.");
        Especie = especie;
        EspecieId = especie.Id;
        Nome = nome.Trim();
    }

    public int Id { get; private set; }
    public int EspecieId { get; private set; }
    public Especie Especie { get; private set; } = null!;

    [Required, StringLength(80)]
    public string Nome { get; private set; } = null!;
}

public class Especialidade
{
    protected Especialidade() { }

    public Especialidade(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome da especialidade é obrigatório.");
        Nome = nome.Trim();
    }

    public int Id { get; private set; }

    [Required, StringLength(80)]
    public string Nome { get; private set; } = null!;
}

/// <summary>N:N Veterinario ↔ Especialidade.</summary>
public class VeterinarioEspecialidade
{
    protected VeterinarioEspecialidade() { }

    internal VeterinarioEspecialidade(Veterinario veterinario, Especialidade especialidade)
    {
        Veterinario = veterinario;
        Especialidade = especialidade;
        EspecialidadeId = especialidade.Id;
    }

    public int VeterinarioId { get; private set; }
    public Veterinario Veterinario { get; private set; } = null!;
    public int EspecialidadeId { get; private set; }
    public Especialidade Especialidade { get; private set; } = null!;
}

public class Procedimento
{
    protected Procedimento() { }

    public Procedimento(string nome, decimal valorPadrao)
    {
        Atualizar(nome, valorPadrao);
        Ativo = true;
    }

    public int Id { get; private set; }

    [Required, StringLength(100)]
    public string Nome { get; private set; } = null!;

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorPadrao { get; private set; }

    public bool Ativo { get; private set; }

    public void Atualizar(string nome, decimal valorPadrao)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome do procedimento é obrigatório.");
        if (valorPadrao is < 0 or > 100000) throw new RegraNegocioException("Valor deve estar entre 0 e 100.000.");
        Nome = nome.Trim();
        ValorPadrao = valorPadrao;
    }

    public void Inativar() => Ativo = false;
    public void Reativar() => Ativo = true;
}

public class Vacina
{
    protected Vacina() { }

    public Vacina(Especie especie, string nome, int totalDosesEsquema, int intervaloDosesDias, int? reforcoDias, decimal valorPadrao)
    {
        Especie = especie;
        EspecieId = especie.Id;
        Atualizar(nome, totalDosesEsquema, intervaloDosesDias, reforcoDias, valorPadrao);
        Ativo = true;
    }

    public int Id { get; private set; }
    public int EspecieId { get; private set; }
    public Especie Especie { get; private set; } = null!;

    [Required, StringLength(80)]
    public string Nome { get; private set; } = null!;

    [Range(1, 10)]
    public int TotalDosesEsquema { get; private set; }

    /// <summary>Intervalo mínimo (em dias) entre doses do esquema primário (RN09).</summary>
    [Range(0, 3650)]
    public int IntervaloDosesDias { get; private set; }

    /// <summary>Prazo (em dias) do reforço após a última dose; nulo = sem reforço.</summary>
    [Range(1, 3650)]
    public int? ReforcoDias { get; private set; }

    [Column(TypeName = "decimal(18,2)"), Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal ValorPadrao { get; private set; }

    public bool Ativo { get; private set; }

    public void Atualizar(string nome, int totalDosesEsquema, int intervaloDosesDias, int? reforcoDias, decimal valorPadrao)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome da vacina é obrigatório.");
        if (totalDosesEsquema < 1) throw new RegraNegocioException("O esquema deve ter ao menos 1 dose.");
        if (totalDosesEsquema > 1 && intervaloDosesDias < 1)
            throw new RegraNegocioException("Esquema com mais de uma dose exige intervalo entre doses.");
        if (reforcoDias is <= 0) throw new RegraNegocioException("Prazo de reforço deve ser positivo.");
        if (valorPadrao is < 0 or > 100000) throw new RegraNegocioException("Valor deve estar entre 0 e 100.000.");
        Nome = nome.Trim();
        TotalDosesEsquema = totalDosesEsquema;
        IntervaloDosesDias = intervaloDosesDias;
        ReforcoDias = reforcoDias;
        ValorPadrao = valorPadrao;
    }

    public void Inativar() => Ativo = false;
    public void Reativar() => Ativo = true;
}
