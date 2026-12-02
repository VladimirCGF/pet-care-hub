using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

/// <summary>Catálogos públicos e gestão administrativa (catálogos e usuários).</summary>
public class CatalogoService(PetCareHubDbContext db, IPasswordHasher<Usuario> hasher, UsuarioAtual atual)
{
    // ---------- Leitura pública ----------

    public async Task<IReadOnlyList<EspecieDto>> EspeciesAsync(CancellationToken ct) =>
        (await db.Especies.AsNoTracking().Include(e => e.Racas).OrderBy(e => e.Nome).ToListAsync(ct))
        .Select(e => new EspecieDto(e.Id, e.Nome, e.Racas.OrderBy(r => r.Nome).Select(r => new RacaDto(r.Id, r.Nome)).ToList()))
        .ToList();

    public async Task<IReadOnlyList<VacinaDto>> VacinasAsync(bool incluirInativas, CancellationToken ct) =>
        (await db.Vacinas.AsNoTracking().Include(v => v.Especie)
            .Where(v => incluirInativas || v.Ativo).OrderBy(v => v.Nome).ToListAsync(ct))
        .Select(v => v.ParaDto()).ToList();

    public async Task<IReadOnlyList<ProcedimentoDto>> ProcedimentosAsync(bool incluirInativos, CancellationToken ct) =>
        (await db.Procedimentos.AsNoTracking().Where(p => incluirInativos || p.Ativo).OrderBy(p => p.Nome).ToListAsync(ct))
        .Select(p => p.ParaDto()).ToList();

    public async Task<IReadOnlyList<VeterinarioPublicoDto>> VeterinariosAsync(CancellationToken ct) =>
        (await db.Veterinarios.AsNoTracking().Where(v => v.Ativo)
            .Include(v => v.Especialidades).ThenInclude(e => e.Especialidade)
            .OrderBy(v => v.Nome).ToListAsync(ct))
        .Select(v => new VeterinarioPublicoDto(v.Id, v.Nome, v.Crmv, v.UfCrmv,
            v.Especialidades.Select(e => e.Especialidade.Nome).OrderBy(n => n).ToList()))
        .ToList();

    public async Task<IReadOnlyList<NomeIdDto>> EspecialidadesAsync(CancellationToken ct) =>
        await db.Especialidades.AsNoTracking().OrderBy(e => e.Nome).Select(e => new NomeIdDto(e.Id, e.Nome)).ToListAsync(ct);

    // ---------- Procedimentos ----------

    public async Task<ProcedimentoDto> CriarProcedimentoAsync(SalvarProcedimentoDto dto, CancellationToken ct)
    {
        var p = new Procedimento(dto.Nome, dto.ValorPadrao);
        db.Procedimentos.Add(p);
        await db.SaveChangesAsync(ct);
        return p.ParaDto();
    }

    public async Task<ProcedimentoDto> AtualizarProcedimentoAsync(int id, SalvarProcedimentoDto dto, CancellationToken ct)
    {
        var p = await db.Procedimentos.FindAsync([id], ct) ?? throw new NaoEncontradoException("Procedimento não encontrado.");
        p.Atualizar(dto.Nome, dto.ValorPadrao);
        await db.SaveChangesAsync(ct);
        return p.ParaDto();
    }

    public async Task DefinirProcedimentoAtivoAsync(int id, bool ativo, CancellationToken ct)
    {
        var p = await db.Procedimentos.FindAsync([id], ct) ?? throw new NaoEncontradoException("Procedimento não encontrado.");
        if (ativo) p.Reativar(); else p.Inativar();
        await db.SaveChangesAsync(ct);
    }

    // ---------- Vacinas ----------

    public async Task<VacinaDto> CriarVacinaAsync(SalvarVacinaDto dto, CancellationToken ct)
    {
        var especie = await db.Especies.FindAsync([dto.EspecieId], ct) ?? throw new NaoEncontradoException("Espécie não encontrada.");
        var v = new Vacina(especie, dto.Nome, dto.TotalDosesEsquema, dto.IntervaloDosesDias, dto.ReforcoDias, dto.ValorPadrao);
        db.Vacinas.Add(v);
        await db.SaveChangesAsync(ct);
        return v.ParaDto();
    }

    public async Task<VacinaDto> AtualizarVacinaAsync(int id, SalvarVacinaDto dto, CancellationToken ct)
    {
        var v = await db.Vacinas.Include(x => x.Especie).FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NaoEncontradoException("Vacina não encontrada.");
        if (v.EspecieId != dto.EspecieId)
            throw new RegraNegocioException("A espécie-alvo de uma vacina não pode ser alterada; cadastre outra vacina.");
        v.Atualizar(dto.Nome, dto.TotalDosesEsquema, dto.IntervaloDosesDias, dto.ReforcoDias, dto.ValorPadrao);
        await db.SaveChangesAsync(ct);
        return v.ParaDto();
    }

    public async Task DefinirVacinaAtivaAsync(int id, bool ativo, CancellationToken ct)
    {
        var v = await db.Vacinas.FindAsync([id], ct) ?? throw new NaoEncontradoException("Vacina não encontrada.");
        if (ativo) v.Reativar(); else v.Inativar();
        await db.SaveChangesAsync(ct);
    }

    // ---------- Espécies, raças e especialidades ----------

    public async Task<EspecieDto> CriarEspecieAsync(NomeDto dto, CancellationToken ct)
    {
        var e = new Especie(dto.Nome);
        db.Especies.Add(e);
        await db.SaveChangesAsync(ct);
        return new EspecieDto(e.Id, e.Nome, []);
    }

    public async Task<RacaDto> CriarRacaAsync(int especieId, NomeDto dto, CancellationToken ct)
    {
        var e = await db.Especies.Include(x => x.Racas).FirstOrDefaultAsync(x => x.Id == especieId, ct)
                ?? throw new NaoEncontradoException("Espécie não encontrada.");
        var r = e.AdicionarRaca(dto.Nome);
        await db.SaveChangesAsync(ct);
        return new RacaDto(r.Id, r.Nome);
    }

    public async Task<NomeIdDto> CriarEspecialidadeAsync(NomeDto dto, CancellationToken ct)
    {
        var e = new Especialidade(dto.Nome);
        db.Especialidades.Add(e);
        await db.SaveChangesAsync(ct);
        return new NomeIdDto(e.Id, e.Nome);
    }

    // ---------- Usuários ----------

    public async Task<IReadOnlyList<UsuarioDto>> UsuariosAsync(CancellationToken ct)
    {
        var lista = await db.Usuarios.AsNoTracking().OrderBy(u => u.Perfil).ThenBy(u => u.Nome).ToListAsync(ct);
        return lista.Select(ParaDto).ToList();
    }

    public async Task<UsuarioDto> CriarUsuarioAsync(CriarUsuarioDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await db.Usuarios.AnyAsync(u => u.Email == email, ct))
            throw new ConflitoException("Já existe um usuário com este e-mail.");

        Usuario usuario = dto.Perfil switch
        {
            Perfil.Atendente => new Atendente(dto.Nome, email, "pendente",
                dto.Matricula ?? throw new EntradaInvalidaException("Matrícula é obrigatória para atendentes.")),
            Perfil.Veterinario => new Veterinario(dto.Nome, email, "pendente",
                dto.Crmv ?? throw new EntradaInvalidaException("CRMV é obrigatório para veterinários."),
                dto.UfCrmv ?? throw new EntradaInvalidaException("UF do CRMV é obrigatória.")),
            Perfil.Administrador => new Usuario(dto.Nome, email, "pendente", Perfil.Administrador),
            _ => throw new EntradaInvalidaException("Tutores são cadastrados em /api/tutores.")
        };
        usuario.DefinirSenhaHash(hasher.HashPassword(usuario, dto.Senha));

        if (usuario is Veterinario vet && dto.EspecialidadeIds.Count > 0)
        {
            var especialidades = await db.Especialidades.Where(e => dto.EspecialidadeIds.Contains(e.Id)).ToListAsync(ct);
            foreach (var e in especialidades) vet.AdicionarEspecialidade(e);
        }

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
        return ParaDto(usuario);
    }

    /// <summary>RN15: usuários são inativados, não excluídos.</summary>
    public async Task DefinirUsuarioAtivoAsync(int id, bool ativo, CancellationToken ct)
    {
        if (id == atual.Id && !ativo) throw new RegraNegocioException("Você não pode inativar o próprio usuário.");
        var u = await db.Usuarios.FindAsync([id], ct) ?? throw new NaoEncontradoException("Usuário não encontrado.");
        if (ativo) u.Reativar(); else u.Inativar();
        await db.SaveChangesAsync(ct);
    }

    private static UsuarioDto ParaDto(Usuario u) => new(u.Id, u.Nome, u.Email, u.Perfil, u.Ativo, u switch
    {
        Tutor t => $"CPF {t.Cpf}",
        Atendente a => $"Matrícula {a.Matricula}",
        Veterinario v => $"CRMV {v.Crmv}-{v.UfCrmv}",
        _ => null
    });
}

public record NomeIdDto(int Id, string Nome);
