using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Api.Services;
using PetCareHub.Domain;

namespace PetCareHub.Api.Controllers;

[ApiController]
[Route("api/agendamentos")]
[Authorize]
[Produces("application/json")]
public class AgendamentosController(AgendamentoService agendamentos) : ControllerBase
{
    /// <summary>Lista conforme o perfil (tutor: seus animais; veterinário: própria agenda). Filtro de data no fuso da clínica.</summary>
    [HttpGet]
    public Task<IReadOnlyList<AgendamentoDto>> Listar([FromQuery] DateOnly? data, [FromQuery] int? veterinarioId,
        [FromQuery] int? animalId, [FromQuery] StatusAgendamento? status, CancellationToken ct) =>
        agendamentos.ListarAsync(data, veterinarioId, animalId, status, ct);

    [HttpGet("{id:int}")]
    public Task<AgendamentoDto> Obter(int id, CancellationToken ct) => agendamentos.ObterAsync(id, ct);

    /// <summary>Agenda consulta (RN03; RN04 → 409 em conflito de horário).</summary>
    [HttpPost]
    [Authorize(Policy = Politicas.Agendadores)]
    [ProducesResponseType<AgendamentoDto>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(422)]
    public async Task<ActionResult<AgendamentoDto>> Criar(CriarAgendamentoDto dto, CancellationToken ct)
    {
        var ag = await agendamentos.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = ag.Id }, ag);
    }

    /// <summary>Cancela (RN06).</summary>
    [HttpPost("{id:int}/cancelar")]
    [Authorize(Policy = Politicas.Agendadores)]
    public Task<AgendamentoDto> Cancelar(int id, CancellationToken ct) => agendamentos.CancelarAsync(id, ct);

    /// <summary>Marca Faltou (RN05: só depois do horário).</summary>
    [HttpPost("{id:int}/registrar-falta")]
    [Authorize(Policy = Politicas.Equipe)]
    public Task<AgendamentoDto> RegistrarFalta(int id, CancellationToken ct) => agendamentos.RegistrarFaltaAsync(id, ct);

    /// <summary>Inicia o atendimento (RN07: só o veterinário do agendamento, no dia do agendamento).</summary>
    [HttpPost("{id:int}/iniciar-atendimento")]
    [Authorize(Policy = Politicas.Veterinario)]
    [ProducesResponseType<AtendimentoDto>(201)]
    public async Task<ActionResult<AtendimentoDto>> IniciarAtendimento(int id, [FromServices] AtendimentoService atendimentos,
        CancellationToken ct)
    {
        var atendimentoId = await agendamentos.IniciarAtendimentoAsync(id, ct);
        var dto = await atendimentos.ObterAsync(atendimentoId, ct);
        return Created($"/api/atendimentos/{atendimentoId}", dto);
    }
}

[ApiController]
[Route("api/atendimentos")]
[Authorize]
[Produces("application/json")]
public class AtendimentosController(AtendimentoService atendimentos) : ControllerBase
{
    /// <summary>Atendimento com procedimentos e vacinas.</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = Politicas.LeituraClinica)]
    public Task<AtendimentoDto> Obter(int id, CancellationToken ct) => atendimentos.ObterAsync(id, ct);

    /// <summary>Atualiza anamnese e diagnóstico (só com o atendimento em andamento).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Veterinario)]
    public Task<AtendimentoDto> AtualizarRegistro(int id, RegistroClinicoDto dto, CancellationToken ct) =>
        atendimentos.AtualizarRegistroAsync(id, dto, ct);

    /// <summary>Registra procedimento com preço copiado do catálogo (RN08).</summary>
    [HttpPost("{id:int}/procedimentos")]
    [Authorize(Policy = Politicas.Veterinario)]
    public Task<AtendimentoDto> AdicionarProcedimento(int id, AdicionarProcedimentoDto dto, CancellationToken ct) =>
        atendimentos.AdicionarProcedimentoAsync(id, dto, ct);

    /// <summary>Aplica vacina (RN09) e calcula a próxima dose (RN10).</summary>
    [HttpPost("{id:int}/vacinas")]
    [Authorize(Policy = Politicas.Veterinario)]
    [ProducesResponseType<AplicacaoVacinaDto>(201)]
    public async Task<ActionResult<AplicacaoVacinaDto>> AplicarVacina(int id, AplicarVacinaDto dto, CancellationToken ct)
    {
        var aplicacao = await atendimentos.AplicarVacinaAsync(id, dto, ct);
        return Created($"/api/atendimentos/{id}", aplicacao);
    }

    /// <summary>
    /// Operação principal de regra: conclui o atendimento e gera o lançamento financeiro (RN11, RN12).
    /// 422 sem itens; 409 se já concluído (sem novo lançamento).
    /// </summary>
    [HttpPost("{id:int}/concluir")]
    [Authorize(Policy = Politicas.Veterinario)]
    [ProducesResponseType<AtendimentoDto>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(422)]
    public Task<AtendimentoDto> Concluir(int id, CancellationToken ct) => atendimentos.ConcluirAsync(id, ct);
}

[ApiController]
[Route("api/financeiro/lancamentos")]
[Authorize(Policy = Politicas.LeituraFinanceira)]
[Produces("application/json")]
public class FinanceiroController(FinanceiroService financeiro) : ControllerBase
{
    /// <summary>Lista lançamentos (tutor: só os próprios).</summary>
    [HttpGet]
    public Task<IReadOnlyList<LancamentoDto>> Listar([FromQuery] int? tutorId, [FromQuery] StatusLancamento? status, CancellationToken ct) =>
        financeiro.ListarAsync(tutorId, status, ct);

    /// <summary>Lançamento com itens e pagamentos.</summary>
    [HttpGet("{id:int}")]
    public Task<LancamentoDto> Obter(int id, CancellationToken ct) => financeiro.ObterAsync(id, ct);

    /// <summary>Registra pagamento (RN13: &gt; 0 e ≤ saldo).</summary>
    [HttpPost("{id:int}/pagamentos")]
    [Authorize(Policy = Politicas.Equipe)]
    public Task<LancamentoDto> RegistrarPagamento(int id, RegistrarPagamentoDto dto, CancellationToken ct) =>
        financeiro.RegistrarPagamentoAsync(id, dto, ct);
}
