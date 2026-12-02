using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetCareHub.Domain.Entidades;

namespace PetCareHub.Data.Configurations;

public class AnimalConfiguration : IEntityTypeConfiguration<Animal>
{
    public void Configure(EntityTypeBuilder<Animal> b)
    {
        b.ToTable("Animais");
        b.HasOne(a => a.Raca).WithMany().HasForeignKey(a => a.RacaId);
        b.Ignore(a => a.EspecieId);
    }
}

public class AgendamentoConfiguration : IEntityTypeConfiguration<Agendamento>
{
    public void Configure(EntityTypeBuilder<Agendamento> b)
    {
        b.ToTable("Agendamentos");
        b.Property<byte[]>("Versao").IsRowVersion(); // token de concorrência
        b.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        b.HasOne(a => a.Animal).WithMany().HasForeignKey(a => a.AnimalId);
        b.HasOne(a => a.Veterinario).WithMany().HasForeignKey(a => a.VeterinarioId);
        b.HasOne(a => a.CriadoPorUsuario).WithMany().HasForeignKey(a => a.CriadoPorUsuarioId);
        b.HasOne(a => a.Atendimento).WithOne(at => at.Agendamento).HasForeignKey<Atendimento>(at => at.AgendamentoId);
        b.HasIndex(a => new { a.VeterinarioId, a.DataHora }); // apoio à verificação de conflito (RN04)
        b.Ignore(a => a.FimUtc);
        b.Ignore(a => a.EstaAtivo);
    }
}

public class AtendimentoConfiguration : IEntityTypeConfiguration<Atendimento>
{
    public void Configure(EntityTypeBuilder<Atendimento> b)
    {
        b.ToTable("Atendimentos");
        b.Property<byte[]>("Versao").IsRowVersion(); // token de concorrência
        b.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(a => a.AgendamentoId).IsUnique();
        b.HasMany(a => a.Procedimentos).WithOne(p => p.Atendimento).HasForeignKey(p => p.AtendimentoId);
        b.HasMany(a => a.Vacinas).WithOne(v => v.Atendimento).HasForeignKey(v => v.AtendimentoId);
        b.HasOne(a => a.Lancamento).WithOne(l => l.Atendimento).HasForeignKey<LancamentoFinanceiro>(l => l.AtendimentoId);
    }
}

public class AtendimentoProcedimentoConfiguration : IEntityTypeConfiguration<AtendimentoProcedimento>
{
    public void Configure(EntityTypeBuilder<AtendimentoProcedimento> b)
    {
        b.ToTable("AtendimentoProcedimentos");
        b.HasKey(ap => new { ap.AtendimentoId, ap.ProcedimentoId });
        b.HasOne(ap => ap.Procedimento).WithMany().HasForeignKey(ap => ap.ProcedimentoId);
    }
}

public class AplicacaoVacinaConfiguration : IEntityTypeConfiguration<AplicacaoVacina>
{
    public void Configure(EntityTypeBuilder<AplicacaoVacina> b)
    {
        b.ToTable("AplicacoesVacina");
        b.HasOne(av => av.Vacina).WithMany().HasForeignKey(av => av.VacinaId);
        b.HasOne(av => av.Animal).WithMany().HasForeignKey(av => av.AnimalId);
        // Mesma dose não pode ser registrada duas vezes para o mesmo animal (RN09).
        b.HasIndex(av => new { av.AnimalId, av.VacinaId, av.NumeroDose }).IsUnique();
    }
}

public class LancamentoFinanceiroConfiguration : IEntityTypeConfiguration<LancamentoFinanceiro>
{
    public void Configure(EntityTypeBuilder<LancamentoFinanceiro> b)
    {
        b.ToTable("LancamentosFinanceiros");
        b.Property<byte[]>("Versao").IsRowVersion(); // token de concorrência (RN13)
        b.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        // RN11: um único lançamento por atendimento, mesmo com requisições simultâneas.
        b.HasIndex(l => l.AtendimentoId).IsUnique();
        b.HasOne(l => l.Tutor).WithMany().HasForeignKey(l => l.TutorId);
        b.HasMany(l => l.Itens).WithOne().HasForeignKey(i => i.LancamentoFinanceiroId);
        b.HasMany(l => l.Pagamentos).WithOne(p => p.LancamentoFinanceiro).HasForeignKey(p => p.LancamentoFinanceiroId);
        b.Ignore(l => l.ValorPago);
        b.Ignore(l => l.SaldoDevedor);
    }
}

public class ItemLancamentoConfiguration : IEntityTypeConfiguration<ItemLancamento>
{
    public void Configure(EntityTypeBuilder<ItemLancamento> b)
    {
        b.ToTable("ItensLancamento");
        b.Property(i => i.Origem).HasConversion<string>().HasMaxLength(20);
        b.Ignore(i => i.Subtotal);
    }
}

public class PagamentoConfiguration : IEntityTypeConfiguration<Pagamento>
{
    public void Configure(EntityTypeBuilder<Pagamento> b)
    {
        b.ToTable("Pagamentos");
        b.Property(p => p.Forma).HasConversion<string>().HasMaxLength(20);
    }
}
