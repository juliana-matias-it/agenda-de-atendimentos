using Agenda.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Agenda.Api.Tests;

public class AgendaApiConcorrenciaFactory : WebApplicationFactory<Program>
{
    private readonly string caminhoBanco;
    private readonly string conexaoBanco;

    public AgendaApiConcorrenciaFactory()
    {
        caminhoBanco = Path.Combine(
            Path.GetTempPath(),
            $"agenda-teste-{Guid.NewGuid():N}.db");

        conexaoBanco = new SqliteConnectionStringBuilder
        {
            DataSource = caminhoBanco,
            Pooling = false,
            DefaultTimeout = 30
        }.ToString();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var chaveTeste = Convert.ToBase64String(
            Enumerable.Range(1, 32)
                .Select(numero => (byte)numero)
                .ToArray());

        builder.UseSetting("Jwt:Chave", chaveTeste);
        builder.UseSetting("Jwt:Issuer", "Agenda.Api.Testes");
        builder.UseSetting("Jwt:Audience", "Agenda.Cliente.Testes");
        builder.UseSetting("Jwt:ExpiracaoMinutos", "60");
        builder.UseSetting(
            "ConnectionStrings:DefaultConnection",
            conexaoBanco);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<AgendaDbContext>();
            services.RemoveAll<DbContextOptions<AgendaDbContext>>();
            services.RemoveAll<
                IDbContextOptionsConfiguration<AgendaDbContext>>();

            services.AddDbContext<AgendaDbContext>(options =>
                options.UseSqlite(conexaoBanco));
        });
    }

    public void InicializarBanco()
    {
        using var escopo = Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        contexto.Database.Migrate();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && File.Exists(caminhoBanco))
        {
            File.Delete(caminhoBanco);
        }
    }
}