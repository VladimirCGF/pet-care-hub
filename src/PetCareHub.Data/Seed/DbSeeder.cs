using Microsoft.EntityFrameworkCore;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Data.Seed;

/// <summary>
/// Seed idempotente: cada registro é procurado pela chave natural (e-mail, nome, CRMV, CPF)
/// antes de ser inserido, então pode ser executado várias vezes sem duplicar dados.
/// Todos os dados são fictícios.
/// </summary>
public static class DbSeeder
{
    public const string SenhaDemo = "Demo@123";

    public static async Task SeedAsync(PetCareHubDbContext db, Func<string, string> hashSenha, CancellationToken ct = default)
    {
        // ---------- Catálogos ----------
        var cao = await EspecieAsync(db, "Cão", ["Labrador", "SRD"], ct);
        var gato = await EspecieAsync(db, "Gato", ["Siamês", "SRD"], ct);

        var clinicaGeral = await EspecialidadeAsync(db, "Clínica geral", ct);
        await EspecialidadeAsync(db, "Dermatologia", ct);

        await ProcedimentoAsync(db, "Consulta clínica geral", 120.00m, ct);
        await ProcedimentoAsync(db, "Vermifugação", 45.00m, ct);
        await ProcedimentoAsync(db, "Curativo", 60.00m, ct);

        await VacinaAsync(db, cao, "V10", 3, 21, 365, 90.00m, ct);
        await VacinaAsync(db, gato, "V4", 3, 21, 365, 95.00m, ct);
        await db.SaveChangesAsync(ct);

        // ---------- Usuários ----------
        var hash = hashSenha(SenhaDemo);

        if (!await db.Usuarios.AnyAsync(u => u.Email == "admin@petcare.demo", ct))
            db.Usuarios.Add(new Usuario("Administrador Demo", "admin@petcare.demo", hash, Domain.Perfil.Administrador));

        if (!await db.Usuarios.AnyAsync(u => u.Email == "atendente@petcare.demo", ct))
            db.Atendentes.Add(new Atendente("Carlos Recepção", "atendente@petcare.demo", hash, "ATD-0001"));

        if (!await db.Veterinarios.AnyAsync(v => v.Crmv == "00001" && v.UfCrmv == "SP", ct)
            && !await db.Usuarios.AnyAsync(u => u.Email == "vet@petcare.demo", ct))
        {
            var ana = new Veterinario("Dra. Ana Lima", "vet@petcare.demo", hash, "00001", "SP");
            ana.AdicionarEspecialidade(clinicaGeral);
            db.Veterinarios.Add(ana);
        }

        const string cpfMaria = "52998224725"; // fictício, com dígitos verificadores válidos
        var maria = await db.Tutores.Include(t => t.Endereco).FirstOrDefaultAsync(t => t.Cpf == cpfMaria, ct);
        if (maria is null && !await db.Usuarios.AnyAsync(u => u.Email == "tutor@petcare.demo", ct))
        {
            maria = new Tutor("Maria Souza", "tutor@petcare.demo", hash, cpfMaria, "11999990000");
            maria.DefinirEndereco(new Endereco("01001000", "Praça da Sé", "100", "Sala 1", "Sé",
                "São Paulo", "SP", "3550308", cepConsultaId: null, corrigidoManualmente: false));
            db.Tutores.Add(maria);
        }
        await db.SaveChangesAsync(ct);

        // ---------- Animal ----------
        if (maria is not null && !await db.Animais.AnyAsync(a => a.TutorId == maria.Id && a.Nome == "Thor", ct))
        {
            var labrador = await db.Racas.FirstAsync(r => r.EspecieId == cao.Id && r.Nome == "Labrador", ct);
            db.Animais.Add(new Animal(maria, labrador, cao.Id, "Thor", new DateOnly(2021, 3, 10), 30.5m,
                DateOnly.FromDateTime(DateTime.UtcNow)));
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task<Especie> EspecieAsync(PetCareHubDbContext db, string nome, string[] racas, CancellationToken ct)
    {
        var especie = await db.Especies.Include(e => e.Racas).FirstOrDefaultAsync(e => e.Nome == nome, ct);
        if (especie is null)
        {
            especie = new Especie(nome);
            db.Especies.Add(especie);
        }
        foreach (var raca in racas.Where(r => especie.Racas.All(x => x.Nome != r)))
            especie.AdicionarRaca(raca);
        await db.SaveChangesAsync(ct);
        return especie;
    }

    private static async Task<Especialidade> EspecialidadeAsync(PetCareHubDbContext db, string nome, CancellationToken ct)
    {
        var e = await db.Especialidades.FirstOrDefaultAsync(x => x.Nome == nome, ct);
        if (e is not null) return e;
        e = new Especialidade(nome);
        db.Especialidades.Add(e);
        await db.SaveChangesAsync(ct);
        return e;
    }

    private static async Task ProcedimentoAsync(PetCareHubDbContext db, string nome, decimal valor, CancellationToken ct)
    {
        if (!await db.Procedimentos.AnyAsync(p => p.Nome == nome, ct))
            db.Procedimentos.Add(new Procedimento(nome, valor));
    }

    private static async Task VacinaAsync(PetCareHubDbContext db, Especie especie, string nome, int doses,
        int intervalo, int? reforco, decimal valor, CancellationToken ct)
    {
        if (!await db.Vacinas.AnyAsync(v => v.EspecieId == especie.Id && v.Nome == nome, ct))
            db.Vacinas.Add(new Vacina(especie, nome, doses, intervalo, reforco, valor));
    }
}
