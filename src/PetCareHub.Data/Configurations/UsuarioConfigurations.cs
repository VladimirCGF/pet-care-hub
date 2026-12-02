using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Data.Configurations;

// Herança table-per-type: Usuarios (base) + Tutores, Atendentes, Veterinarios.
public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("Usuarios");
        b.UseTptMappingStrategy();
        b.HasIndex(u => u.Email).IsUnique();
        b.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(20);
    }
}

public class TutorConfiguration : IEntityTypeConfiguration<Tutor>
{
    public void Configure(EntityTypeBuilder<Tutor> b)
    {
        b.ToTable("Tutores");
        b.HasIndex(t => t.Cpf).IsUnique();
        b.Property(t => t.Cpf).HasMaxLength(11).IsFixedLength();
        b.HasOne(t => t.Endereco).WithOne().HasForeignKey<Endereco>(e => e.TutorId);
        b.HasMany(t => t.Animais).WithOne(a => a.Tutor).HasForeignKey(a => a.TutorId);
    }
}

public class AtendenteConfiguration : IEntityTypeConfiguration<Atendente>
{
    public void Configure(EntityTypeBuilder<Atendente> b)
    {
        b.ToTable("Atendentes");
        b.HasIndex(a => a.Matricula).IsUnique();
    }
}

public class VeterinarioConfiguration : IEntityTypeConfiguration<Veterinario>
{
    public void Configure(EntityTypeBuilder<Veterinario> b)
    {
        b.ToTable("Veterinarios");
        b.HasIndex(v => new { v.Crmv, v.UfCrmv }).IsUnique();
        b.Property(v => v.UfCrmv).HasMaxLength(2).IsFixedLength();
        b.HasMany(v => v.Especialidades).WithOne(e => e.Veterinario).HasForeignKey(e => e.VeterinarioId);
    }
}

public class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> b)
    {
        b.ToTable("Enderecos");
        b.HasKey(e => e.TutorId);
        b.Property(e => e.TutorId).ValueGeneratedNever();
        b.Property(e => e.Cep).HasMaxLength(8).IsFixedLength();
        b.Property(e => e.Uf).HasMaxLength(2).IsFixedLength();
        b.HasOne(e => e.CepConsulta).WithMany().HasForeignKey(e => e.CepConsultaId).IsRequired(false);
    }
}

public class CepConsultaConfiguration : IEntityTypeConfiguration<CepConsulta>
{
    public void Configure(EntityTypeBuilder<CepConsulta> b)
    {
        b.ToTable("CepConsultas");
        b.Property(c => c.Cep).HasMaxLength(8).IsFixedLength();
        b.HasIndex(c => c.Cep); // log: índice não único
    }
}
