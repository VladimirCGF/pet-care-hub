using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Services;

namespace PetCareHub.Api.Controllers;

/// <summary>Operações públicas (sem token): catálogos e consulta de CEP.</summary>
[ApiController]
[Route("api/publico")]
[AllowAnonymous]
[Produces("application/json")]
public class PublicoController(CatalogoService catalogo, EnderecoService enderecos) : ControllerBase
{
    /// <summary>Espécies e suas raças.</summary>
    [HttpGet("especies")]
    public Task<IReadOnlyList<EspecieDto>> Especies(CancellationToken ct) => catalogo.EspeciesAsync(ct);

    /// <summary>Catálogo de vacinas ativas (espécie-alvo, esquema e valor).</summary>
    [HttpGet("vacinas")]
    public Task<IReadOnlyList<VacinaDto>> Vacinas(CancellationToken ct) => catalogo.VacinasAsync(false, ct);

    /// <summary>Procedimentos ativos e valores.</summary>
    [HttpGet("procedimentos")]
    public Task<IReadOnlyList<ProcedimentoDto>> Procedimentos(CancellationToken ct) => catalogo.ProcedimentosAsync(false, ct);

    /// <summary>Veterinários ativos e especialidades.</summary>
    [HttpGet("veterinarios")]
    public Task<IReadOnlyList<VeterinarioPublicoDto>> Veterinarios(CancellationToken ct) => catalogo.VeterinariosAsync(ct);

    /// <summary>Especialidades veterinárias.</summary>
    [HttpGet("especialidades")]
    public Task<IReadOnlyList<NomeIdDto>> Especialidades(CancellationToken ct) => catalogo.EspecialidadesAsync(ct);

    /// <summary>
    /// Integração externa: consulta o CEP no ViaCEP (RN14). 400 = CEP malformado; 404 = inexistente;
    /// 503 = ViaCEP indisponível; 200 com incompleto=true = corrigir manualmente.
    /// </summary>
    [HttpGet("cep/{cep}")]
    [ProducesResponseType<EnderecoSugeridoDto>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(503)]
    public Task<EnderecoSugeridoDto> Cep(string cep, CancellationToken ct) => enderecos.ConsultarCepAsync(cep, ct);
}

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[Produces("application/json")]
public class AuthController(AuthService auth, TutorService tutores) : ControllerBase
{
    /// <summary>Autentica e emite o JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType<LoginRespostaDto>(200)]
    [ProducesResponseType<ProblemDetails>(401)]
    public Task<LoginRespostaDto> Login(LoginDto dto, CancellationToken ct) => auth.LoginAsync(dto, ct);

    /// <summary>Autocadastro de tutor com endereço (visitante).</summary>
    [HttpPost("registrar-tutor")]
    [ProducesResponseType<TutorDto>(201)]
    public async Task<ActionResult<TutorDto>> RegistrarTutor(CriarTutorDto dto, CancellationToken ct)
    {
        var tutor = await tutores.CriarAsync(dto, ct);
        return Created($"/api/tutores/{tutor.Id}", tutor);
    }
}
