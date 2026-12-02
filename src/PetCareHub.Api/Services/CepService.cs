using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Api.Dtos;
using PetCareHub.Api.Infra;
using PetCareHub.Api.Integrations.ViaCep;
using PetCareHub.Data;
using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

/// <summary>RN14: consulta ao ViaCEP, registro da origem/data e montagem do endereço do tutor.</summary>
public class EnderecoService(PetCareHubDbContext db, IViaCepClient viaCep, Relogio relogio, ILogger<EnderecoService> logger)
{
    public const string OrigemViaCep = "ViaCEP";

    public async Task<EnderecoSugeridoDto> ConsultarCepAsync(string cepInformado, CancellationToken ct)
    {
        var cep = (cepInformado ?? "").Replace("-", "").Trim();
        if (cep.Length != 8 || !cep.All(char.IsAsciiDigit))
            throw new EntradaInvalidaException("CEP deve ter 8 dígitos (ex.: 01001000).", "RN14");

        ConsultaViaCep consulta;
        try
        {
            consulta = await viaCep.ConsultarAsync(cep, ct);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "ViaCEP indisponível para o CEP {Cep}", cep);
            throw new ServicoIndisponivelException(
                "O serviço de CEP está indisponível no momento. Preencha o endereço manualmente.", "RN14");
        }

        switch (consulta.Resultado)
        {
            case ResultadoViaCep.FormatoInvalido:
                throw new EntradaInvalidaException("CEP em formato inválido.", "RN14");
            case ResultadoViaCep.NaoEncontrado:
                throw new NaoEncontradoException($"CEP {cep} não encontrado.", "RN14");
        }

        var r = consulta.Resposta!;
        var incompleto = string.IsNullOrWhiteSpace(r.Logradouro) || string.IsNullOrWhiteSpace(r.Bairro);
        var registro = new CepConsulta(cep, OrigemViaCep, consulta.JsonBruto, relogio.AgoraUtc, incompleto);
        db.CepConsultas.Add(registro);
        await db.SaveChangesAsync(ct);

        return new EnderecoSugeridoDto(registro.Id, cep, Vazio(r.Logradouro), Vazio(r.Complemento), Vazio(r.Bairro),
            Vazio(r.Localidade), Vazio(r.Uf), Vazio(r.Ibge), incompleto, registro.Origem, registro.ConsultadoEm);
    }

    /// <summary>
    /// Monta (ou atualiza) o endereço. CorrigidoManualmente = true quando não há consulta ao ViaCEP
    /// associada ou quando algum campo difere do que o ViaCEP devolveu.
    /// </summary>
    public async Task<Endereco> MontarAsync(EnderecoDto dto, Endereco? existente, CancellationToken ct)
    {
        CepConsulta? consulta = null;
        if (dto.CepConsultaId is { } id)
        {
            consulta = await db.CepConsultas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
            if (consulta is not null && consulta.Cep != dto.Cep) consulta = null; // consulta de outro CEP: ignora
        }

        var corrigido = consulta is null || DifereDaConsulta(dto, consulta);

        if (existente is null)
            return new Endereco(dto.Cep, dto.Logradouro, dto.Numero, dto.Complemento, dto.Bairro, dto.Cidade,
                dto.Uf, dto.CodigoIbge, consulta?.Id, corrigido);

        existente.Atualizar(dto.Cep, dto.Logradouro, dto.Numero, dto.Complemento, dto.Bairro, dto.Cidade,
            dto.Uf, dto.CodigoIbge, consulta?.Id, corrigido);
        return existente;
    }

    private static bool DifereDaConsulta(EnderecoDto dto, CepConsulta consulta)
    {
        var r = JsonSerializer.Deserialize<ViaCepResponse>(consulta.RespostaJson);
        if (r is null) return true;
        return !Igual(dto.Logradouro, r.Logradouro) || !Igual(dto.Bairro, r.Bairro)
            || !Igual(dto.Cidade, r.Localidade) || !Igual(dto.Uf, r.Uf);
    }

    private static bool Igual(string? a, string? b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    private static string? Vazio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
