using System.ComponentModel.DataAnnotations;
using PetCareHub.Domain.Validacao;

namespace PetCareHub.Domain.Entidades;

/// <summary>Base da herança (TPT). O administrador é um Usuario com Perfil = Administrador.</summary>
public class Usuario
{
    protected Usuario() { }

    public Usuario(string nome, string email, string senhaHash, Perfil perfil)
    {
        DefinirNome(nome);
        DefinirEmail(email);
        DefinirSenhaHash(senhaHash);
        Perfil = perfil;
        Ativo = true;
    }

    public int Id { get; private set; }

    [Required, StringLength(120)]
    public string Nome { get; private set; } = null!;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; private set; } = null!;

    [Required, StringLength(200)]
    public string SenhaHash { get; private set; } = null!;

    public Perfil Perfil { get; private set; }

    public bool Ativo { get; private set; }

    public void DefinirNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome é obrigatório.");
        Nome = nome.Trim();
    }

    public void DefinirEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new RegraNegocioException("E-mail é obrigatório.");
        Email = email.Trim().ToLowerInvariant();
    }

    public void DefinirSenhaHash(string senhaHash)
    {
        if (string.IsNullOrWhiteSpace(senhaHash)) throw new RegraNegocioException("Senha é obrigatória.");
        SenhaHash = senhaHash;
    }

    /// <summary>RN15: usuários não são excluídos fisicamente.</summary>
    public void Inativar() => Ativo = false;

    public void Reativar() => Ativo = true;
}

public class Tutor : Usuario
{
    private readonly List<Animal> _animais = [];

    protected Tutor() { }

    public Tutor(string nome, string email, string senhaHash, string cpf, string telefone)
        : base(nome, email, senhaHash, Perfil.Tutor)
    {
        if (!CpfAttribute.CpfValido(cpf)) throw new RegraNegocioException("CPF inválido.");
        Cpf = cpf;
        AtualizarTelefone(telefone);
    }

    [Required, RegularExpression(@"^\d{11}$"), Cpf]
    public string Cpf { get; private set; } = null!;

    [Required, StringLength(20)]
    public string Telefone { get; private set; } = null!;

    public Endereco? Endereco { get; private set; }

    public IReadOnlyCollection<Animal> Animais => _animais;

    public void AtualizarTelefone(string telefone)
    {
        if (string.IsNullOrWhiteSpace(telefone)) throw new RegraNegocioException("Telefone é obrigatório.");
        Telefone = telefone.Trim();
    }

    public void DefinirEndereco(Endereco endereco) => Endereco = endereco;
}

public class Atendente : Usuario
{
    protected Atendente() { }

    public Atendente(string nome, string email, string senhaHash, string matricula)
        : base(nome, email, senhaHash, Perfil.Atendente)
    {
        if (string.IsNullOrWhiteSpace(matricula)) throw new RegraNegocioException("Matrícula é obrigatória.");
        Matricula = matricula.Trim();
    }

    [Required, StringLength(20)]
    public string Matricula { get; private set; } = null!;
}

public class Veterinario : Usuario
{
    private readonly List<VeterinarioEspecialidade> _especialidades = [];

    protected Veterinario() { }

    public Veterinario(string nome, string email, string senhaHash, string crmv, string ufCrmv)
        : base(nome, email, senhaHash, Perfil.Veterinario)
    {
        if (string.IsNullOrWhiteSpace(crmv)) throw new RegraNegocioException("CRMV é obrigatório.");
        if (ufCrmv is null || ufCrmv.Trim().Length != 2) throw new RegraNegocioException("UF do CRMV deve ter 2 letras.");
        Crmv = crmv.Trim();
        UfCrmv = ufCrmv.Trim().ToUpperInvariant();
    }

    [Required, StringLength(20)]
    public string Crmv { get; private set; } = null!;

    [Required, StringLength(2, MinimumLength = 2)]
    public string UfCrmv { get; private set; } = null!;

    public IReadOnlyCollection<VeterinarioEspecialidade> Especialidades => _especialidades;

    public void AdicionarEspecialidade(Especialidade especialidade)
    {
        if (_especialidades.Any(e => e.EspecialidadeId == especialidade.Id && especialidade.Id != 0)) return;
        _especialidades.Add(new VeterinarioEspecialidade(this, especialidade));
    }
}
