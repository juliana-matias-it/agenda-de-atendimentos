using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Clientes;
using Agenda.Api.DTOs.Expediente;
using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class AgendamentoConcorrenciaTests
{
    [Fact]
    public async Task CriarAgendamentos_Simultaneos_DeveSalvarApenasUm()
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

        // Cadastrar a profissional.
        var cadastro = new CadastroRequest
        {
            Nome = "Profissional Teste",
            Email = "concorrencia@example.test",
            Senha = "Teste123!"
        };

        using var respostaCadastro = await primeiroClient.PostAsJsonAsync(
            "/api/auth/cadastro",
            cadastro);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        // Fazer login.
        var login = new LoginRequest
        {
            Email = cadastro.Email,
            Senha = cadastro.Senha
        };

        using var respostaLogin = await primeiroClient.PostAsJsonAsync(
            "/api/auth/login",
            login);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var loginResponse = await respostaLogin.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResponse);

        // Os dois clientes representam a mesma profissional.
        primeiroClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginResponse.Token);

        segundoClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginResponse.Token);

        // Definir expediente de terça-feira.
        var expediente = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaExpediente = await primeiroClient.PutAsJsonAsync(
            "/api/expediente/2",
            expediente);

        Assert.Equal(HttpStatusCode.OK, respostaExpediente.StatusCode);

        // Cadastrar a cliente.
        var clienteRequest = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000"
        };

        using var respostaCliente = await primeiroClient.PostAsJsonAsync(
            "/api/clientes",
            clienteRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCliente.StatusCode);

        var cliente = await respostaCliente.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);

        // Cadastrar o serviço.
        var servicoRequest = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m
        };

        using var respostaServico = await primeiroClient.PostAsJsonAsync(
            "/api/servicos",
            servicoRequest);

        Assert.Equal(HttpStatusCode.Created, respostaServico.StatusCode);

        var servico = await respostaServico.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(servico);

        // Preparar duas reservas para a mesma vaga.
        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        var primeiroRequest = new CriarAgendamentoRequest
        {
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = inicio
        };

        var segundoRequest = new CriarAgendamentoRequest
        {
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = inicio
        };

        // Liberar as duas tarefas a partir do mesmo sinal.
        var sinalDeInicio = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var primeiraTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await primeiroClient.PostAsJsonAsync(
                "/api/agendamentos",
                primeiroRequest);
        });

        var segundaTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await segundoClient.PostAsJsonAsync(
                "/api/agendamentos",
                segundoRequest);
        });

        sinalDeInicio.SetResult(true);

        var respostas = await Task.WhenAll(
            primeiraTarefa,
            segundaTarefa);

        using var primeiraResposta = respostas[0];
        using var segundaResposta = respostas[1];

        // A ordem das respostas pode variar.
        Assert.Single(
     respostas,
     resposta => resposta.StatusCode == HttpStatusCode.Created);

        Assert.Single(
            respostas,
            resposta => resposta.StatusCode == HttpStatusCode.Conflict);

        // Confirmar que somente uma reserva foi gravada.
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var agendamentos = await contexto.Agendamentos
            .AsNoTracking()
            .ToListAsync();

        var agendamento = Assert.Single(agendamentos);

        Assert.Equal(cliente.Id, agendamento.ClienteId);
        Assert.Equal(servico.Id, agendamento.ServicoId);
        Assert.Equal(inicio, agendamento.Inicio);
        Assert.Equal(inicio.AddMinutes(60), agendamento.Fim);
        Assert.Equal(70m, agendamento.PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);
    }
}