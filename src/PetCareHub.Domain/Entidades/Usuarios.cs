using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using PetCareHub.Domain.Validacao;

namespace PetCareHub.Domain.Entidades;

/// <summary>
/// Base da herança (TPT) e usuário do ASP.NET Core Identity. O administrador é um Usuario com Perfil = Administrador.
/// Id, Email, UserName, PasswordHash, SecurityStamp e lockout vêm de <see cref="IdentityUser{TKey}"/>.
/// Senha, e-mail e bloqueio só devem ser alterados pelo UserManager; as regras de domínio ficam nos métodos abaixo.
/// </summary>
public class Usuario : IdentityUser<int>
{
    protected Usuario() { }

    public Usuario(string nome, string email, Perfil perfil)
    {
        DefinirNome(nome);
        DefinirEmail(email);
        Perfil = perfil;
        Ativo = true;
    }

    [Required, StringLength(120)]
    public string Nome { get; private set; } = null!;

    [Required, EmailAddress, StringLength(150)]
    public override string? Email { get => base.Email; set => base.Email = value; }

    /// <summary>Perfil descritivo; a autorização usa a role de mesmo nome (AspNetRoles), atribuída na criação.</summary>
    public Perfil Perfil { get; private set; }

    public bool Ativo { get; private set; }

    public void DefinirNome(string nome)
    {
        if (string.IsNullOrWhiteSpace(nome)) throw new RegraNegocioException("Nome é obrigatório.");
        Nome = nome.Trim();
    }

    /// <summary>O e-mail é também o nome de login (UserName).</summary>
    public void DefinirEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) throw new RegraNegocioException("E-mail é obrigatório.");
        Email = email.Trim().ToLowerInvariant();
        UserName = Email;
    }

    /// <summary>RN15: usuários não são excluídos fisicamente.</summary>
    public void Inativar() => Ativo = false;

    public void Reativar() => Ativo = true;
}

public class Tutor : Usuario
{
    private readonly List<Animal> _animais = [];

    protected Tutor() { }

    public Tutor(string nome, string email, string cpf, string telefone)
        : base(nome, email, Perfil.Tutor)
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

    public Atendente(string nome, string email, string matricula)
        : base(nome, email, Perfil.Atendente)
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

    public Veterinario(string nome, string email, string crmv, string ufCrmv)
        : base(nome, email, Perfil.Veterinario)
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
