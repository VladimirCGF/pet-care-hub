using System.ComponentModel.DataAnnotations;

namespace PetCareHub.Domain.Validacao;

/// <summary>Valida um CPF de 11 dígitos (somente números), incluindo os dígitos verificadores.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class CpfAttribute : ValidationAttribute
{
    public CpfAttribute() : base("CPF inválido.") { }

    public override bool IsValid(object? value) =>
        value is null || (value is string s && CpfValido(s));

    public static bool CpfValido(string cpf)
    {
        if (cpf.Length != 11 || !cpf.All(char.IsAsciiDigit)) return false;
        if (cpf.Distinct().Count() == 1) return false; // 000.000.000-00, 111..., etc.

        var d = cpf.Select(c => c - '0').ToArray();
        return d[9] == Digito(d, 9) && d[10] == Digito(d, 10);
    }

    private static int Digito(int[] d, int n)
    {
        var soma = 0;
        for (var i = 0; i < n; i++) soma += d[i] * (n + 1 - i);
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
