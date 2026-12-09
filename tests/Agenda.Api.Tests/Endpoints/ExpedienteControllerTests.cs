using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Expediente;
using Agenda.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class ExpedienteControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    public ExpedienteControllerTests()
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

    private async Task AutenticarAsync(string email)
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

        var login = new LoginRequest
        {
            Email = email,
            Senha = cadastro.Senha
        };

        using var respostaLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            login);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var resposta = await respostaLogin.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(resposta);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", resposta.Token);
    }

    [Fact]
    public async Task SalvarExpediente_AoAtualizarMesmoDia_DeveManterUmRegistro()
    {
        await AutenticarAsync("ana@example.test");

        var primeiroRequest = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var primeiraResposta = await client.PutAsJsonAsync(
            "/api/expediente/1",
            primeiroRequest);

        Assert.Equal(HttpStatusCode.OK, primeiraResposta.StatusCode);

        var primeiroExpediente = await primeiraResposta.Content
            .ReadFromJsonAsync<ExpedienteResponse>();

        Assert.NotNull(primeiroExpediente);
        Assert.Equal(1, primeiroExpediente.DiaDaSemana);
        Assert.Equal(new TimeOnly(9, 0), primeiroExpediente.Inicio);
        Assert.Equal(new TimeOnly(12, 0), primeiroExpediente.Fim);

        var atualizacaoRequest = new ExpedienteRequest
        {
            Inicio = new TimeOnly(8, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaAtualizacao = await client.PutAsJsonAsync(
            "/api/expediente/1",
            atualizacaoRequest);

        Assert.Equal(HttpStatusCode.OK, respostaAtualizacao.StatusCode);

        var expedienteAtualizado = await respostaAtualizacao.Content
            .ReadFromJsonAsync<ExpedienteResponse>();

        Assert.NotNull(expedienteAtualizado);
        Assert.Equal(1, expedienteAtualizado.DiaDaSemana);
        Assert.Equal(new TimeOnly(8, 0), expedienteAtualizado.Inicio);
        Assert.Equal(new TimeOnly(12, 0), expedienteAtualizado.Fim);

        using var respostaConsulta = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var expedientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(expedientes);

        var expedienteSalvo = Assert.Single(expedientes);

        Assert.Equal(1, expedienteSalvo.DiaDaSemana);
        Assert.Equal(new TimeOnly(8, 0), expedienteSalvo.Inicio);
        Assert.Equal(new TimeOnly(12, 0), expedienteSalvo.Fim);
    }

    [Fact]
    public async Task RemoverExpediente_Existente_DeveRetornar204EDeixarListaVazia()
    {
        await AutenticarAsync("ana@example.test");

        var request = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaCadastro = await client.PutAsJsonAsync(
            "/api/expediente/1",
            request);

        Assert.Equal(HttpStatusCode.OK, respostaCadastro.StatusCode);

        using var respostaRemocao = await client.DeleteAsync(
            "/api/expediente/1");

        Assert.Equal(HttpStatusCode.NoContent, respostaRemocao.StatusCode);

        using var respostaConsulta = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var expedientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(expedientes);
        Assert.Empty(expedientes);

        using var segundaRemocao = await client.DeleteAsync(
            "/api/expediente/1");

        Assert.Equal(HttpStatusCode.NotFound, segundaRemocao.StatusCode);
    }

    [Theory]
    [InlineData(-1, "09:00:00", "12:00:00")]
    [InlineData(7, "09:00:00", "12:00:00")]
    [InlineData(1, "09:00:00", "09:00:00")]
    [InlineData(1, "12:00:00", "09:00:00")]
    public async Task SalvarExpediente_ComDadosInvalidos_DeveRetornar400(
        int dia,
        string inicio,
        string fim)
    {
        await AutenticarAsync("ana@example.test");

        var request = new ExpedienteRequest
        {
            Inicio = TimeOnly.Parse(inicio),
            Fim = TimeOnly.Parse(fim)
        };

        using var resposta = await client.PutAsJsonAsync(
            $"/api/expediente/{dia}",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var respostaConsulta = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var expedientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(expedientes);
        Assert.Empty(expedientes);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"fim\":\"12:00:00\"}")]
    [InlineData("{\"inicio\":\"09:00:00\"}")]
    [InlineData("{\"inicio\":null,\"fim\":\"12:00:00\"}")]
    [InlineData("{\"inicio\":\"09:00:00\",\"fim\":null}")]
    public async Task SalvarExpediente_ComHorarioAusente_DeveRetornar400(
        string json)
    {
        await AutenticarAsync("ana@example.test");

        using var conteudo = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var resposta = await client.PutAsync(
            "/api/expediente/1",
            conteudo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public async Task RemoverExpediente_ComDiaInvalido_DeveRetornar400(int dia)
    {
        await AutenticarAsync("ana@example.test");

        using var resposta = await client.DeleteAsync(
            $"/api/expediente/{dia}");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task AcessarExpediente_SemToken_DeveRetornar401()
    {
        using var respostaConsulta = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            respostaConsulta.StatusCode);

        var request = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaCadastro = await client.PutAsJsonAsync(
            "/api/expediente/1",
            request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            respostaCadastro.StatusCode);

        using var respostaRemocao = await client.DeleteAsync(
            "/api/expediente/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            respostaRemocao.StatusCode);
    }

    [Fact]
    public async Task Expediente_DeOutraProfissional_DevePermanecerIsolado()
    {
        await AutenticarAsync("conta.a@example.test");

        var autorizacaoContaA = client.DefaultRequestHeaders.Authorization;

        var requestContaA = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaContaA = await client.PutAsJsonAsync(
            "/api/expediente/1",
            requestContaA);

        Assert.Equal(HttpStatusCode.OK, respostaContaA.StatusCode);

        await AutenticarAsync("conta.b@example.test");

        using var consultaContaB = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, consultaContaB.StatusCode);

        var expedientesContaB = await consultaContaB.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(expedientesContaB);
        Assert.Empty(expedientesContaB);

        using var remocaoContaB = await client.DeleteAsync(
            "/api/expediente/1");

        Assert.Equal(HttpStatusCode.NotFound, remocaoContaB.StatusCode);

        var requestContaB = new ExpedienteRequest
        {
            Inicio = new TimeOnly(14, 0),
            Fim = new TimeOnly(18, 0)
        };

        using var cadastroContaB = await client.PutAsJsonAsync(
            "/api/expediente/1",
            requestContaB);

        Assert.Equal(HttpStatusCode.OK, cadastroContaB.StatusCode);

        using var novaConsultaContaB = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, novaConsultaContaB.StatusCode);

        var novosExpedientesContaB = await novaConsultaContaB.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(novosExpedientesContaB);

        var expedienteContaB = Assert.Single(novosExpedientesContaB);

        Assert.Equal(1, expedienteContaB.DiaDaSemana);
        Assert.Equal(new TimeOnly(14, 0), expedienteContaB.Inicio);
        Assert.Equal(new TimeOnly(18, 0), expedienteContaB.Fim);

        client.DefaultRequestHeaders.Authorization = autorizacaoContaA;

        using var consultaContaA = await client.GetAsync(
            "/api/expediente");

        Assert.Equal(HttpStatusCode.OK, consultaContaA.StatusCode);

        var expedientesContaA = await consultaContaA.Content
            .ReadFromJsonAsync<List<ExpedienteResponse>>();

        Assert.NotNull(expedientesContaA);

        var expedienteContaA = Assert.Single(expedientesContaA);

        Assert.Equal(1, expedienteContaA.DiaDaSemana);
        Assert.Equal(new TimeOnly(9, 0), expedienteContaA.Inicio);
        Assert.Equal(new TimeOnly(12, 0), expedienteContaA.Fim);
    }

    [Fact]
    public async Task AlterarERemoverExpediente_DevePreservarAgendamento()
    {
        await AutenticarAsync("ana@example.test");

        var request = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaCadastro = await client.PutAsJsonAsync(
            "/api/expediente/1",
            request);

        Assert.Equal(HttpStatusCode.OK, respostaCadastro.StatusCode);

        var inicioAgendamento = new DateTime(2026, 12, 14, 10, 0, 0);
        var fimAgendamento = inicioAgendamento.AddHours(1);

        int agendamentoId;

        using (var escopo = factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider
                .GetRequiredService<AgendaDbContext>();

            var profissional = await contexto.Profissionais
                .SingleAsync(item => item.Email == "ana@example.test");

            var cliente = new Cliente
            {
                Nome = "Cliente Fictícia",
                Telefone = "51999990000",
                ProfissionalId = profissional.Id
            };

            var servico = new Servico
            {
                Nome = "Pé e mão",
                DuracaoMinutos = 60,
                Preco = 70m,
                ProfissionalId = profissional.Id
            };

            contexto.Clientes.Add(cliente);
            contexto.Servicos.Add(servico);
            await contexto.SaveChangesAsync();

            var agendamento = new Agendamento
            {
                ProfissionalId = profissional.Id,
                ClienteId = cliente.Id,
                ServicoId = servico.Id,
                Inicio = inicioAgendamento,
                Fim = fimAgendamento,
                PrecoAplicado = 70m,
                Status = StatusAgendamento.Agendado
            };

            contexto.Agendamentos.Add(agendamento);
            await contexto.SaveChangesAsync();

            agendamentoId = agendamento.Id;
        }

        var atualizacao = new ExpedienteRequest
        {
            Inicio = new TimeOnly(14, 0),
            Fim = new TimeOnly(18, 0)
        };

        using var respostaAtualizacao = await client.PutAsJsonAsync(
            "/api/expediente/1",
            atualizacao);

        Assert.Equal(HttpStatusCode.OK, respostaAtualizacao.StatusCode);

        using (var escopo = factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider
                .GetRequiredService<AgendaDbContext>();

            var agendamento = await contexto.Agendamentos
                .AsNoTracking()
                .SingleAsync(item => item.Id == agendamentoId);

            Assert.Equal(inicioAgendamento, agendamento.Inicio);
            Assert.Equal(fimAgendamento, agendamento.Fim);
            Assert.Equal(70m, agendamento.PrecoAplicado);
            Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);
        }

        using var respostaRemocao = await client.DeleteAsync(
            "/api/expediente/1");

        Assert.Equal(HttpStatusCode.NoContent, respostaRemocao.StatusCode);

        using (var escopo = factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider
                .GetRequiredService<AgendaDbContext>();

            var agendamento = await contexto.Agendamentos
                .AsNoTracking()
                .SingleAsync(item => item.Id == agendamentoId);

            Assert.Equal(inicioAgendamento, agendamento.Inicio);
            Assert.Equal(fimAgendamento, agendamento.Fim);
            Assert.Equal(70m, agendamento.PrecoAplicado);
            Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);
        }
    }
}