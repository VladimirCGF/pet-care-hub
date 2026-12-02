namespace PetCareHub.Domain;

/// <summary>Base das exceções de domínio. Cada subtipo corresponde a um código HTTP.</summary>
public abstract class DominioException : Exception
{
    protected DominioException(string mensagem, string? regra) : base(mensagem) => Regra = regra;

    /// <summary>Código da regra de negócio violada (ex.: "RN04"), quando houver.</summary>
    public string? Regra { get; }
}

/// <summary>Regra de negócio violada → 422.</summary>
public sealed class RegraNegocioException(string mensagem, string? regra = null) : DominioException(mensagem, regra);

/// <summary>Conflito de estado (horário ocupado, operação repetida) → 409.</summary>
public sealed class ConflitoException(string mensagem, string? regra = null) : DominioException(mensagem, regra);

/// <summary>Recurso inexistente ou não visível para o usuário → 404.</summary>
public sealed class NaoEncontradoException(string mensagem, string? regra = null) : DominioException(mensagem, regra);

/// <summary>Usuário autenticado sem permissão sobre o recurso → 403.</summary>
public sealed class AcessoNegadoException(string mensagem, string? regra = null) : DominioException(mensagem, regra);

/// <summary>Entrada malformada detectada fora da validação de modelo → 400.</summary>
public sealed class EntradaInvalidaException(string mensagem, string? regra = null) : DominioException(mensagem, regra);

/// <summary>Serviço externo indisponível → 503.</summary>
public sealed class ServicoIndisponivelException(string mensagem, string? regra = null) : DominioException(mensagem, regra);
