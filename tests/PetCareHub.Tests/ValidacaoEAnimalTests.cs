using PetCareHub.Domain;
using PetCareHub.Domain.Entidades;
using PetCareHub.Domain.Validacao;

namespace PetCareHub.Tests;

public class ValidacaoEAnimalTests
{
    private static Tutor CriarTutorDemo() =>
        new("Maria Souza", "tutor@petcare.demo", "hash", "52998224725", "11999990000");

    [Theory]
    [InlineData("52998224725", true)]
    [InlineData("11111111111", false)]
    [InlineData("52998224726", false)]
    [InlineData("123", false)]
    public void CpfAttribute_DeveValidarDigitosVerificadores(string cpf, bool esperado)
    {
        Assert.Equal(esperado, CpfAttribute.CpfValido(cpf));
    }

    [Fact]
    public void Animal_DeveRejeitarRacaDeOutraEspecie_RN01()
    {
        var tutor = CriarTutorDemo();
        var cao = new Especie("Cão");
        var labrador = cao.AdicionarRaca("Labrador");

        var ex = Assert.Throws<RegraNegocioException>(() =>
            new Animal(tutor, labrador, especieInformada: 999, "Thor", new DateOnly(2022, 1, 10), 20m, new DateOnly(2026, 12, 1)));

        Assert.Equal("RN01", ex.Regra);
    }

    [Fact]
    public void Animal_DeveRejeitarDataNascimentoFutura_RN01()
    {
        var tutor = CriarTutorDemo();
        var cao = new Especie("Cão");
        var labrador = cao.AdicionarRaca("Labrador");
        var hoje = new DateOnly(2026, 12, 1);

        var ex = Assert.Throws<RegraNegocioException>(() =>
            new Animal(tutor, labrador, labrador.EspecieId, "Thor", hoje.AddDays(1), 10m, hoje));

        Assert.Equal("RN01", ex.Regra);
    }

    [Fact]
    public void Animal_InativarDevePreservarRegistroComoInativo_RN15()
    {
        var tutor = CriarTutorDemo();
        var cao = new Especie("Cão");
        var srd = cao.AdicionarRaca("SRD");
        var animal = new Animal(tutor, srd, srd.EspecieId, "Rex", null, 12.5m, new DateOnly(2026, 12, 1));

        animal.Inativar();

        Assert.False(animal.Ativo);
    }

    [Fact]
    public void Endereco_DeveExigirCepCom8DigitosECamposObrigatorios_RN14()
    {
        var exCep = Assert.Throws<RegraNegocioException>(() =>
            new Endereco("123", "Rua A", "10", null, "Centro", "São Paulo", "SP", null, null, true));
        Assert.Equal("RN14", exCep.Regra);

        var exLog = Assert.Throws<RegraNegocioException>(() =>
            new Endereco("01001-000", " ", "10", null, "Centro", "São Paulo", "SP", null, null, true));
        Assert.Equal("RN14", exLog.Regra);
    }
}
