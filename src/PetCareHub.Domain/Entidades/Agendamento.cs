using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Domain.Entidades;

public class Agendamento
{
    public const int DuracaoPadraoMin = 30;

    protected Agendamento() { }

    public int Id { get; private set; }
    public int AnimalId { get; private set; }
    public Animal Animal { get; private set; } = null!;
    public int VeterinarioId { get; private set; }
    public Veterinario Veterinario { get; private set; } = null!;

    /// <summary>Quem registrou (tutor, atendente ou administrador).</summary>
    public int CriadoPorUsuarioId { get; private set; }
    public Usuario CriadoPorUsuario { get; private set; } = null!;

    /// <summary>Início em UTC.</summary>
    public DateTime DataHora { get; private set; }

    [Range(5, 480)]
    public int DuracaoMin { get; private set; }

    [StringLength(300)]
    public string? Motivo { get; private set; }

    public StatusAgendamento Status { get; private set; }

    public Atendimento? Atendimento { get; private set; }

    public DateTime FimUtc => DataHora.AddMinutes(DuracaoMin);

    /// <summary>RN03: animal ativo, veterinário ativo e data/hora futura.</summary>
    public static Agendamento Criar(Animal animal, Veterinario veterinario, Usuario criadoPor,
        DateTime dataHoraUtc, int duracaoMin, string? motivo, DateTime agoraUtc)
    {
        if (!animal.Ativo) throw new RegraNegocioException("O animal está inativo.", "RN03");
        if (!veterinario.Ativo) throw new RegraNegocioException("O veterinário está inativo.", "RN03");
        if (dataHoraUtc <= agoraUtc) throw new RegraNegocioException("A data/hora do agendamento deve ser futura.", "RN03");
        if (duracaoMin is < 5 or > 480) throw new RegraNegocioException("Duração inválida.", "RN03");

        return new Agendamento
        {
            Animal = animal,
            AnimalId = animal.Id,
            Veterinario = veterinario,
            VeterinarioId = veterinario.Id,
            CriadoPorUsuario = criadoPor,
            CriadoPorUsuarioId = criadoPor.Id,
            DataHora = dataHoraUtc,
            DuracaoMin = duracaoMin,
            Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim(),
            Status = StatusAgendamento.Agendado
        };
    }

    /// <summary>RN06: antecedência mínima; fora do prazo, só Atendente/Admin.</summary>
    public void Cancelar(DateTime agoraUtc, TimeSpan antecedenciaMinima, bool podeCancelarForaDoPrazo)
    {
        if (Status != StatusAgendamento.Agendado)
            throw new RegraNegocioException($"Não é possível cancelar um agendamento com status {Status}.", "RN05");
        if (DataHora - agoraUtc < antecedenciaMinima && !podeCancelarForaDoPrazo)
            throw new RegraNegocioException(
                $"Cancelamento exige antecedência mínima de {antecedenciaMinima.TotalHours:0.#} h. Procure a recepção.", "RN06");
        Status = StatusAgendamento.Cancelado;
    }

    /// <summary>RN05: Faltou só depois do horário marcado.</summary>
    public void RegistrarFalta(DateTime agoraUtc)
    {
        if (Status != StatusAgendamento.Agendado)
            throw new RegraNegocioException($"Não é possível registrar falta em um agendamento com status {Status}.", "RN05");
        if (agoraUtc < DataHora)
            throw new RegraNegocioException("A falta só pode ser registrada depois do horário marcado.", "RN05");
        Status = StatusAgendamento.Faltou;
    }

    /// <summary>RN07: só o veterinário do agendamento, no dia do agendamento (fuso da clínica).</summary>
    public Atendimento IniciarAtendimento(int veterinarioId, DateTime agoraUtc, TimeZoneInfo fusoClinica)
    {
        if (veterinarioId != VeterinarioId)
            throw new AcessoNegadoException("Somente o veterinário do agendamento pode iniciar o atendimento.", "RN07");
        if (Status != StatusAgendamento.Agendado)
            throw new RegraNegocioException($"Não é possível iniciar um agendamento com status {Status}.", "RN05");

        var diaAgendamento = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DataHora, fusoClinica));
        var hoje = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(agoraUtc, fusoClinica));
        if (diaAgendamento != hoje)
            throw new RegraNegocioException("O atendimento só pode ser iniciado no dia do agendamento.", "RN07");

        Status = StatusAgendamento.EmAtendimento;
        Atendimento = new Atendimento(this, agoraUtc);
        return Atendimento;
    }

    internal void MarcarConcluido()
    {
        if (Status != StatusAgendamento.EmAtendimento)
            throw new RegraNegocioException($"Não é possível concluir um agendamento com status {Status}.", "RN05");
        Status = StatusAgendamento.Concluido;
    }

    public bool EstaAtivo => Status is StatusAgendamento.Agendado or StatusAgendamento.EmAtendimento;
}
