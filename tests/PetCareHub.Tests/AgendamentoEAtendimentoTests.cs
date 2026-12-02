using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Tests;

public class AgendamentoEAtendimentoTests
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.Utc;

    private static (Animal animal, Veterinario vet, Tutor tutor) CriarCenarioBase()
    {
        var tutor = new Tutor("Maria Souza", "tutor@petcare.demo", "hash", "52998224725", "11999990000");
        var cao = new Especie("Cão");
        var raca = cao.AdicionarRaca("Labrador");
        var animal = new Animal(tutor, raca, raca.EspecieId, "Thor", new DateOnly(2021, 3, 10), 30m, new DateOnly(2026, 12, 1));
        var vet = new Veterinario("Dra. Ana Lima", "vet@petcare.demo", "hash", "00001", "SP");
        return (animal, vet, tutor);
    }

    [Fact]
    public void Agendamento_DeveRejeitarAnimalInativoOuDataPassada_RN03()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        var exPassado = Assert.Throws<RegraNegocioException>(() =>
            Agendamento.Criar(animal, vet, tutor, agora.AddMinutes(-10), 30, "Check-up", agora));
        Assert.Equal("RN03", exPassado.Regra);

        animal.Inativar();
        var exInativo = Assert.Throws<RegraNegocioException>(() =>
            Agendamento.Criar(animal, vet, tutor, agora.AddHours(2), 30, "Check-up", agora));
        Assert.Equal("RN03", exInativo.Regra);
    }

    [Fact]
    public void Agendamento_CancelarComMenosDe2Horas_SoEquipePode_RN06()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var ag = Agendamento.Criar(animal, vet, tutor, agora.AddHours(1), 30, null, agora);

        var exTutor = Assert.Throws<RegraNegocioException>(() =>
            ag.Cancelar(agora, TimeSpan.FromHours(2), podeCancelarForaDoPrazo: false));
        Assert.Equal("RN06", exTutor.Regra);

        ag.Cancelar(agora, TimeSpan.FromHours(2), podeCancelarForaDoPrazo: true);
        Assert.Equal(StatusAgendamento.Cancelado, ag.Status);
    }

    [Fact]
    public void Agendamento_RegistrarFalta_SoDepoisDoHorarioMarcado_RN05()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var ag = Agendamento.Criar(animal, vet, tutor, agora.AddHours(2), 30, null, agora);

        var exAntes = Assert.Throws<RegraNegocioException>(() => ag.RegistrarFalta(agora.AddHours(1)));
        Assert.Equal("RN05", exAntes.Regra);

        ag.RegistrarFalta(agora.AddHours(2));
        Assert.Equal(StatusAgendamento.Faltou, ag.Status);
    }

    [Fact]
    public void Agendamento_IniciarAtendimento_DeveExigirMesmoDia_RN07()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var amanha = new DateTime(2026, 12, 2, 14, 0, 0, DateTimeKind.Utc);
        var ag = Agendamento.Criar(animal, vet, tutor, amanha, 30, null, agora);

        var exDiaErrado = Assert.Throws<RegraNegocioException>(() =>
            ag.IniciarAtendimento(vet.Id, agora, Fuso));
        Assert.Equal("RN07", exDiaErrado.Regra);

        var at = ag.IniciarAtendimento(vet.Id, amanha.AddHours(-2), Fuso);
        Assert.Equal(StatusAgendamento.EmAtendimento, ag.Status);
        Assert.Equal(StatusAtendimento.EmAtendimento, at.Status);
    }

    [Fact]
    public void Atendimento_AdicionarProcedimentoRepetido_SomaQuantidadeECongelaPreco_RN08()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var ag = Agendamento.Criar(animal, vet, tutor, agora.AddHours(1), 30, null, agora);
        var at = ag.IniciarAtendimento(vet.Id, agora, Fuso);
        var proc = new Procedimento("Curativo", 60.00m);

        at.AdicionarProcedimento(proc, 1);
        proc.Atualizar("Curativo", 99.00m); // altera catálogo depois
        var item = at.AdicionarProcedimento(proc, 2);

        Assert.Single(at.Procedimentos);
        Assert.Equal(3, item.Quantidade);
        Assert.Equal(60.00m, item.ValorCobrado);
    }

    [Fact]
    public void Atendimento_Concluir_ExigeItem_ImpedeDuplicidade_EGeraLancamento_RN11_RN12()
    {
        var (animal, vet, tutor) = CriarCenarioBase();
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var ag = Agendamento.Criar(animal, vet, tutor, agora.AddHours(1), 30, null, agora);
        var at = ag.IniciarAtendimento(vet.Id, agora, Fuso);

        var exSemItens = Assert.Throws<RegraNegocioException>(() => at.Concluir(agora));
        Assert.Equal("RN11", exSemItens.Regra);

        at.AdicionarProcedimento(new Procedimento("Consulta clínica geral", 120.00m), 1);
        var lancamento = at.Concluir(agora);

        Assert.Equal(StatusAtendimento.Concluido, at.Status);
        Assert.Equal(StatusAgendamento.Concluido, ag.Status);
        Assert.Equal(120.00m, lancamento.ValorTotal);
        Assert.Equal(StatusLancamento.Pendente, lancamento.Status);
        Assert.Single(lancamento.Itens);

        var exDuplicado = Assert.Throws<ConflitoException>(() => at.Concluir(agora.AddMinutes(1)));
        Assert.Equal("RN11", exDuplicado.Regra);

        var exPosConclusao = Assert.Throws<RegraNegocioException>(() =>
            at.AdicionarProcedimento(new Procedimento("Curativo", 60.00m), 1));
        Assert.Equal("RN08", exPosConclusao.Regra);
    }
}
