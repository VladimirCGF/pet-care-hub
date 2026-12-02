using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class AtendimentoService(PetCareHubDbContext db, UsuarioAtual atual, Relogio relogio)
{
    private IQueryable<Atendimento> Consulta() => db.Atendimentos
        .Include(a => a.Agendamento).ThenInclude(ag => ag.Animal).ThenInclude(an => an.Tutor)
        .Include(a => a.Agendamento).ThenInclude(ag => ag.Animal).ThenInclude(an => an.Raca).ThenInclude(r => r.Especie)
        .Include(a => a.Agendamento).ThenInclude(ag => ag.Veterinario)
        .Include(a => a.Procedimentos).ThenInclude(p => p.Procedimento)
        .Include(a => a.Vacinas).ThenInclude(v => v.Vacina)
        .Include(a => a.Lancamento).ThenInclude(l => l!.Pagamentos)
        .AsSplitQuery();

    public async Task<AtendimentoDto> ObterAsync(int id, CancellationToken ct)
    {
        var at = await CarregarAsync(id, ct);
        return at.ParaDto(incluirFinanceiro: !atual.EhVeterinario);
    }

    public async Task<AtendimentoDto> AtualizarRegistroAsync(int id, RegistroClinicoDto dto, CancellationToken ct)
    {
        var at = await CarregarDoVeterinarioAsync(id, ct);
        at.AtualizarRegistroClinico(dto.Anamnese, dto.Diagnostico);
        await db.SaveChangesAsync(ct);
        return at.ParaDto(false);
    }

    /// <summary>RN08.</summary>
    public async Task<AtendimentoDto> AdicionarProcedimentoAsync(int id, AdicionarProcedimentoDto dto, CancellationToken ct)
    {
        var at = await CarregarDoVeterinarioAsync(id, ct);
        var procedimento = await db.Procedimentos.FirstOrDefaultAsync(p => p.Id == dto.ProcedimentoId, ct)
                           ?? throw new NaoEncontradoException("Procedimento não encontrado.");
        at.AdicionarProcedimento(procedimento, dto.Quantidade);
        TocarVersao(at);
        await db.SaveChangesAsync(ct);
        return at.ParaDto(false);
    }

    /// <summary>RN08, RN09, RN10.</summary>
    public async Task<AplicacaoVacinaDto> AplicarVacinaAsync(int id, AplicarVacinaDto dto, CancellationToken ct)
    {
        var at = await CarregarDoVeterinarioAsync(id, ct);
        var vacina = await db.Vacinas.FirstOrDefaultAsync(v => v.Id == dto.VacinaId, ct)
                     ?? throw new NaoEncontradoException("Vacina não encontrada.");

        var data = dto.DataAplicacao ?? relogio.Hoje;
        if (data > relogio.Hoje) throw new RegraNegocioException("A data de aplicação não pode ser futura.", "RN09");

        var animalId = at.Agendamento.AnimalId; // nunca vem do cliente
        var anteriores = await db.AplicacoesVacina.Include(a => a.Vacina)
            .Where(a => a.AnimalId == animalId && a.VacinaId == vacina.Id)
            .ToListAsync(ct);

        var aplicacao = at.AplicarVacina(vacina, dto.Lote, data, anteriores);
        TocarVersao(at);
        await db.SaveChangesAsync(ct);
        return aplicacao.ParaDto();
    }

    /// <summary>
    /// Operação principal de regra (RN11 + RN12): conclui o atendimento e gera um único lançamento,
    /// tudo na mesma transação. A segunda tentativa é rejeitada (409) sem novo lançamento.
    /// </summary>
    public async Task<AtendimentoDto> ConcluirAsync(int id, CancellationToken ct)
    {
        var estrategia = db.Database.CreateExecutionStrategy();
        return await estrategia.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var at = await CarregarDoVeterinarioAsync(id, ct);
            at.Concluir(relogio.AgoraUtc);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return at.ParaDto(incluirFinanceiro: true); // devolve o lançamento gerado (RN12)
        });
    }

    private async Task<Atendimento> CarregarAsync(int id, CancellationToken ct) =>
        await Consulta().FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NaoEncontradoException("Atendimento não encontrado.");

    /// <summary>Apenas o veterinário responsável altera o atendimento (RN07).</summary>
    private async Task<Atendimento> CarregarDoVeterinarioAsync(int id, CancellationToken ct)
    {
        var at = await CarregarAsync(id, ct);
        if (at.Agendamento.VeterinarioId != atual.Id)
            throw new AcessoNegadoException("Somente o veterinário responsável pode alterar este atendimento.", "RN07");
        return at;
    }

    /// <summary>Força o UPDATE do atendimento para que o token de concorrência (rowversion) seja verificado.</summary>
    private void TocarVersao(Atendimento at) => db.Entry(at).Property(a => a.Status).IsModified = true;
}
