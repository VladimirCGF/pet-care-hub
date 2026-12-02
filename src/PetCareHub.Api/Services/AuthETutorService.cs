using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class AuthService(UserManager<Usuario> usuarios, SignInManager<Usuario> signIn, TokenService tokens)
{
    public async Task<LoginRespostaDto> LoginAsync(LoginDto dto, CancellationToken ct)
    {
        var usuario = await usuarios.FindByEmailAsync(dto.Email.Trim());
        if (usuario is null || !usuario.Ativo) throw new CredenciaisInvalidasException();

        // Só valida a senha (não cria cookie): conta falhas, aplica lockout e refaz o hash se necessário.
        var resultado = await signIn.CheckPasswordSignInAsync(usuario, dto.Senha, lockoutOnFailure: true);
        if (resultado.IsLockedOut) throw new ContaBloqueadaException();
        if (!resultado.Succeeded) throw new CredenciaisInvalidasException();

        var (token, expira) = await tokens.GerarAsync(usuario);
        return new LoginRespostaDto(token, expira, new UsuarioResumoDto(usuario.Id, usuario.Nome, usuario.Email!, usuario.Perfil));
    }
}

/// <summary>Login inválido → 401 (tratado no controller).</summary>
public class CredenciaisInvalidasException() : Exception("E-mail ou senha inválidos.");

/// <summary>Conta bloqueada temporariamente após tentativas inválidas (lockout do Identity) → 423.</summary>
public class ContaBloqueadaException()
    : Exception("Conta bloqueada temporariamente por excesso de tentativas. Tente novamente em alguns minutos.");

public class TutorService(PetCareHubDbContext db, UsuarioService usuarios, EnderecoService enderecos, UsuarioAtual atual)
{
    /// <summary>Usado tanto no autocadastro (visitante) quanto no cadastro de balcão (atendente/admin).</summary>
    public async Task<TutorDto> CriarAsync(CriarTutorDto dto, CancellationToken ct)
    {
        // E-mail duplicado é verificado pelo Identity (RequireUniqueEmail) → 409.
        if (await db.Tutores.AnyAsync(t => t.Cpf == dto.Cpf, ct))
            throw new ConflitoException("Já existe um tutor com este CPF.");

        var tutor = new Tutor(dto.Nome, dto.Email, dto.Cpf, dto.Telefone);
        tutor.DefinirEndereco(await enderecos.MontarAsync(dto.Endereco, null, ct));

        await usuarios.CriarAsync(tutor, dto.Senha, ct); // tutor + endereço + role Tutor na mesma transação
        return (await CarregarAsync(tutor.Id, ct)).ParaDto();
    }

    public async Task<IReadOnlyList<TutorDto>> ListarAsync(string? busca, CancellationToken ct)
    {
        var q = db.Tutores.AsNoTracking().Include(t => t.Endereco).ThenInclude(e => e!.CepConsulta).AsQueryable();
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var b = busca.Trim();
            q = q.Where(t => t.Nome.Contains(b) || t.Cpf.Contains(b) || t.Email!.Contains(b));
        }
        var lista = await q.OrderBy(t => t.Nome).Take(200).ToListAsync(ct);
        return lista.Select(t => t.ParaDto()).ToList();
    }

    public async Task<TutorDto> ObterAsync(int id, CancellationToken ct)
    {
        GarantirAcesso(id);
        return (await CarregarAsync(id, ct)).ParaDto();
    }

    public async Task<TutorDto> AtualizarEnderecoAsync(int id, EnderecoDto dto, CancellationToken ct)
    {
        GarantirAcesso(id);
        var tutor = await db.Tutores.Include(t => t.Endereco).FirstOrDefaultAsync(t => t.Id == id, ct)
                    ?? throw new NaoEncontradoException("Tutor não encontrado.");
        var endereco = await enderecos.MontarAsync(dto, tutor.Endereco, ct);
        if (tutor.Endereco is null) tutor.DefinirEndereco(endereco);
        await db.SaveChangesAsync(ct);
        return (await CarregarAsync(id, ct)).ParaDto();
    }

    /// <summary>RN02: tutor só acessa o próprio cadastro (404 para os demais, sem revelar existência).</summary>
    private void GarantirAcesso(int tutorId)
    {
        if (atual.EhTutor && atual.Id != tutorId) throw new NaoEncontradoException("Tutor não encontrado.", "RN02");
    }

    private async Task<Tutor> CarregarAsync(int id, CancellationToken ct) =>
        await db.Tutores.AsNoTracking().Include(t => t.Endereco).ThenInclude(e => e!.CepConsulta)
            .FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new NaoEncontradoException("Tutor não encontrado.");
}
