using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

/// <summary>Gestão de catálogos e usuários (somente Administrador). DELETE inativa (RN15).</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Policy = Politicas.Admin)]
[Produces("application/json")]
public class AdminController(CatalogoService catalogo) : ControllerBase
{
    // ---------- Procedimentos ----------

    [HttpGet("procedimentos")]
    public Task<IReadOnlyList<ProcedimentoDto>> Procedimentos(CancellationToken ct) => catalogo.ProcedimentosAsync(true, ct);

    [HttpPost("procedimentos")]
    public async Task<ActionResult<ProcedimentoDto>> CriarProcedimento(SalvarProcedimentoDto dto, CancellationToken ct)
    {
        var p = await catalogo.CriarProcedimentoAsync(dto, ct);
        return Created($"/api/admin/procedimentos/{p.Id}", p);
    }

    [HttpPut("procedimentos/{id:int}")]
    public Task<ProcedimentoDto> AtualizarProcedimento(int id, SalvarProcedimentoDto dto, CancellationToken ct) =>
        catalogo.AtualizarProcedimentoAsync(id, dto, ct);

    [HttpDelete("procedimentos/{id:int}")]
    public async Task<IActionResult> InativarProcedimento(int id, CancellationToken ct)
    {
        await catalogo.DefinirProcedimentoAtivoAsync(id, false, ct);
        return NoContent();
    }

    [HttpPost("procedimentos/{id:int}/reativar")]
    public async Task<IActionResult> ReativarProcedimento(int id, CancellationToken ct)
    {
        await catalogo.DefinirProcedimentoAtivoAsync(id, true, ct);
        return NoContent();
    }

    // ---------- Vacinas ----------

    [HttpGet("vacinas")]
    public Task<IReadOnlyList<VacinaDto>> Vacinas(CancellationToken ct) => catalogo.VacinasAsync(true, ct);

    [HttpPost("vacinas")]
    public async Task<ActionResult<VacinaDto>> CriarVacina(SalvarVacinaDto dto, CancellationToken ct)
    {
        var v = await catalogo.CriarVacinaAsync(dto, ct);
        return Created($"/api/admin/vacinas/{v.Id}", v);
    }

    [HttpPut("vacinas/{id:int}")]
    public Task<VacinaDto> AtualizarVacina(int id, SalvarVacinaDto dto, CancellationToken ct) =>
        catalogo.AtualizarVacinaAsync(id, dto, ct);

    [HttpDelete("vacinas/{id:int}")]
    public async Task<IActionResult> InativarVacina(int id, CancellationToken ct)
    {
        await catalogo.DefinirVacinaAtivaAsync(id, false, ct);
        return NoContent();
    }

    [HttpPost("vacinas/{id:int}/reativar")]
    public async Task<IActionResult> ReativarVacina(int id, CancellationToken ct)
    {
        await catalogo.DefinirVacinaAtivaAsync(id, true, ct);
        return NoContent();
    }

    // ---------- Espécies, raças, especialidades ----------

    [HttpPost("especies")]
    public async Task<ActionResult<EspecieDto>> CriarEspecie(NomeDto dto, CancellationToken ct)
    {
        var e = await catalogo.CriarEspecieAsync(dto, ct);
        return Created("/api/publico/especies", e);
    }

    [HttpPost("especies/{especieId:int}/racas")]
    public async Task<ActionResult<RacaDto>> CriarRaca(int especieId, NomeDto dto, CancellationToken ct)
    {
        var r = await catalogo.CriarRacaAsync(especieId, dto, ct);
        return Created("/api/publico/especies", r);
    }

    [HttpPost("especialidades")]
    public async Task<ActionResult<NomeIdDto>> CriarEspecialidade(NomeDto dto, CancellationToken ct)
    {
        var e = await catalogo.CriarEspecialidadeAsync(dto, ct);
        return Created("/api/publico/especialidades", e);
    }

    // ---------- Usuários ----------

    [HttpGet("usuarios")]
    public Task<IReadOnlyList<UsuarioDto>> Usuarios(CancellationToken ct) => catalogo.UsuariosAsync(ct);

    /// <summary>Cria atendente, veterinário ou administrador.</summary>
    [HttpPost("usuarios")]
    public async Task<ActionResult<UsuarioDto>> CriarUsuario(CriarUsuarioDto dto, CancellationToken ct)
    {
        var u = await catalogo.CriarUsuarioAsync(dto, ct);
        return Created($"/api/admin/usuarios/{u.Id}", u);
    }

    [HttpDelete("usuarios/{id:int}")]
    public async Task<IActionResult> InativarUsuario(int id, CancellationToken ct)
    {
        await catalogo.DefinirUsuarioAtivoAsync(id, false, ct);
        return NoContent();
    }

    [HttpPost("usuarios/{id:int}/reativar")]
    public async Task<IActionResult> ReativarUsuario(int id, CancellationToken ct)
    {
        await catalogo.DefinirUsuarioAtivoAsync(id, true, ct);
        return NoContent();
    }
}
