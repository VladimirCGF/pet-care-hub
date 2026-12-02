using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Data;

/// <summary>
/// Contexto do domínio + ASP.NET Core Identity (usuários na tabela "Usuarios" com herança TPT, roles em AspNetRoles).
/// </summary>
public class PetCareHubDbContext(DbContextOptions<PetCareHubDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<int>, int>(options)
{
    /// <summary>Mesmo conjunto que <c>Users</c> do Identity; mantido para as consultas de domínio.</summary>
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Tutor> Tutores => Set<Tutor>();
    public DbSet<Atendente> Atendentes => Set<Atendente>();
    public DbSet<Veterinario> Veterinarios => Set<Veterinario>();
    public DbSet<Endereco> Enderecos => Set<Endereco>();
    public DbSet<CepConsulta> CepConsultas => Set<CepConsulta>();
    public DbSet<Especie> Especies => Set<Especie>();
    public DbSet<Raca> Racas => Set<Raca>();
    public DbSet<Animal> Animais => Set<Animal>();
    public DbSet<Especialidade> Especialidades => Set<Especialidade>();
    public DbSet<VeterinarioEspecialidade> VeterinarioEspecialidades => Set<VeterinarioEspecialidade>();
    public DbSet<Agendamento> Agendamentos => Set<Agendamento>();
    public DbSet<Atendimento> Atendimentos => Set<Atendimento>();
    public DbSet<Procedimento> Procedimentos => Set<Procedimento>();
    public DbSet<AtendimentoProcedimento> AtendimentoProcedimentos => Set<AtendimentoProcedimento>();
    public DbSet<Vacina> Vacinas => Set<Vacina>();
    public DbSet<AplicacaoVacina> AplicacoesVacina => Set<AplicacaoVacina>();
    public DbSet<LancamentoFinanceiro> LancamentosFinanceiros => Set<LancamentoFinanceiro>();
    public DbSet<ItemLancamento> ItensLancamento => Set<ItemLancamento>();
    public DbSet<Pagamento> Pagamentos => Set<Pagamento>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Instantes são gravados em UTC; ao ler, o Kind volta como Utc (evita deslocamento de fuso no JSON).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcNullableDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Primeiro o mapeamento padrão do Identity; as configurações do projeto (tabela "Usuarios", TPT, roles) o sobrescrevem.
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PetCareHubDbContext).Assembly);

        // Nada é excluído em cascata: o histórico clínico e financeiro deve ser preservado (RN15)
        // e o SQL Server rejeita múltiplos caminhos de cascata (ex.: AplicacaoVacina → Animal).
        foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            if (!fk.IsOwnership) fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    private sealed class UtcNullableDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
        v => v.HasValue ? (v.Value.Kind == DateTimeKind.Utc ? v : v.Value.ToUniversalTime()) : v,
        v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);
}
