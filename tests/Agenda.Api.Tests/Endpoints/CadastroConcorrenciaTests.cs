using System.Net;
using System.Net.Http.Json;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class CadastroConcorrenciaTests
{
    [Fact]
    public async Task CadastrarMesmoEmail_Simultaneamente_DeveSalvarUmaConta()
    {
        using var factory = new AgendaApiConcorrenciaFactory();
        factory.InicializarBanco();

        var opcoes = new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        };

        using var primeiroClient = factory.CreateClient(opcoes);
        using var segundoClient = factory.CreateClient(opcoes);

        var primeiroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "duplicada@example.test",
            Senha = "Primeira123!"
        };

        var segundoRequest = new CadastroRequest
        {
            Nome = "Maria",
            Email = "DUPLICADA@example.test",
            Senha = "Segunda123!"
        };

        var sinalDeInicio = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var primeiraTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await primeiroClient.PostAsJsonAsync(
                "/api/auth/cadastro",
                primeiroRequest);
        });

        var segundaTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await segundoClient.PostAsJsonAsync(
                "/api/auth/cadastro",
                segundoRequest);
        });

        sinalDeInicio.SetResult(true);

        var respostas = await Task.WhenAll(
            primeiraTarefa,
            segundaTarefa);

        using var primeiraResposta = respostas[0];
        using var segundaResposta = respostas[1];

        var respostaVencedora = Assert.Single(
            respostas,
            resposta => resposta.StatusCode == HttpStatusCode.Created);

        var respostaConflito = Assert.Single(
            respostas,
            resposta => resposta.StatusCode == HttpStatusCode.Conflict);

        var cadastroVencedor = await respostaVencedora.Content
            .ReadFromJsonAsync<CadastroResponse>();

        Assert.NotNull(cadastroVencedor);

        var problema = await respostaConflito.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problema);
        Assert.Equal("Este e-mail já está cadastrado.", problema.Detail);

        var requestVencedor =
            primeiraResposta.StatusCode == HttpStatusCode.Created
                ? primeiroRequest
                : segundoRequest;

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var profissionais = await contexto.Profissionais
            .AsNoTracking()
            .ToListAsync();

        var profissional = Assert.Single(profissionais);

        Assert.Equal(cadastroVencedor.Id, profissional.Id);
        Assert.Equal(requestVencedor.Nome, profissional.Nome);
        Assert.Equal("duplicada@example.test", profissional.Email);
        Assert.Equal(profissional.Email, cadastroVencedor.Email);
        Assert.NotEqual(requestVencedor.Senha, profissional.SenhaHash);

        var passwordHasher = escopo.ServiceProvider
            .GetRequiredService<IPasswordHasher<Profissional>>();

        var verificacao = passwordHasher.VerifyHashedPassword(
            profissional,
            profissional.SenhaHash,
            requestVencedor.Senha);

        Assert.Equal(PasswordVerificationResult.Success, verificacao);
    }
}