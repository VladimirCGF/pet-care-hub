namespace PetCareHub.Domain;

public enum Perfil
{
    Administrador,
    Atendente,
    Veterinario,
    Tutor
}

public enum StatusAgendamento
{
    Agendado,
    EmAtendimento,
    Concluido,
    Cancelado,
    Faltou
}

public enum StatusAtendimento
{
    EmAtendimento,
    Concluido
}

public enum StatusLancamento
{
    Pendente,
    ParcialmentePago,
    Pago
}

public enum FormaPagamento
{
    Dinheiro,
    Pix,
    CartaoDebito,
    CartaoCredito
}

public enum OrigemItem
{
    Procedimento,
    Vacina
}
