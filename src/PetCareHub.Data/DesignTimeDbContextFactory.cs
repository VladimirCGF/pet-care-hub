using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PetCareHub.Data;

/// <summary>
/// Usada apenas pelas ferramentas do EF (dotnet ef migrations add / database update) quando o projeto
/// de inicialização não fornece o contexto. A connection string vem da variável de ambiente
/// PETCAREHUB_CONNECTION; o valor padrão aponta para o SQL Server local com autenticação do Windows.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PetCareHubDbContext>
{
    public PetCareHubDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("PETCAREHUB_CONNECTION")
                 ?? "Server=localhost;Database=PetCareHub;Trusted_Connection=True;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<PetCareHubDbContext>().UseSqlServer(cs).Options;
        return new PetCareHubDbContext(options);
    }
}
