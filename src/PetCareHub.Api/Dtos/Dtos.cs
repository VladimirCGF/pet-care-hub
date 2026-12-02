using System.ComponentModel.DataAnnotations;
using PetCareHub.Domain;
using PetCareHub.Domain.Validacao;

namespace PetCareHub.Api.Dtos;

// ---------------- Autenticação ----------------

public record LoginDto(
    [Required, EmailAddress, StringLength(150)] string Email,
    [Required, StringLength(100)] string Senha);

public record UsuarioResumoDto(int Id, string Nome, string Email, Perfil Perfil);

public record LoginRespostaDto(string Token, DateTime ExpiraEm, UsuarioResumoDto Usuario);

// ---------------- CEP / Endereço ----------------

/// <summary>Endereço sugerido pela API própria a partir do ViaCEP.</summary>
public record EnderecoSugeridoDto(
    int CepConsultaId, string Cep, string? Logradouro, string? Complemento, string? Bairro,
    string? Cidade, string? Uf, string? CodigoIbge, bool Incompleto, string Origem, DateTime ConsultadoEm);

public record EnderecoDto
{
    [Required, RegularExpression(@"^\d{8}$", ErrorMessage = "CEP deve ter 8 dígitos (somente números).")]
    public string Cep { get; init; } = "";
    [Required, StringLength(150)] public string Logradouro { get; init; } = "";
    [Required, StringLength(20)] public string Numero { get; init; } = "";
    [StringLength(100)] public string? Complemento { get; init; }
    [Required, StringLength(100)] public string Bairro { get; init; } = "";
    [Required, StringLength(100)] public string Cidade { get; init; } = "";
    [Required, StringLength(2, MinimumLength = 2)] public string Uf { get; init; } = "";
    [StringLength(7)] public string? CodigoIbge { get; init; }
    /// <summary>Id devolvido por GET /api/publico/cep/{cep}; nulo quando o endereço foi digitado manualmente.</summary>
    public int? CepConsultaId { get; init; }
}

public record EnderecoRespostaDto(
    string Cep, string Logradouro, string Numero, string? Complemento, string Bairro, string Cidade,
    string Uf, string? CodigoIbge, bool CorrigidoManualmente, int? CepConsultaId, string? Origem, DateTime? ConsultadoEm);

// ---------------- Tutores ----------------

public record CriarTutorDto
{
    [Required, StringLength(120)] public string Nome { get; init; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; init; } = "";
    [Required, StringLength(100, MinimumLength = 6)] public string Senha { get; init; } = "";
    [Required, RegularExpression(@"^\d{11}$", ErrorMessage = "CPF deve ter 11 dígitos (somente números)."), Cpf]
    public string Cpf { get; init; } = "";
    [Required, StringLength(20)] public string Telefone { get; init; } = "";
    [Required] public EnderecoDto Endereco { get; init; } = new();
}

public record TutorDto(int Id, string Nome, string Email, string Cpf, string Telefone, bool Ativo, EnderecoRespostaDto? Endereco);

// ---------------- Catálogos ----------------

public record RacaDto(int Id, string Nome);
public record EspecieDto(int Id, string Nome, IReadOnlyList<RacaDto> Racas);
public record ProcedimentoDto(int Id, string Nome, decimal ValorPadrao, bool Ativo);
public record VacinaDto(int Id, int EspecieId, string Especie, string Nome, int TotalDosesEsquema,
    int IntervaloDosesDias, int? ReforcoDias, decimal ValorPadrao, bool Ativo);
public record VeterinarioPublicoDto(int Id, string Nome, string Crmv, string UfCrmv, IReadOnlyList<string> Especialidades);

public record SalvarProcedimentoDto(
    [Required, StringLength(100)] string Nome,
    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal ValorPadrao);

public record SalvarVacinaDto(
    [Range(1, int.MaxValue)] int EspecieId,
    [Required, StringLength(80)] string Nome,
    [Range(1, 10)] int TotalDosesEsquema,
    [Range(0, 3650)] int IntervaloDosesDias,
    [Range(1, 3650)] int? ReforcoDias,
    [Range(typeof(decimal), "0", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal ValorPadrao);

public record NomeDto([Required, StringLength(80)] string Nome);

public record CriarUsuarioDto
{
    [Required, StringLength(120)] public string Nome { get; init; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; init; } = "";
    [Required, StringLength(100, MinimumLength = 6)] public string Senha { get; init; } = "";
    /// <summary>Atendente, Veterinario ou Administrador (tutores usam /api/tutores).</summary>
    [Required] public Perfil Perfil { get; init; }
    [StringLength(20)] public string? Matricula { get; init; }
    [StringLength(20)] public string? Crmv { get; init; }
    [StringLength(2, MinimumLength = 2)] public string? UfCrmv { get; init; }
    public List<int> EspecialidadeIds { get; init; } = [];
}

public record UsuarioDto(int Id, string Nome, string Email, Perfil Perfil, bool Ativo, string? Detalhe);

// ---------------- Animais ----------------

public record SalvarAnimalDto
{
    /// <summary>Obrigatório para Atendente/Admin; ignorado para Tutor (usa o próprio).</summary>
    public int? TutorId { get; init; }
    [Range(1, int.MaxValue)] public int EspecieId { get; init; }
    [Range(1, int.MaxValue)] public int RacaId { get; init; }
    [Required, StringLength(80)] public string Nome { get; init; } = "";
    public DateOnly? DataNascimento { get; init; }
    [Range(typeof(decimal), "0.1", "200", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal? PesoKg { get; init; }
}

public record AnimalDto(int Id, string Nome, int TutorId, string Tutor, int EspecieId, string Especie,
    int RacaId, string Raca, DateOnly? DataNascimento, decimal? PesoKg, bool Ativo);

// ---------------- Agenda ----------------

public record CriarAgendamentoDto
{
    [Range(1, int.MaxValue)] public int AnimalId { get; init; }
    [Range(1, int.MaxValue)] public int VeterinarioId { get; init; }
    /// <summary>Início da consulta, com fuso (ex.: 2026-12-01T14:00:00-03:00).</summary>
    [Required] public DateTimeOffset? DataHora { get; init; }
    [Range(5, 480)] public int? DuracaoMin { get; init; }
    [StringLength(300)] public string? Motivo { get; init; }
}

public record AgendamentoDto(int Id, DateTime DataHora, int DuracaoMin, string? Motivo, StatusAgendamento Status,
    int AnimalId, string Animal, int TutorId, string Tutor, int VeterinarioId, string Veterinario, int? AtendimentoId);

// ---------------- Atendimento ----------------

public record RegistroClinicoDto(
    [StringLength(4000)] string? Anamnese,
    [StringLength(4000)] string? Diagnostico);

public record AdicionarProcedimentoDto(
    [Range(1, int.MaxValue)] int ProcedimentoId,
    [Range(1, 100)] int Quantidade = 1);

public record AplicarVacinaDto(
    [Range(1, int.MaxValue)] int VacinaId,
    [Required, StringLength(40)] string Lote,
    DateOnly? DataAplicacao = null);

public record ProcedimentoAtendimentoDto(int ProcedimentoId, string Nome, int Quantidade, decimal ValorCobrado, decimal Subtotal);

public record AplicacaoVacinaDto(int Id, int AtendimentoId, int VacinaId, string Vacina, int NumeroDose, bool EhReforco,
    string Lote, DateOnly DataAplicacao, DateOnly? ProximaDoseEm, decimal ValorCobrado);

public record LancamentoResumoDto(int Id, decimal ValorTotal, decimal SaldoDevedor, StatusLancamento Status);

public record AtendimentoDto(int Id, int AgendamentoId, StatusAtendimento Status, DateTime IniciadoEm, DateTime? ConcluidoEm,
    string? Anamnese, string? Diagnostico, int AnimalId, string Animal, string Especie, string Tutor, string Veterinario,
    IReadOnlyList<ProcedimentoAtendimentoDto> Procedimentos, IReadOnlyList<AplicacaoVacinaDto> Vacinas,
    LancamentoResumoDto? Lancamento);

// ---------------- Histórico ----------------

public record ProximaDoseDto(int VacinaId, string Vacina, int UltimaDose, bool UltimaFoiReforco,
    DateOnly DataUltimaAplicacao, DateOnly ProximaDoseEm, bool Atrasada);

public record HistoricoItemDto(int AgendamentoId, DateTime DataHora, StatusAgendamento StatusAgendamento, string? Motivo,
    string Veterinario, int? AtendimentoId, string? Anamnese, string? Diagnostico, DateTime? ConcluidoEm,
    IReadOnlyList<ProcedimentoAtendimentoDto> Procedimentos, IReadOnlyList<AplicacaoVacinaDto> Vacinas,
    LancamentoResumoDto? Lancamento);

public record HistoricoAnimalDto(AnimalDto Animal, IReadOnlyList<HistoricoItemDto> Linha,
    IReadOnlyList<AplicacaoVacinaDto> Vacinas, IReadOnlyList<ProximaDoseDto> ProximasDoses);

// ---------------- Financeiro ----------------

public record PagamentoDto(int Id, decimal Valor, FormaPagamento Forma, DateTime PagoEm);
public record ItemLancamentoDto(int Id, string Descricao, int Quantidade, decimal ValorUnitario, decimal Subtotal, OrigemItem Origem);

public record LancamentoDto(int Id, int AtendimentoId, int TutorId, string Tutor, string Animal, DateTime CriadoEm,
    decimal ValorTotal, decimal ValorPago, decimal SaldoDevedor, StatusLancamento Status,
    IReadOnlyList<ItemLancamentoDto> Itens, IReadOnlyList<PagamentoDto> Pagamentos);

public record RegistrarPagamentoDto(
    [Range(typeof(decimal), "0.01", "100000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal Valor,
    [Required] FormaPagamento Forma);
