using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class AnimalService(PetCareHubDbContext db, UsuarioAtual atual, Relogio relogio)
{
    private IQueryable<Animal> Consulta() => db.Animais
        .Include(a => a.Tutor)
        .Include(a => a.Raca).ThenInclude(r => r.Especie);

    /// <summary>RN02: o tutor só enxerga os próprios animais.</summary>
    private IQueryable<Animal> Visiveis()
    {
        var q = Consulta();
        if (atual.EhTutor)
        {
            var id = atual.Id;
            q = q.Where(a => a.TutorId == id);
        }
        return q;
    }

    public async Task<IReadOnlyList<AnimalDto>> ListarAsync(int? tutorId, bool incluirInativos, CancellationToken ct)
    {
        var q = Visiveis().AsNoTracking();
        if (tutorId is { } t) q = q.Where(a => a.TutorId == t);
        if (!incluirInativos) q = q.Where(a => a.Ativo);
        var lista = await q.OrderBy(a => a.Nome).Take(500).ToListAsync(ct);
        return lista.Select(a => a.ParaDto()).ToList();
    }

    public async Task<Animal> CarregarVisivelAsync(int id, CancellationToken ct) =>
        await Visiveis().FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NaoEncontradoException("Animal não encontrado.", atual.EhTutor ? "RN02" : null);

    public async Task<AnimalDto> ObterAsync(int id, CancellationToken ct) => (await CarregarVisivelAsync(id, ct)).ParaDto();

    public async Task<AnimalDto> CriarAsync(SalvarAnimalDto dto, CancellationToken ct)
    {
        var tutorId = atual.EhTutor
            ? atual.Id
            : dto.TutorId ?? throw new EntradaInvalidaException("Informe o tutor do animal.");

        var tutor = await db.Tutores.FirstOrDefaultAsync(t => t.Id == tutorId, ct)
                    ?? throw new NaoEncontradoException("Tutor não encontrado.");
        if (!tutor.Ativo) throw new RegraNegocioException("O tutor está inativo.");

        var raca = await CarregarRacaAsync(dto.RacaId, ct);
        var animal = new Animal(tutor, raca, dto.EspecieId, dto.Nome, dto.DataNascimento, dto.PesoKg, relogio.Hoje);
        db.Animais.Add(animal);
        await db.SaveChangesAsync(ct);
        return (await CarregarVisivelAsync(animal.Id, ct)).ParaDto();
    }

    public async Task<AnimalDto> AtualizarAsync(int id, SalvarAnimalDto dto, CancellationToken ct)
    {
        var animal = await CarregarVisivelAsync(id, ct);
        var raca = await CarregarRacaAsync(dto.RacaId, ct);
        animal.Atualizar(raca, dto.EspecieId, dto.Nome, dto.DataNascimento, dto.PesoKg, relogio.Hoje);
        await db.SaveChangesAsync(ct);
        return animal.ParaDto();
    }

    /// <summary>RN15: DELETE inativa o registro.</summary>
    public async Task InativarAsync(int id, CancellationToken ct)
    {
        var animal = await CarregarVisivelAsync(id, ct);
        animal.Inativar();
        await db.SaveChangesAsync(ct);
    }

    private async Task<Raca> CarregarRacaAsync(int racaId, CancellationToken ct) =>
        await db.Racas.Include(r => r.Especie).FirstOrDefaultAsync(r => r.Id == racaId, ct)
        ?? throw new RegraNegocioException("Raça não encontrada.", "RN01");
}
