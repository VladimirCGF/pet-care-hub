using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class HistoricoService(PetCareHubDbContext db, UsuarioAtual atual, Relogio relogio, AnimalService animais)
{
    public async Task<HistoricoAnimalDto> HistoricoAsync(int animalId, CancellationToken ct)
    {
        var animal = await animais.CarregarVisivelAsync(animalId, ct); // RN02
        var incluirFinanceiro = !atual.EhVeterinario;

        var agendamentos = await db.Agendamentos.AsNoTracking()
            .Where(a => a.AnimalId == animalId)
            .Include(a => a.Veterinario)
            .Include(a => a.Atendimento).ThenInclude(at => at!.Procedimentos).ThenInclude(p => p.Procedimento)
            .Include(a => a.Atendimento).ThenInclude(at => at!.Vacinas).ThenInclude(v => v.Vacina)
            .Include(a => a.Atendimento).ThenInclude(at => at!.Lancamento).ThenInclude(l => l!.Pagamentos)
            .OrderByDescending(a => a.DataHora)
            .AsSplitQuery()
            .ToListAsync(ct);

        var linha = agendamentos.Select(a => new HistoricoItemDto(
            a.Id, a.DataHora, a.Status, a.Motivo, a.Veterinario.Nome, a.Atendimento?.Id,
            a.Atendimento?.Anamnese, a.Atendimento?.Diagnostico, a.Atendimento?.ConcluidoEm,
            a.Atendimento?.Procedimentos.Select(p => p.ParaDto()).ToList() ?? [],
            a.Atendimento?.Vacinas.Select(v => v.ParaDto()).ToList() ?? [],
            incluirFinanceiro ? a.Atendimento?.Lancamento?.ParaResumo() : null)).ToList();

        var vacinas = await AplicacoesAsync(animalId, ct);
        return new HistoricoAnimalDto(animal.ParaDto(), linha,
            vacinas.Select(v => v.ParaDto()).ToList(), ProximasDoses(vacinas));
    }

    public async Task<IReadOnlyList<ProximaDoseDto>> ProximasDosesAsync(int animalId, CancellationToken ct)
    {
        await animais.CarregarVisivelAsync(animalId, ct); // RN02
        return ProximasDoses(await AplicacoesAsync(animalId, ct));
    }

    private Task<List<AplicacaoVacina>> AplicacoesAsync(int animalId, CancellationToken ct) =>
        db.AplicacoesVacina.AsNoTracking().Include(v => v.Vacina)
            .Where(v => v.AnimalId == animalId)
            .OrderBy(v => v.DataAplicacao).ThenBy(v => v.NumeroDose)
            .ToListAsync(ct);

    /// <summary>RN10: para cada vacina, a próxima dose é a da aplicação mais recente.</summary>
    private IReadOnlyList<ProximaDoseDto> ProximasDoses(IEnumerable<AplicacaoVacina> aplicacoes)
    {
        var hoje = relogio.Hoje;
        return aplicacoes
            .GroupBy(a => a.VacinaId)
            .Select(g => g.OrderByDescending(a => a.NumeroDose).First())
            .Where(a => a.ProximaDoseEm is not null)
            .Select(a => new ProximaDoseDto(a.VacinaId, a.Vacina.Nome, a.NumeroDose, a.EhReforco, a.DataAplicacao,
                a.ProximaDoseEm!.Value, a.ProximaDoseEm < hoje))
            .OrderBy(p => p.ProximaDoseEm)
            .ToList();
    }
}

public class FinanceiroService(PetCareHubDbContext db, UsuarioAtual atual, Relogio relogio)
{
    private IQueryable<LancamentoFinanceiro> Visiveis()
    {
        IQueryable<LancamentoFinanceiro> q = db.LancamentosFinanceiros
            .Include(l => l.Tutor)
            .Include(l => l.Atendimento).ThenInclude(a => a.Agendamento).ThenInclude(ag => ag.Animal)
            .Include(l => l.Itens)
            .Include(l => l.Pagamentos)
            .AsSplitQuery();
        if (atual.EhTutor)
        {
            var id = atual.Id;
            q = q.Where(l => l.TutorId == id); // RN02
        }
        return q;
    }

    public async Task<IReadOnlyList<LancamentoDto>> ListarAsync(int? tutorId, StatusLancamento? status, CancellationToken ct)
    {
        var q = Visiveis().AsNoTracking();
        if (tutorId is { } t) q = q.Where(l => l.TutorId == t);
        if (status is { } s) q = q.Where(l => l.Status == s);
        var lista = await q.OrderByDescending(l => l.CriadoEm).Take(200).ToListAsync(ct);
        return lista.Select(l => l.ParaDto()).ToList();
    }

    public async Task<LancamentoDto> ObterAsync(int id, CancellationToken ct) => (await CarregarAsync(id, ct)).ParaDto();

    /// <summary>RN13. O rowversion do lançamento impede dois pagamentos simultâneos de ultrapassarem o saldo.</summary>
    public async Task<LancamentoDto> RegistrarPagamentoAsync(int id, RegistrarPagamentoDto dto, CancellationToken ct)
    {
        var lancamento = await CarregarAsync(id, ct);
        lancamento.RegistrarPagamento(dto.Valor, dto.Forma, relogio.AgoraUtc);
        db.Entry(lancamento).Property(l => l.Status).IsModified = true;
        await db.SaveChangesAsync(ct);
        return lancamento.ParaDto();
    }

    private async Task<LancamentoFinanceiro> CarregarAsync(int id, CancellationToken ct) =>
        await Visiveis().FirstOrDefaultAsync(l => l.Id == id, ct)
        ?? throw new NaoEncontradoException("Lançamento não encontrado.", atual.EhTutor ? "RN02" : null);
}
