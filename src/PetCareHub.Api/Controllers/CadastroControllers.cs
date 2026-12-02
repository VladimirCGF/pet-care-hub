using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

[ApiController]
[Route("api/tutores")]
[Authorize]
[Produces("application/json")]
public class TutoresController(TutorService tutores) : ControllerBase
{
    /// <summary>Lista/busca tutores por nome, CPF ou e-mail.</summary>
    [HttpGet]
    [Authorize(Policy = Politicas.Equipe)]
    public Task<IReadOnlyList<TutorDto>> Listar([FromQuery] string? busca, CancellationToken ct) => tutores.ListarAsync(busca, ct);

    /// <summary>Dados do tutor (o tutor só acessa o próprio cadastro — RN02).</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = Politicas.Agendadores)]
    public Task<TutorDto> Obter(int id, CancellationToken ct) => tutores.ObterAsync(id, ct);

    /// <summary>Cadastro de tutor no balcão, com endereço (RN14). A senha informada é provisória.</summary>
    [HttpPost]
    [Authorize(Policy = Politicas.Equipe)]
    [ProducesResponseType<TutorDto>(201)]
    public async Task<ActionResult<TutorDto>> Criar(CriarTutorDto dto, CancellationToken ct)
    {
        var tutor = await tutores.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = tutor.Id }, tutor);
    }

    /// <summary>Correção manual do endereço (RN14).</summary>
    [HttpPut("{id:int}/endereco")]
    [Authorize(Policy = Politicas.Agendadores)]
    public Task<TutorDto> AtualizarEndereco(int id, EnderecoDto dto, CancellationToken ct) => tutores.AtualizarEnderecoAsync(id, dto, ct);
}

[ApiController]
[Route("api/animais")]
[Authorize]
[Produces("application/json")]
public class AnimaisController(AnimalService animais, HistoricoService historico) : ControllerBase
{
    /// <summary>Lista animais (tutor: só os próprios — RN02).</summary>
    [HttpGet]
    public Task<IReadOnlyList<AnimalDto>> Listar([FromQuery] int? tutorId, [FromQuery] bool incluirInativos, CancellationToken ct) =>
        animais.ListarAsync(tutorId, incluirInativos, ct);

    [HttpGet("{id:int}")]
    public Task<AnimalDto> Obter(int id, CancellationToken ct) => animais.ObterAsync(id, ct);

    /// <summary>Cadastra animal (RN01: a raça deve pertencer à espécie).</summary>
    [HttpPost]
    [Authorize(Policy = Politicas.Agendadores)]
    [ProducesResponseType<AnimalDto>(201)]
    public async Task<ActionResult<AnimalDto>> Criar(SalvarAnimalDto dto, CancellationToken ct)
    {
        var animal = await animais.CriarAsync(dto, ct);
        return CreatedAtAction(nameof(Obter), new { id = animal.Id }, animal);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = Politicas.Agendadores)]
    public Task<AnimalDto> Atualizar(int id, SalvarAnimalDto dto, CancellationToken ct) => animais.AtualizarAsync(id, dto, ct);

    /// <summary>Inativa o animal (RN15: não há exclusão física).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.Agendadores)]
    public async Task<IActionResult> Inativar(int id, CancellationToken ct)
    {
        await animais.InativarAsync(id, ct);
        return NoContent();
    }

    /// <summary>Histórico clínico: consultas, procedimentos, vacinas, próximas doses e cobrança.</summary>
    [HttpGet("{id:int}/historico")]
    public Task<HistoricoAnimalDto> Historico(int id, CancellationToken ct) => historico.HistoricoAsync(id, ct);

    /// <summary>Próximas doses de vacina (RN10).</summary>
    [HttpGet("{id:int}/proximas-doses")]
    public Task<IReadOnlyList<ProximaDoseDto>> ProximasDoses(int id, CancellationToken ct) => historico.ProximasDosesAsync(id, ct);
}
