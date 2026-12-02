using PetCareHub.Api.Dtos;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Api.Services;

/// <summary>Conversões entidade → DTO (as entidades nunca saem pela API).</summary>
public static class Mapeamentos
{
    public static AnimalDto ParaDto(this Animal a) => new(
        a.Id, a.Nome, a.TutorId, a.Tutor.Nome, a.Raca.EspecieId, a.Raca.Especie.Nome,
        a.RacaId, a.Raca.Nome, a.DataNascimento, a.PesoKg, a.Ativo);

    public static EnderecoRespostaDto ParaDto(this Endereco e) => new(
        e.Cep, e.Logradouro, e.Numero, e.Complemento, e.Bairro, e.Cidade, e.Uf, e.CodigoIbge,
        e.CorrigidoManualmente, e.CepConsultaId, e.CepConsulta?.Origem, e.CepConsulta?.ConsultadoEm);

    public static TutorDto ParaDto(this Tutor t) => new(
        t.Id, t.Nome, t.Email!, t.Cpf, t.Telefone, t.Ativo, t.Endereco?.ParaDto());

    public static AgendamentoDto ParaDto(this Agendamento a) => new(
        a.Id, a.DataHora, a.DuracaoMin, a.Motivo, a.Status, a.AnimalId, a.Animal.Nome,
        a.Animal.TutorId, a.Animal.Tutor.Nome, a.VeterinarioId, a.Veterinario.Nome, a.Atendimento?.Id);

    public static ProcedimentoAtendimentoDto ParaDto(this AtendimentoProcedimento p) => new(
        p.ProcedimentoId, p.Procedimento.Nome, p.Quantidade, p.ValorCobrado, p.Quantidade * p.ValorCobrado);

    public static AplicacaoVacinaDto ParaDto(this AplicacaoVacina v) => new(
        v.Id, v.AtendimentoId, v.VacinaId, v.Vacina.Nome, v.NumeroDose, v.EhReforco, v.Lote,
        v.DataAplicacao, v.ProximaDoseEm, v.ValorCobrado);

    public static LancamentoResumoDto ParaResumo(this LancamentoFinanceiro l) => new(
        l.Id, l.ValorTotal, l.SaldoDevedor, l.Status);

    public static AtendimentoDto ParaDto(this Atendimento at, bool incluirFinanceiro = true)
    {
        var ag = at.Agendamento;
        return new AtendimentoDto(
            at.Id, at.AgendamentoId, at.Status, at.IniciadoEm, at.ConcluidoEm, at.Anamnese, at.Diagnostico,
            ag.AnimalId, ag.Animal.Nome, ag.Animal.Raca.Especie.Nome, ag.Animal.Tutor.Nome, ag.Veterinario.Nome,
            at.Procedimentos.Select(ParaDto).ToList(),
            at.Vacinas.OrderBy(v => v.Id).Select(ParaDto).ToList(),
            incluirFinanceiro ? at.Lancamento?.ParaResumo() : null);
    }

    public static LancamentoDto ParaDto(this LancamentoFinanceiro l) => new(
        l.Id, l.AtendimentoId, l.TutorId, l.Tutor.Nome, l.Atendimento.Agendamento.Animal.Nome, l.CriadoEm,
        l.ValorTotal, l.ValorPago, l.SaldoDevedor, l.Status,
        l.Itens.OrderBy(i => i.Id).Select(i => new ItemLancamentoDto(i.Id, i.Descricao, i.Quantidade, i.ValorUnitario, i.Subtotal, i.Origem)).ToList(),
        l.Pagamentos.OrderBy(p => p.PagoEm).Select(p => new PagamentoDto(p.Id, p.Valor, p.Forma, p.PagoEm)).ToList());

    public static VacinaDto ParaDto(this Vacina v) => new(
        v.Id, v.EspecieId, v.Especie.Nome, v.Nome, v.TotalDosesEsquema, v.IntervaloDosesDias, v.ReforcoDias, v.ValorPadrao, v.Ativo);

    public static ProcedimentoDto ParaDto(this Procedimento p) => new(p.Id, p.Nome, p.ValorPadrao, p.Ativo);
}
