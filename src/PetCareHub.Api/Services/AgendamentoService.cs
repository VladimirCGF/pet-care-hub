using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

public class AgendamentoService(
    PetCareHubDbContext db, UsuarioAtual atual, Relogio relogio, AnimalService animais, IOptions<ClinicaOptions> clinica)
{
    private const int DuracaoMaximaMin = 480;

    private IQueryable<Agendamento> Consulta() => db.Agendamentos
        .Include(a => a.Animal).ThenInclude(an => an.Tutor)
        .Include(a => a.Veterinario)
        .Include(a => a.Atendimento);

    /// <summary>RN02: tutor vê os agendamentos dos próprios animais; veterinário, a própria agenda.</summary>
    private IQueryable<Agendamento> Visiveis()
    {
        var q = Consulta();
        var id = atual.Id;
        if (atual.EhTutor) q = q.Where(a => a.Animal.TutorId == id);
        else if (atual.EhVeterinario) q = q.Where(a => a.VeterinarioId == id);
        return q;
    }

    public async Task<IReadOnlyList<AgendamentoDto>> ListarAsync(DateOnly? data, int? veterinarioId, int? animalId,
        StatusAgendamento? status, CancellationToken ct)
    {
        var q = Visiveis().AsNoTracking();
        if (data is { } d)
        {
            var (inicio, fim) = relogio.DiaEmUtc(d);
            q = q.Where(a => a.DataHora >= inicio && a.DataHora < fim);
        }
        if (veterinarioId is { } v) q = q.Where(a => a.VeterinarioId == v);
        if (animalId is { } an) q = q.Where(a => a.AnimalId == an);
        if (status is { } s) q = q.Where(a => a.Status == s);

        var lista = await q.OrderBy(a => a.DataHora).Take(500).ToListAsync(ct);
        return lista.Select(a => a.ParaDto()).ToList();
    }

    public async Task<AgendamentoDto> ObterAsync(int id, CancellationToken ct) => (await CarregarAsync(id, ct)).ParaDto();

    /// <summary>RN03 (domínio) + RN04 (conflito verificado e gravado na mesma transação serializável).</summary>
    public async Task<AgendamentoDto> CriarAsync(CriarAgendamentoDto dto, CancellationToken ct)
    {
        var animal = await animais.CarregarVisivelAsync(dto.AnimalId, ct); // RN02 para tutor
        var veterinario = await db.Veterinarios.FirstOrDefaultAsync(v => v.Id == dto.VeterinarioId, ct)
                          ?? throw new NaoEncontradoException("Veterinário não encontrado.");
        var criadoPor = await db.Usuarios.FirstAsync(u => u.Id == atual.Id, ct);

        var inicio = dto.DataHora!.Value.UtcDateTime;
        var duracao = dto.DuracaoMin ?? clinica.Value.DuracaoConsultaMin;
        var agendamento = Agendamento.Criar(animal, veterinario, criadoPor, inicio, duracao, dto.Motivo, relogio.AgoraUtc);

        var estrategia = db.Database.CreateExecutionStrategy();
        await estrategia.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var fim = agendamento.FimUtc;
            var janelaInicio = inicio.AddMinutes(-DuracaoMaximaMin);
            var candidatos = await db.Agendamentos.AsNoTracking()
                .Where(a => a.VeterinarioId == veterinario.Id
                            && (a.Status == StatusAgendamento.Agendado || a.Status == StatusAgendamento.EmAtendimento)
                            && a.DataHora < fim && a.DataHora > janelaInicio)
                .Select(a => new { a.DataHora, a.DuracaoMin })
                .ToListAsync(ct);

            if (candidatos.Any(c => c.DataHora < fim && c.DataHora.AddMinutes(c.DuracaoMin) > inicio))
                throw new ConflitoException(
                    $"{veterinario.Nome} já tem um agendamento que se sobrepõe a este horário.", "RN04");

            db.Agendamentos.Add(agendamento);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        return (await CarregarAsync(agendamento.Id, ct)).ParaDto();
    }

    /// <summary>RN06: fora da antecedência mínima, só Atendente/Admin cancelam.</summary>
    public async Task<AgendamentoDto> CancelarAsync(int id, CancellationToken ct)
    {
        var ag = await CarregarAsync(id, ct);
        ag.Cancelar(relogio.AgoraUtc, TimeSpan.FromHours(clinica.Value.AntecedenciaCancelamentoHoras), atual.EhEquipe);
        await db.SaveChangesAsync(ct);
        return ag.ParaDto();
    }

    public async Task<AgendamentoDto> RegistrarFaltaAsync(int id, CancellationToken ct)
    {
        var ag = await CarregarAsync(id, ct);
        ag.RegistrarFalta(relogio.AgoraUtc);
        await db.SaveChangesAsync(ct);
        return ag.ParaDto();
    }

    /// <summary>RN05 + RN07. O índice único em Atendimentos.AgendamentoId impede dois atendimentos simultâneos.</summary>
    public async Task<int> IniciarAtendimentoAsync(int id, CancellationToken ct)
    {
        var ag = await CarregarAsync(id, ct);
        var atendimento = ag.IniciarAtendimento(atual.Id, relogio.AgoraUtc, relogio.Fuso);
        await db.SaveChangesAsync(ct);
        return atendimento.Id;
    }

    private async Task<Agendamento> CarregarAsync(int id, CancellationToken ct) =>
        await Visiveis().FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NaoEncontradoException("Agendamento não encontrado.");
}
