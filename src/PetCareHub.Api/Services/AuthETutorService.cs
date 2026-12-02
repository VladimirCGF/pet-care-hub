using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class AuthService(PetCareHubDbContext db, IPasswordHasher<Usuario> hasher, TokenService tokens)
{
    public async Task<LoginRespostaDto> LoginAsync(LoginDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

        if (usuario is null || !usuario.Ativo
            || hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, dto.Senha) == PasswordVerificationResult.Failed)
            throw new CredenciaisInvalidasException();

        var (token, expira) = tokens.Gerar(usuario);
        return new LoginRespostaDto(token, expira, new UsuarioResumoDto(usuario.Id, usuario.Nome, usuario.Email, usuario.Perfil));
    }
}

/// <summary>Login inválido → 401 (tratado no controller).</summary>
public class CredenciaisInvalidasException() : Exception("E-mail ou senha inválidos.");

public class TutorService(PetCareHubDbContext db, IPasswordHasher<Usuario> hasher, EnderecoService enderecos, UsuarioAtual atual)
{
    /// <summary>Usado tanto no autocadastro (visitante) quanto no cadastro de balcão (atendente/admin).</summary>
    public async Task<TutorDto> CriarAsync(CriarTutorDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new ConflitoException("Já existe um usuário com este e-mail.");
        if (await db.Tutores.AnyAsync(t => t.Cpf == dto.Cpf, ct))
            throw new ConflitoException("Já existe um tutor com este CPF.");

        var tutor = new Tutor(dto.Nome, email, "pendente", dto.Cpf, dto.Telefone);
        tutor.DefinirSenhaHash(hasher.HashPassword(tutor, dto.Senha));
        tutor.DefinirEndereco(await enderecos.MontarAsync(dto.Endereco, null, ct));

        db.Tutores.Add(tutor);
        await db.SaveChangesAsync(ct);
        return (await CarregarAsync(tutor.Id, ct)).ParaDto();
    }

    public async Task<IReadOnlyList<TutorDto>> ListarAsync(string? busca, CancellationToken ct)
    {
        var q = db.Tutores.AsNoTracking().Include(t => t.Endereco).ThenInclude(e => e!.CepConsulta).AsQueryable();
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var b = busca.Trim();
            q = q.Where(t => t.Nome.Contains(b) || t.Cpf.Contains(b) || t.Email.Contains(b));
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
