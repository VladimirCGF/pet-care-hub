using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PetCareHub.Api.Integrations.ViaCep;

/// <summary>DTO da resposta externa do ViaCEP (https://viacep.com.br).</summary>
public class ViaCepResponse
{
    [JsonPropertyName("cep")] public string? Cep { get; set; }
    [JsonPropertyName("logradouro")] public string? Logradouro { get; set; }
    [JsonPropertyName("complemento")] public string? Complemento { get; set; }
    [JsonPropertyName("bairro")] public string? Bairro { get; set; }
    [JsonPropertyName("localidade")] public string? Localidade { get; set; }
    [JsonPropertyName("uf")] public string? Uf { get; set; }
    [JsonPropertyName("ibge")] public string? Ibge { get; set; }

    /// <summary>CEP inexistente: versões recentes devolvem "true" (texto), antigas true (booleano).</summary>
    [JsonPropertyName("erro"), JsonConverter(typeof(BoolFlexivelConverter))]
    public bool Erro { get; set; }
}

public enum ResultadoViaCep
{
    Encontrado,
    NaoEncontrado,
    FormatoInvalido
}

public record ConsultaViaCep(ResultadoViaCep Resultado, ViaCepResponse? Resposta, string JsonBruto);

public interface IViaCepClient
{
    /// <summary>Consulta um CEP (8 dígitos). Lança HttpRequestException/TaskCanceledException em falha de rede/timeout.</summary>
    Task<ConsultaViaCep> ConsultarAsync(string cep, CancellationToken ct = default);
}

public class ViaCepClient(HttpClient http) : IViaCepClient
{
    public async Task<ConsultaViaCep> ConsultarAsync(string cep, CancellationToken ct = default)
    {
        using var resposta = await http.GetAsync($"{cep}/json/", ct);
        var json = await resposta.Content.ReadAsStringAsync(ct);

        if (resposta.StatusCode == HttpStatusCode.BadRequest)
            return new ConsultaViaCep(ResultadoViaCep.FormatoInvalido, null, json);

        if (!resposta.IsSuccessStatusCode)
            throw new HttpRequestException($"ViaCEP respondeu {(int)resposta.StatusCode}.");

        ViaCepResponse? dados;
        try
        {
            dados = JsonSerializer.Deserialize<ViaCepResponse>(json);
        }
        catch (JsonException e)
        {
            throw new HttpRequestException("Resposta do ViaCEP em formato inesperado.", e);
        }

        if (dados is null || dados.Erro)
            return new ConsultaViaCep(ResultadoViaCep.NaoEncontrado, null, json);

        return new ConsultaViaCep(ResultadoViaCep.Encontrado, dados, json);
    }
}

public class BoolFlexivelConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.String => bool.TryParse(reader.GetString(), out var b) && b,
            _ => false
        };

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
        writer.WriteBooleanValue(value);
}
