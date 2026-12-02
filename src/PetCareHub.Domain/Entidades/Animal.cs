using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PetCareHub.Domain.Entidades;

public class Animal
{
    protected Animal() { }

    /// <param name="especieInformada">RN01: espécie escolhida no formulário; a raça deve pertencer a ela.</param>
    public Animal(Tutor tutor, Raca raca, int especieInformada, string nome, DateOnly? dataNascimento, decimal? pesoKg, DateOnly hoje)
    {
        Tutor = tutor;
        TutorId = tutor.Id;
        Atualizar(raca, especieInformada, nome, dataNascimento, pesoKg, hoje);
        Ativo = true;
    }

    public int Id { get; private set; }
    public int TutorId { get; private set; }
    public Tutor Tutor { get; private set; } = null!;
    public int RacaId { get; private set; }
    public Raca Raca { get; private set; } = null!;

    [Required, StringLength(80)]
    public string Nome { get; private set; } = null!;

    public DateOnly? DataNascimento { get; private set; }

    [Column(TypeName = "decimal(6,2)"), Range(typeof(decimal), "0.1", "200", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal? PesoKg { get; private set; }

    public bool Ativo { get; private set; }

    /// <summary>A espécie é derivada da raça (só RacaId é persistido).</summary>
    public int EspecieId => Raca.EspecieId;

    public void Atualizar(Raca raca, int especieInformada, string nome, DateOnly? dataNascimento, decimal? pesoKg, DateOnly hoje)
    {
        if (raca.EspecieId != especieInformada)
            throw new RegraNegocioException("A raça informada não pertence à espécie selecionada.", "RN01");
        if (dataNascimento is { } dn && dn > hoje)
            throw new RegraNegocioException("A data de nascimento não pode ser futura.", "RN01");
        if (string.IsNullOrWhiteSpace(nome))
            throw new RegraNegocioException("Nome do animal é obrigatório.");
        if (pesoKg is < 0.1m or > 200m)
            throw new RegraNegocioException("Peso deve estar entre 0,1 e 200 kg.");

        Raca = raca;
        RacaId = raca.Id;
        Nome = nome.Trim();
        DataNascimento = dataNascimento;
        PesoKg = pesoKg;
    }

    /// <summary>RN15: animal com histórico não é excluído fisicamente.</summary>
    public void Inativar() => Ativo = false;
}
