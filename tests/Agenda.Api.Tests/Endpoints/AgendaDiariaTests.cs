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
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class AgendaDiariaTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    private int profissionalId;
    private int liaId;
    private int biaId;
    private int servicoId;

    public AgendaDiariaTests()
    {
        factory = new AgendaApiFactory();
        factory.InicializarBanco();

        client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    private async Task PrepararContaAsync(string email)
    {
        var cadastro = new CadastroRequest
        {
            Nome = "Profissional Teste",
            Email = email,
            Senha = "Teste123!"
        };

        using var respostaCadastro = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            cadastro);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var profissional = await respostaCadastro.Content
            .ReadFromJsonAsync<CadastroResponse>();

        Assert.NotNull(profissional);

        profissionalId = profissional.Id;

        using var respostaLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest
            {
                Email = email,
                Senha = cadastro.Senha
            });

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var login = await respostaLogin.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);

        liaId = await CadastrarClienteAsync("Lia");
        biaId = await CadastrarClienteAsync("Bia");

        using var respostaServico = await client.PostAsJsonAsync(
            "/api/servicos",
            new ServicoRequest
            {
                Nome = "Pé e mão",
                DuracaoMinutos = 60,
                Preco = 70m
            });

        Assert.Equal(HttpStatusCode.Created, respostaServico.StatusCode);

        var servico = await respostaServico.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(servico);

        servicoId = servico.Id;

        using var respostaExpediente = await client.PutAsJsonAsync(
            "/api/expediente/2",
            new ExpedienteRequest
            {
                Inicio = new TimeOnly(9, 0),
                Fim = new TimeOnly(18, 0)
            });

        Assert.Equal(HttpStatusCode.OK, respostaExpediente.StatusCode);
    }

    private async Task<int> CadastrarClienteAsync(string nome)
    {
        using var resposta = await client.PostAsJsonAsync(
            "/api/clientes",
            new ClienteRequest
            {
                Nome = nome,
                Telefone = "(51) 99999-0000"
            });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var cliente = await resposta.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);

        return cliente.Id;
    }

    private async Task<AgendamentoResponse> CriarAgendamentoAsync(
        int clienteId,
        DateTime inicio)
    {
        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            new CriarAgendamentoRequest
            {
                ClienteId = clienteId,
                ServicoId = servicoId,
                Inicio = inicio
            });

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var agendamento = await resposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(agendamento);

        return agendamento;
    }

    private async Task<int> InserirAgendamentoAsync(
        DateTime inicio,
        StatusAgendamento status,
        int duracaoMinutos = 60)
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteId = liaId,
            ServicoId = servicoId,
            Inicio = inicio,
            Fim = inicio.AddMinutes(duracaoMinutos),
            PrecoAplicado = 70m,
            Status = status
        };

        contexto.Agendamentos.Add(agendamento);
        await contexto.SaveChangesAsync();

        return agendamento.Id;
    }

    private async Task<List<AgendamentoResponse>> ConsultarAgendaAsync(
        string data)
    {
        using var resposta = await client.GetAsync(
            $"/api/agendamentos?data={data}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var agenda = await resposta.Content
            .ReadFromJsonAsync<List<AgendamentoResponse>>();

        Assert.NotNull(agenda);

        return agenda;
    }

    [Fact]
    public async Task ConsultarDiaVazio_DeveRetornarListaVazia()
    {
        await PrepararContaAsync("ana@example.test");

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        Assert.Empty(agenda);
    }

    [Fact]
    public async Task ConsultarAgenda_DeveOrdenarPorInicioEMostrarNomes()
    {
        await PrepararContaAsync("ana@example.test");

        var atendimentoBia = await CriarAgendamentoAsync(
            biaId,
            new DateTime(2026, 12, 22, 16, 0, 0));

        var atendimentoLia = await CriarAgendamentoAsync(
            liaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        Assert.Equal(2, agenda.Count);

        Assert.Equal(atendimentoLia.Id, agenda[0].Id);
        Assert.Equal(liaId, agenda[0].ClienteId);
        Assert.Equal("Lia", agenda[0].NomeCliente);
        Assert.Equal(servicoId, agenda[0].ServicoId);
        Assert.Equal("Pé e mão", agenda[0].NomeServico);

        Assert.Equal(
            new DateTime(2026, 12, 22, 10, 0, 0),
            agenda[0].Inicio);

        Assert.Equal(
            new DateTime(2026, 12, 22, 11, 0, 0),
            agenda[0].Fim);

        Assert.Equal(70m, agenda[0].PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, agenda[0].Status);

        Assert.Equal(atendimentoBia.Id, agenda[1].Id);
        Assert.Equal(biaId, agenda[1].ClienteId);
        Assert.Equal("Bia", agenda[1].NomeCliente);
        Assert.Equal("Pé e mão", agenda[1].NomeServico);

        Assert.Equal(
            new DateTime(2026, 12, 22, 16, 0, 0),
            agenda[1].Inicio);

        Assert.Equal(
            new DateTime(2026, 12, 22, 17, 0, 0),
            agenda[1].Fim);
    }

    [Fact]
    public async Task ConsultarAgenda_DeveExcluirAgendamentosDeOutraData()
    {
        await PrepararContaAsync("ana@example.test");

        var esperado = await CriarAgendamentoAsync(
            liaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        await CriarAgendamentoAsync(
            biaId,
            new DateTime(2026, 12, 29, 10, 0, 0));

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        var atendimento = Assert.Single(agenda);

        Assert.Equal(esperado.Id, atendimento.Id);
        Assert.Equal(
            new DateTime(2026, 12, 22),
            atendimento.Inicio.Date);
    }

    [Fact]
    public async Task ConsultarAgenda_DeveIncluirTodosOsStatus()
    {
        await PrepararContaAsync("ana@example.test");

        var statusEsperados = new[]
        {
            StatusAgendamento.Agendado,
            StatusAgendamento.Concluido,
            StatusAgendamento.Cancelado,
            StatusAgendamento.Faltou
        };

        for (var indice = 0; indice < statusEsperados.Length; indice++)
        {
            await InserirAgendamentoAsync(
                new DateTime(2026, 12, 22, 9 + indice, 0, 0),
                statusEsperados[indice]);
        }

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        Assert.Equal(4, agenda.Count);

        for (var indice = 0; indice < statusEsperados.Length; indice++)
        {
            Assert.Equal(statusEsperados[indice], agenda[indice].Status);
            Assert.Equal("Lia", agenda[indice].NomeCliente);
            Assert.Equal("Pé e mão", agenda[indice].NomeServico);
        }
    }

    [Fact]
    public async Task ConsultarAgenda_DeveMostrarCanceladoAposPatch()
    {
        await PrepararContaAsync("ana@example.test");

        var original = await CriarAgendamentoAsync(
            liaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        using var respostaStatus = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{original.Id}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Cancelado
            });

        Assert.Equal(HttpStatusCode.OK, respostaStatus.StatusCode);

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        var atendimento = Assert.Single(agenda);

        Assert.Equal(original.Id, atendimento.Id);
        Assert.Equal(StatusAgendamento.Cancelado, atendimento.Status);
        Assert.Equal(original.Inicio, atendimento.Inicio);
        Assert.Equal(original.Fim, atendimento.Fim);
    }

    [Fact]
    public async Task ConsultarAgenda_DeveMostrarApenasDadosDaContaAutenticada()
    {
        await PrepararContaAsync("conta.a@example.test");

        var autorizacaoContaA = client.DefaultRequestHeaders.Authorization;

        var atendimentoContaA = await CriarAgendamentoAsync(
            liaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        await PrepararContaAsync("conta.b@example.test");

        var atendimentoContaB = await CriarAgendamentoAsync(
            biaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        var agendaContaB = await ConsultarAgendaAsync("2026-12-22");

        var registroContaB = Assert.Single(agendaContaB);

        Assert.Equal(atendimentoContaB.Id, registroContaB.Id);
        Assert.Equal("Bia", registroContaB.NomeCliente);

        client.DefaultRequestHeaders.Authorization = autorizacaoContaA;

        var agendaContaA = await ConsultarAgendaAsync("2026-12-22");

        var registroContaA = Assert.Single(agendaContaA);

        Assert.Equal(atendimentoContaA.Id, registroContaA.Id);
        Assert.Equal("Lia", registroContaA.NomeCliente);
    }

    [Fact]
    public async Task ConsultarAgenda_AposEditarServico_DevePreservarFimHistorico()
    {
        await PrepararContaAsync("ana@example.test");

        var original = await CriarAgendamentoAsync(
            liaId,
            new DateTime(2026, 12, 22, 10, 0, 0));

        using var respostaAlteracao = await client.PutAsJsonAsync(
            $"/api/servicos/{servicoId}",
            new ServicoRequest
            {
                Nome = "Pé e mão atualizado",
                DuracaoMinutos = 75,
                Preco = 80m
            });

        Assert.Equal(HttpStatusCode.OK, respostaAlteracao.StatusCode);

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        var atendimento = Assert.Single(agenda);

        Assert.Equal(original.Id, atendimento.Id);
        Assert.Equal(original.Inicio, atendimento.Inicio);

        Assert.Equal(
            new DateTime(2026, 12, 22, 11, 0, 0),
            atendimento.Fim);

        Assert.Equal(70m, atendimento.PrecoAplicado);

        // O nome é consultado no cadastro atual.
        // O fim e o preço aplicado vêm do agendamento.
        Assert.Equal("Pé e mão atualizado", atendimento.NomeServico);
    }

    [Fact]
    public async Task ConsultarAgenda_DeveRespeitarLimitesDoDia()
    {
        await PrepararContaAsync("ana@example.test");

        // Dados históricos preparados diretamente no banco para
        // testar o filtro da consulta, sem depender do expediente atual.
        await InserirAgendamentoAsync(
            new DateTime(2026, 12, 21, 23, 0, 0),
            StatusAgendamento.Agendado,
            30);

        var inicioDoDiaId = await InserirAgendamentoAsync(
            new DateTime(2026, 12, 22, 0, 0, 0),
            StatusAgendamento.Agendado,
            30);

        var fimDoDiaId = await InserirAgendamentoAsync(
            new DateTime(2026, 12, 22, 23, 0, 0),
            StatusAgendamento.Agendado,
            30);

        await InserirAgendamentoAsync(
            new DateTime(2026, 12, 23, 0, 0, 0),
            StatusAgendamento.Agendado,
            30);

        var agenda = await ConsultarAgendaAsync("2026-12-22");

        Assert.Equal(2, agenda.Count);
        Assert.Equal(inicioDoDiaId, agenda[0].Id);
        Assert.Equal(fimDoDiaId, agenda[1].Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?data=")]
    [InlineData("?data=22/12/2026")]
    [InlineData("?data=2026-2-3")]
    [InlineData("?data=2026-02-30")]
    [InlineData("?data=abc")]
    [InlineData("?data=2026-12-22T00:00:00")]
    public async Task ConsultarAgenda_ComDataInvalidaOuAusente_DeveRetornar400(
        string parametros)
    {
        await PrepararContaAsync("ana@example.test");

        using var resposta = await client.GetAsync(
            $"/api/agendamentos{parametros}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problema);
        Assert.True(problema.Errors.ContainsKey("data"));
    }

    [Fact]
    public async Task ConsultarAgenda_ComDataSemProximoDia_DeveRetornar400()
    {
        await PrepararContaAsync("ana@example.test");

        using var resposta = await client.GetAsync(
            "/api/agendamentos?data=9999-12-31");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task ConsultarAgenda_SemToken_DeveRetornar401()
    {
        using var resposta = await client.GetAsync(
            "/api/agendamentos?data=2026-12-22");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }
}