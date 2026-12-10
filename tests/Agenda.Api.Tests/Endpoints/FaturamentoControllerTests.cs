using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Faturamento;
using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class FaturamentoControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    private int profissionalId;
    private int clienteId;
    private int servicoId;

    public FaturamentoControllerTests()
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

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var cliente = new Cliente
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000",
            ProfissionalId = profissionalId
        };

        var servico = new Servico
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m,
            ProfissionalId = profissionalId
        };

        contexto.Clientes.Add(cliente);
        contexto.Servicos.Add(servico);

        await contexto.SaveChangesAsync();

        clienteId = cliente.Id;
        servicoId = servico.Id;
    }

    private async Task<int> InserirAgendamentoAsync(
        DateTime inicio,
        decimal preco,
        StatusAgendamento status)
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteId = clienteId,
            ServicoId = servicoId,
            Inicio = inicio,
            Fim = inicio.AddMinutes(60),
            PrecoAplicado = preco,
            Status = status
        };

        contexto.Agendamentos.Add(agendamento);
        await contexto.SaveChangesAsync();

        return agendamento.Id;
    }

    private async Task<FaturamentoResponse> ConsultarAsync(
        int ano,
        int mes)
    {
        using var resposta = await client.GetAsync(
            $"/api/faturamento?ano={ano}&mes={mes}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var faturamento = await resposta.Content
            .ReadFromJsonAsync<FaturamentoResponse>();

        Assert.NotNull(faturamento);
        Assert.Equal(ano, faturamento.Ano);
        Assert.Equal(mes, faturamento.Mes);

        return faturamento;
    }

    [Fact]
    public async Task ConsultarFaturamento_DeveSomarSomenteConcluidosDoMes()
    {
        await PrepararContaAsync("ana@example.test");

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            80m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 4, 9, 0, 0),
            80m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 5, 9, 0, 0),
            120m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 6, 9, 0, 0),
            500m,
            StatusAgendamento.Agendado);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 7, 9, 0, 0),
            500m,
            StatusAgendamento.Cancelado);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 8, 9, 0, 0),
            500m,
            StatusAgendamento.Faltou);

        await InserirAgendamentoAsync(
            new DateTime(2026, 10, 15, 9, 0, 0),
            900m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 12, 15, 9, 0, 0),
            900m,
            StatusAgendamento.Concluido);

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(3, faturamento.Quantidade);
        Assert.Equal(280m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_SemAgendamentos_DeveRetornarZeros()
    {
        await PrepararContaAsync("ana@example.test");

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(0, faturamento.Quantidade);
        Assert.Equal(0m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_SemConcluidos_DeveRetornarZeros()
    {
        await PrepararContaAsync("ana@example.test");

        var statusNaoFaturados = new[]
        {
            StatusAgendamento.Agendado,
            StatusAgendamento.Cancelado,
            StatusAgendamento.Faltou
        };

        for (var indice = 0; indice < statusNaoFaturados.Length; indice++)
        {
            await InserirAgendamentoAsync(
                new DateTime(2026, 11, 3, 9 + indice, 0, 0),
                70m,
                statusNaoFaturados[indice]);
        }

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(0, faturamento.Quantidade);
        Assert.Equal(0m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_DevePreservarCentavos()
    {
        await PrepararContaAsync("ana@example.test");

        var primeiroPreco = decimal.Parse(
            "80.10",
            CultureInfo.InvariantCulture);

        var segundoPreco = decimal.Parse(
            "0.20",
            CultureInfo.InvariantCulture);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            primeiroPreco,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 10, 0, 0),
            segundoPreco,
            StatusAgendamento.Concluido);

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(2, faturamento.Quantidade);
        Assert.Equal(80.30m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_ComConcluidoGratuito_DeveContarAtendimento()
    {
        await PrepararContaAsync("ana@example.test");

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            0m,
            StatusAgendamento.Concluido);

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(1, faturamento.Quantidade);
        Assert.Equal(0m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_DeveSepararDezembroEJaneiro()
    {
        await PrepararContaAsync("ana@example.test");

        await InserirAgendamentoAsync(
            new DateTime(2026, 12, 1, 0, 0, 0),
            80m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2026, 12, 31, 22, 0, 0),
            120m,
            StatusAgendamento.Concluido);

        await InserirAgendamentoAsync(
            new DateTime(2027, 1, 1, 0, 0, 0),
            50m,
            StatusAgendamento.Concluido);

        var dezembro = await ConsultarAsync(2026, 12);
        var janeiro = await ConsultarAsync(2027, 1);

        Assert.Equal(2, dezembro.Quantidade);
        Assert.Equal(200m, dezembro.Total);

        Assert.Equal(1, janeiro.Quantidade);
        Assert.Equal(50m, janeiro.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_AposAlterarServico_DeveUsarPrecoHistorico()
    {
        await PrepararContaAsync("ana@example.test");

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            70m,
            StatusAgendamento.Concluido);

        using var respostaAlteracao = await client.PutAsJsonAsync(
            $"/api/servicos/{servicoId}",
            new ServicoRequest
            {
                Nome = "Pé e mão",
                DuracaoMinutos = 75,
                Preco = 80m
            });

        Assert.Equal(HttpStatusCode.OK, respostaAlteracao.StatusCode);

        var faturamento = await ConsultarAsync(2026, 11);

        Assert.Equal(1, faturamento.Quantidade);
        Assert.Equal(70m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_DeveIsolarAsContas()
    {
        await PrepararContaAsync("conta.a@example.test");

        var autorizacaoContaA = client.DefaultRequestHeaders.Authorization;

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            80m,
            StatusAgendamento.Concluido);

        await PrepararContaAsync("conta.b@example.test");

        await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            500m,
            StatusAgendamento.Concluido);

        var faturamentoContaB = await ConsultarAsync(2026, 11);

        Assert.Equal(1, faturamentoContaB.Quantidade);
        Assert.Equal(500m, faturamentoContaB.Total);

        client.DefaultRequestHeaders.Authorization = autorizacaoContaA;

        var faturamentoContaA = await ConsultarAsync(2026, 11);

        Assert.Equal(1, faturamentoContaA.Quantidade);
        Assert.Equal(80m, faturamentoContaA.Total);
    }

    [Fact]
    public async Task ConcluirAgendamento_DeveIncluiLoNoMesDoInicio()
    {
        await PrepararContaAsync("ana@example.test");

        var agendamentoId = await InserirAgendamentoAsync(
            new DateTime(2026, 11, 3, 9, 0, 0),
            70m,
            StatusAgendamento.Agendado);

        var antes = await ConsultarAsync(2026, 11);

        Assert.Equal(0, antes.Quantidade);
        Assert.Equal(0m, antes.Total);

        using var respostaStatus = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{agendamentoId}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Concluido
            });

        Assert.Equal(HttpStatusCode.OK, respostaStatus.StatusCode);

        var depois = await ConsultarAsync(2026, 11);

        Assert.Equal(1, depois.Quantidade);
        Assert.Equal(70m, depois.Total);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?ano=2026")]
    [InlineData("?mes=11")]
    [InlineData("?ano=0&mes=11")]
    [InlineData("?ano=-1&mes=11")]
    [InlineData("?ano=10000&mes=11")]
    [InlineData("?ano=2026&mes=0")]
    [InlineData("?ano=2026&mes=-1")]
    [InlineData("?ano=2026&mes=13")]
    [InlineData("?ano=9999&mes=12")]
    [InlineData("?ano=abc&mes=11")]
    [InlineData("?ano=2026&mes=abc")]
    public async Task ConsultarFaturamento_ComPeriodoInvalido_DeveRetornar400(
        string parametros)
    {
        await PrepararContaAsync("ana@example.test");

        using var resposta = await client.GetAsync(
            $"/api/faturamento{parametros}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(9999, 11)]
    public async Task ConsultarFaturamento_NosLimitesValidos_DeveRetornar200(
        int ano,
        int mes)
    {
        await PrepararContaAsync("ana@example.test");

        var faturamento = await ConsultarAsync(ano, mes);

        Assert.Equal(0, faturamento.Quantidade);
        Assert.Equal(0m, faturamento.Total);
    }

    [Fact]
    public async Task ConsultarFaturamento_SemToken_DeveRetornar401()
    {
        using var resposta = await client.GetAsync(
            "/api/faturamento?ano=2026&mes=11");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }
}