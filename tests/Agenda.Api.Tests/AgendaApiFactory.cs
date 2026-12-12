using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Agenda.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Agenda.Api.Tests;

public class AgendaApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection conexao;
    public AgendaApiFactory()
    {

        conexao = new SqliteConnection("Data Source=:memory:");
        conexao.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Chave fictícia, usada somente nos testes.
        var chaveTeste = Convert.ToBase64String(
            Enumerable.Range(1, 32)
                .Select(numero => (byte)numero)
                .ToArray());

        builder.UseSetting("Jwt:Chave", chaveTeste);
        builder.UseSetting("Jwt:Issuer", "Agenda.Api.Testes");
        builder.UseSetting("Jwt:Audience", "Agenda.Cliente.Testes");
        builder.UseSetting("Jwt:ExpiracaoMinutos", "60");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<AgendaDbContext>();
            services.RemoveAll<DbContextOptions<AgendaDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AgendaDbContext>>();
            services.AddDbContext<AgendaDbContext>(options =>
    options.UseSqlite(conexao));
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

        if (disposing)
        {
            conexao.Dispose();
        }
    }
}