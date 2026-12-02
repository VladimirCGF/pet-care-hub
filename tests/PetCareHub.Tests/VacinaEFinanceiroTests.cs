using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Tests;

public class VacinaEFinanceiroTests
{
    private static readonly TimeZoneInfo Fuso = TimeZoneInfo.Utc;

    [Fact]
    public void Vacina_DeveRejeitarEspecieIncompativel_RN09()
    {
        var tutor = new Tutor("Maria", "tutor@petcare.demo", "hash", "52998224725", "11999990000");
        var cao = new Especie("Cão");
        var gato = new Especie("Gato");
        typeof(Especie).GetProperty(nameof(Especie.Id))!.SetValue(cao, 1);
        typeof(Especie).GetProperty(nameof(Especie.Id))!.SetValue(gato, 2);

        var racaGato = gato.AdicionarRaca("Siamês");
        var mimi = new Animal(tutor, racaGato, gato.Id, "Mimi", null, 4m, new DateOnly(2026, 12, 1));
        var vacinaCao = new Vacina(cao, "V10", 3, 21, 365, 90m);

        var vet = new Veterinario("Dra. Ana", "vet@petcare.demo", "hash", "00001", "SP");
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var at = Agendamento.Criar(mimi, vet, tutor, agora.AddHours(1), 30, null, agora)
            .IniciarAtendimento(vet.Id, agora, Fuso);

        var ex = Assert.Throws<RegraNegocioException>(() =>
            at.AplicarVacina(vacinaCao, "L-1", new DateOnly(2026, 12, 1), []));

        Assert.Equal("RN09", ex.Regra);
    }

    [Fact]
    public void Vacina_EsquemaPrimarioEReforco_DevemRespeitarIntervaloECalcularProximaDose_RN09_RN10()
    {
        var tutor = new Tutor("Maria", "tutor@petcare.demo", "hash", "52998224725", "11999990000");
        var cao = new Especie("Cão");
        var raca = cao.AdicionarRaca("Labrador");
        var thor = new Animal(tutor, raca, raca.EspecieId, "Thor", null, 25m, new DateOnly(2026, 12, 1));
        var v10 = new Vacina(cao, "V10", totalDosesEsquema: 2, intervaloDosesDias: 21, reforcoDias: 365, valorPadrao: 90m);
        var vet = new Veterinario("Dra. Ana", "vet@petcare.demo", "hash", "00001", "SP");
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var hoje = new DateOnly(2026, 12, 1);

        var at1 = Agendamento.Criar(thor, vet, tutor, agora.AddHours(1), 30, null, agora)
            .IniciarAtendimento(vet.Id, agora, Fuso);
        var dose1 = at1.AplicarVacina(v10, "L1", hoje, []);

        Assert.Equal(1, dose1.NumeroDose);
        Assert.False(dose1.EhReforco);
        Assert.Equal(hoje.AddDays(21), dose1.ProximaDoseEm);

        // Dose 2 antes dos 21 dias deve ser rejeitada
        var exIntervalo = Assert.Throws<RegraNegocioException>(() =>
            at1.AplicarVacina(v10, "L2", hoje.AddDays(10), [dose1]));
        Assert.Equal("RN09", exIntervalo.Regra);

        // Dose 2 após 21 dias → última do esquema, próxima dose = +365 dias
        var dose2 = at1.AplicarVacina(v10, "L2", hoje.AddDays(21), [dose1]);
        Assert.Equal(2, dose2.NumeroDose);
        Assert.False(dose2.EhReforco);
        Assert.Equal(hoje.AddDays(21 + 365), dose2.ProximaDoseEm);

        // Reforço após 365 dias
        var reforco = at1.AplicarVacina(v10, "L3", hoje.AddDays(21 + 365), [dose1, dose2]);
        Assert.Equal(3, reforco.NumeroDose);
        Assert.True(reforco.EhReforco);
        Assert.Equal(hoje.AddDays(21 + 365 + 365), reforco.ProximaDoseEm);
    }

    [Fact]
    public void LancamentoFinanceiro_PagamentosParcialETotalEExcesso_RN13()
    {
        var tutor = new Tutor("Maria", "tutor@petcare.demo", "hash", "52998224725", "11999990000");
        var cao = new Especie("Cão");
        var raca = cao.AdicionarRaca("SRD");
        var rex = new Animal(tutor, raca, raca.EspecieId, "Rex", null, 12m, new DateOnly(2026, 12, 1));
        var vet = new Veterinario("Dra. Ana", "vet@petcare.demo", "hash", "00001", "SP");
        var agora = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var at = Agendamento.Criar(rex, vet, tutor, agora.AddHours(1), 30, null, agora)
            .IniciarAtendimento(vet.Id, agora, Fuso);
        at.AdicionarProcedimento(new Procedimento("Consulta", 210m), 1);
        var lanc = at.Concluir(agora);

        var exZero = Assert.Throws<RegraNegocioException>(() => lanc.RegistrarPagamento(0m, FormaPagamento.Pix, agora));
        Assert.Equal("RN13", exZero.Regra);

        lanc.RegistrarPagamento(100m, FormaPagamento.Pix, agora);
        Assert.Equal(StatusLancamento.ParcialmentePago, lanc.Status);
        Assert.Equal(110m, lanc.SaldoDevedor);

        var exMaior = Assert.Throws<RegraNegocioException>(() => lanc.RegistrarPagamento(120m, FormaPagamento.Dinheiro, agora));
        Assert.Equal("RN13", exMaior.Regra);

        lanc.RegistrarPagamento(110m, FormaPagamento.Dinheiro, agora);
        Assert.Equal(StatusLancamento.Pago, lanc.Status);
        Assert.Equal(0m, lanc.SaldoDevedor);
    }
}
