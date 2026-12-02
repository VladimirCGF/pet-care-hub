using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Infra;

/// <summary>Políticas de autorização por perfil.</summary>
public static class Politicas
{
    public const string Admin = "Admin";
    public const string Equipe = "Equipe";                 // Atendente, Administrador
    public const string Veterinario = "Veterinario";
    public const string Agendadores = "Agendadores";       // Tutor, Atendente, Administrador
    public const string LeituraFinanceira = "LeituraFinanceira"; // Tutor, Atendente, Administrador
    public const string LeituraClinica = "LeituraClinica"; // Veterinário, Atendente, Administrador

    public static void Registrar(Microsoft.AspNetCore.Authorization.AuthorizationOptions o)
    {
        o.AddPolicy(Admin, p => p.RequireRole(nameof(Perfil.Administrador)));
        o.AddPolicy(Equipe, p => p.RequireRole(nameof(Perfil.Atendente), nameof(Perfil.Administrador)));
        o.AddPolicy(Veterinario, p => p.RequireRole(nameof(Perfil.Veterinario)));
        o.AddPolicy(Agendadores, p => p.RequireRole(nameof(Perfil.Tutor), nameof(Perfil.Atendente), nameof(Perfil.Administrador)));
        o.AddPolicy(LeituraFinanceira, p => p.RequireRole(nameof(Perfil.Tutor), nameof(Perfil.Atendente), nameof(Perfil.Administrador)));
        o.AddPolicy(LeituraClinica, p => p.RequireRole(nameof(Perfil.Veterinario), nameof(Perfil.Atendente), nameof(Perfil.Administrador)));
    }
}

/// <summary>Dados do usuário autenticado, lidos das claims do JWT.</summary>
public class UsuarioAtual(IHttpContextAccessor accessor)
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User
        ?? throw new InvalidOperationException("Sem contexto HTTP.");

    public int Id => int.Parse(Principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new AcessoNegadoException("Usuário não autenticado."));

    public Perfil Perfil => Enum.Parse<Perfil>(Principal.FindFirstValue(ClaimTypes.Role)
        ?? throw new AcessoNegadoException("Usuário não autenticado."));

    public bool EhTutor => Perfil == Perfil.Tutor;
    public bool EhVeterinario => Perfil == Perfil.Veterinario;
    public bool EhEquipe => Perfil is Perfil.Atendente or Perfil.Administrador;
}

/// <summary>Emite o JWT da API. As roles vêm do ASP.NET Core Identity (AspNetUserRoles).</summary>
public class TokenService(IOptions<JwtOptions> opcoes, TimeProvider tempo, UserManager<Usuario> usuarios)
{
    public async Task<(string Token, DateTime ExpiraEm)> GerarAsync(Usuario usuario)
    {
        var o = opcoes.Value;
        var expira = tempo.GetUtcNow().UtcDateTime.AddMinutes(o.ExpiracaoMinutos);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(ClaimTypes.Name, usuario.Nome),
            new(ClaimTypes.Email, usuario.Email!)
        };
        claims.AddRange((await usuarios.GetRolesAsync(usuario)).Select(r => new Claim(ClaimTypes.Role, r)));
        var credenciais = new SigningCredentials(ChaveDe(o), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(o.Issuer, o.Audience, claims, expires: expira, signingCredentials: credenciais);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expira);
    }

    public static SymmetricSecurityKey ChaveDe(JwtOptions o)
    {
        if (string.IsNullOrWhiteSpace(o.Key) || o.Key.Length < 32)
            throw new InvalidOperationException(
                "Configure 'Jwt:Key' (mínimo 32 caracteres) via User Secrets ou variável de ambiente Jwt__Key. Veja o README.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key));
    }
}
