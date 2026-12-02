using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Domain.Entidades;

/// <summary>Endereço do tutor (1:1). A chave primária é o próprio TutorId.</summary>
public class Endereco
{
    protected Endereco() { }

    public Endereco(string cep, string logradouro, string numero, string? complemento, string bairro,
        string cidade, string uf, string? codigoIbge, int? cepConsultaId, bool corrigidoManualmente)
    {
        Atualizar(cep, logradouro, numero, complemento, bairro, cidade, uf, codigoIbge, cepConsultaId, corrigidoManualmente);
    }

    public int TutorId { get; private set; }

    /// <summary>Consulta ao ViaCEP que originou o endereço; nula quando digitado manualmente.</summary>
    public int? CepConsultaId { get; private set; }
    public CepConsulta? CepConsulta { get; private set; }

    [Required, RegularExpression(@"^\d{8}$")]
    public string Cep { get; private set; } = null!;

    [Required, StringLength(150)]
    public string Logradouro { get; private set; } = null!;

    [Required, StringLength(20)]
    public string Numero { get; private set; } = null!;

    [StringLength(100)]
    public string? Complemento { get; private set; }

    [Required, StringLength(100)]
    public string Bairro { get; private set; } = null!;

    [Required, StringLength(100)]
    public string Cidade { get; private set; } = null!;

    [Required, StringLength(2, MinimumLength = 2)]
    public string Uf { get; private set; } = null!;

    [StringLength(7)]
    public string? CodigoIbge { get; private set; }

    public bool CorrigidoManualmente { get; private set; }

    /// <summary>RN14: só persiste com os campos obrigatórios preenchidos.</summary>
    public void Atualizar(string cep, string logradouro, string numero, string? complemento, string bairro,
        string cidade, string uf, string? codigoIbge, int? cepConsultaId, bool corrigidoManualmente)
    {
        cep = SomenteDigitos(cep);
        if (cep.Length != 8) throw new RegraNegocioException("CEP deve ter 8 dígitos.", "RN14");
        Obrigatorio(logradouro, "Logradouro");
        Obrigatorio(numero, "Número");
        Obrigatorio(bairro, "Bairro");
        Obrigatorio(cidade, "Cidade");
        if (uf is null || uf.Trim().Length != 2) throw new RegraNegocioException("UF deve ter 2 letras.", "RN14");

        Cep = cep;
        Logradouro = logradouro.Trim();
        Numero = numero.Trim();
        Complemento = string.IsNullOrWhiteSpace(complemento) ? null : complemento.Trim();
        Bairro = bairro.Trim();
        Cidade = cidade.Trim();
        Uf = uf.Trim().ToUpperInvariant();
        CodigoIbge = string.IsNullOrWhiteSpace(codigoIbge) ? null : codigoIbge.Trim();
        CepConsultaId = cepConsultaId;
        CorrigidoManualmente = corrigidoManualmente;
    }

    public static string SomenteDigitos(string? valor) =>
        new((valor ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    private static void Obrigatorio(string? valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new RegraNegocioException($"{campo} é obrigatório.", "RN14");
    }
}

/// <summary>Log de auditoria: uma linha por consulta ao ViaCEP (origem e data do dado).</summary>
public class CepConsulta
{
    protected CepConsulta() { }

    public CepConsulta(string cep, string origem, string respostaJson, DateTime consultadoEmUtc, bool incompleto)
    {
        Cep = cep;
        Origem = origem;
        RespostaJson = respostaJson;
        ConsultadoEm = consultadoEmUtc;
        Incompleto = incompleto;
    }

    public int Id { get; private set; }

    [Required, RegularExpression(@"^\d{8}$")]
    public string Cep { get; private set; } = null!;

    [Required, StringLength(30)]
    public string Origem { get; private set; } = null!;

    [Required]
    public string RespostaJson { get; private set; } = null!;

    public DateTime ConsultadoEm { get; private set; }

    public bool Incompleto { get; private set; }
}
