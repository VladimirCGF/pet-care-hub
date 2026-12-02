using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PetCareHub.Domain;

namespace PetCareHub.Api.Infra;

/// <summary>
/// Converte exceções em ProblemDetails com o código HTTP adequado
/// (400, 403, 404, 409, 422, 503) e o código da regra violada em "regra".
/// </summary>
public class TratadorExcecoes(IProblemDetailsService problemDetails, ILogger<TratadorExcecoes> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception ex, CancellationToken ct)
    {
        var (status, titulo, detalhe, regra) = ex switch
        {
            EntradaInvalidaException e => (400, "Entrada inválida", e.Message, e.Regra),
            Services.CredenciaisInvalidasException e => (401, "Não autenticado", e.Message, null),
            Services.ContaBloqueadaException e => (423, "Conta bloqueada", e.Message, null),
            AcessoNegadoException e => (403, "Acesso negado", e.Message, e.Regra),
            NaoEncontradoException e => (404, "Não encontrado", e.Message, e.Regra),
            ConflitoException e => (409, "Conflito", e.Message, e.Regra),
            RegraNegocioException e => (422, "Regra de negócio violada", e.Message, e.Regra),
            ServicoIndisponivelException e => (503, "Serviço externo indisponível", e.Message, e.Regra),
            DbUpdateConcurrencyException => (409, "Conflito de concorrência",
                "O registro foi alterado por outra operação. Recarregue e tente novamente.", null),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } => (409, "Conflito",
                "Já existe um registro com esses dados (violação de unicidade).", null),
            SqlException { Number: 1205 } => (409, "Conflito de concorrência",
                "Outra operação simultânea foi priorizada. Tente novamente.", null),
            _ => (500, "Erro interno", "Ocorreu um erro inesperado.", (string?)null)
        };

        if (status == 500) logger.LogError(ex, "Erro não tratado");

        http.Response.StatusCode = status;
        var problema = new ProblemDetails { Status = status, Title = titulo, Detail = detalhe };
        if (regra is not null) problema.Extensions["regra"] = regra;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = problema,
            Exception = ex
        });
    }
}
