using Microsoft.AspNetCore.Identity;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

/// <summary>
/// Ponto único de criação e ativação de usuários pelo ASP.NET Core Identity.
/// Garante o invariante "role == Perfil": o usuário e a sua role são gravados na mesma transação.
/// </summary>
public class UsuarioService(PetCareHubDbContext db, UserManager<Usuario> usuarios)
{
    public async Task CriarAsync(Usuario usuario, string senha, CancellationToken ct)
    {
        // O UserStore chama SaveChanges a cada operação; sem a transação, uma falha em AddToRole
        // deixaria um usuário sem role (login funcionaria, mas toda rota protegida daria 403).
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        Verificar(await usuarios.CreateAsync(usuario, senha));
        Verificar(await usuarios.AddToRoleAsync(usuario, usuario.Perfil.ToString()));
        await tx.CommitAsync(ct);
    }

    /// <summary>RN15: inativa/reativa e troca o SecurityStamp (marca credenciais anteriores como obsoletas).</summary>
    public async Task DefinirAtivoAsync(Usuario usuario, bool ativo)
    {
        if (ativo) usuario.Reativar(); else usuario.Inativar();
        Verificar(await usuarios.UpdateSecurityStampAsync(usuario));
    }

    /// <summary>Converte falhas do Identity nas exceções de domínio já mapeadas para ProblemDetails.</summary>
    private static void Verificar(IdentityResult resultado)
    {
        if (resultado.Succeeded) return;

        if (resultado.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                                         or nameof(IdentityErrorDescriber.DuplicateUserName)))
            throw new ConflitoException("Já existe um usuário com este e-mail.");

        throw new EntradaInvalidaException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
    }
}

/// <summary>Mensagens do Identity em português para os erros que a API pode devolver.</summary>
public class IdentityErrosPtBr : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string? email) =>
        new() { Code = nameof(DuplicateEmail), Description = $"O e-mail '{email}' já está em uso." };

    public override IdentityError DuplicateUserName(string? userName) =>
        new() { Code = nameof(DuplicateUserName), Description = $"O login '{userName}' já está em uso." };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = $"O e-mail '{email}' é inválido." };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = $"O login '{userName}' contém caracteres inválidos." };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"A senha deve ter pelo menos {length} caracteres." };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "A senha deve conter ao menos um número." };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "A senha deve conter ao menos uma letra minúscula." };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "A senha deve conter ao menos uma letra maiúscula." };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "A senha deve conter ao menos um símbolo." };

    public override IdentityError ConcurrencyFailure() =>
        new() { Code = nameof(ConcurrencyFailure), Description = "O usuário foi alterado por outra operação. Recarregue e tente novamente." };
}
