using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Data.Configurations;

public class EspecieConfiguration : IEntityTypeConfiguration<Especie>
{
    public void Configure(EntityTypeBuilder<Especie> b)
    {
        b.ToTable("Especies");
        b.HasIndex(e => e.Nome).IsUnique();
        b.HasMany(e => e.Racas).WithOne(r => r.Especie).HasForeignKey(r => r.EspecieId);
    }
}

public class RacaConfiguration : IEntityTypeConfiguration<Raca>
{
    public void Configure(EntityTypeBuilder<Raca> b)
    {
        b.ToTable("Racas");
        b.HasIndex(r => new { r.EspecieId, r.Nome }).IsUnique();
    }
}

public class EspecialidadeConfiguration : IEntityTypeConfiguration<Especialidade>
{
    public void Configure(EntityTypeBuilder<Especialidade> b)
    {
        b.ToTable("Especialidades");
        b.HasIndex(e => e.Nome).IsUnique();
    }
}

public class VeterinarioEspecialidadeConfiguration : IEntityTypeConfiguration<VeterinarioEspecialidade>
{
    public void Configure(EntityTypeBuilder<VeterinarioEspecialidade> b)
    {
        b.ToTable("VeterinarioEspecialidades");
        b.HasKey(ve => new { ve.VeterinarioId, ve.EspecialidadeId });
        b.HasOne(ve => ve.Especialidade).WithMany().HasForeignKey(ve => ve.EspecialidadeId);
    }
}

public class ProcedimentoConfiguration : IEntityTypeConfiguration<Procedimento>
{
    public void Configure(EntityTypeBuilder<Procedimento> b)
    {
        b.ToTable("Procedimentos");
        b.HasIndex(p => p.Nome).IsUnique();
    }
}

public class VacinaConfiguration : IEntityTypeConfiguration<Vacina>
{
    public void Configure(EntityTypeBuilder<Vacina> b)
    {
        b.ToTable("Vacinas");
        b.HasIndex(v => new { v.EspecieId, v.Nome }).IsUnique();
        b.HasOne(v => v.Especie).WithMany().HasForeignKey(v => v.EspecieId);
    }
}
