namespace PetCareHub.Api.Infra;

public class JwtOptions
{
    public const string Secao = "Jwt";
    public string Issuer { get; set; } = "PetCareHub";
    public string Audience { get; set; } = "PetCareHub.Web";
    /// <summary>Chave simétrica (mín. 32 caracteres). Fica em User Secrets / variável de ambiente, nunca no Git.</summary>
    public string Key { get; set; } = string.Empty;
    public int ExpiracaoMinutos { get; set; } = 480;
}

public class ClinicaOptions
{
    public const string Secao = "Clinica";
    /// <summary>Fuso usado nas regras baseadas em "dia" (agenda do dia, RN07, próxima dose).</summary>
    public string FusoHorario { get; set; } = "America/Sao_Paulo";
    public int DuracaoConsultaMin { get; set; } = 30;
    public double AntecedenciaCancelamentoHoras { get; set; } = 2;

    public TimeZoneInfo Fuso => TimeZoneInfo.FindSystemTimeZoneById(FusoHorario);
}

public class ViaCepOptions
{
    public const string Secao = "ViaCep";
    public string BaseUrl { get; set; } = "https://viacep.com.br/ws/";
    public int TimeoutSegundos { get; set; } = 5;
}

/// <summary>Relógio da aplicação: instantes em UTC e conversões para o dia local da clínica.</summary>
public class Relogio(TimeProvider tempo, Microsoft.Extensions.Options.IOptions<ClinicaOptions> clinica)
{
    private readonly TimeZoneInfo _fuso = clinica.Value.Fuso;

    public TimeZoneInfo Fuso => _fuso;
    public DateTime AgoraUtc => tempo.GetUtcNow().UtcDateTime;
    public DateOnly Hoje => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(AgoraUtc, _fuso));

    /// <summary>Intervalo [início, fim) em UTC que corresponde a um dia no fuso da clínica.</summary>
    public (DateTime InicioUtc, DateTime FimUtc) DiaEmUtc(DateOnly dia)
    {
        var inicioLocal = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var inicio = TimeZoneInfo.ConvertTimeToUtc(inicioLocal, _fuso);
        var fim = TimeZoneInfo.ConvertTimeToUtc(inicioLocal.AddDays(1), _fuso);
        return (inicio, fim);
    }
}
