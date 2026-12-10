using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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

public class StatusAgendamentoTests : IDisposable
{
    private readonly AgendaApiConcorrenciaFactory factory;
    private readonly HttpClient client;

    private int clienteId;
    private int servicoId;

    public StatusAgendamentoTests()
    {
        factory = new AgendaApiConcorrenciaFactory();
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

        var login = new LoginRequest
        {
            Email = email,
            Senha = cadastro.Senha
        };

        using var respostaLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            login);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var autenticacao = await respostaLogin.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(autenticacao);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", autenticacao.Token);

        var clienteRequest = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000"
        };

        using var respostaCliente = await client.PostAsJsonAsync(
            "/api/clientes",
            clienteRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCliente.StatusCode);

        var cliente = await respostaCliente.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);

        clienteId = cliente.Id;

        var servicoRequest = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m
        };

        using var respostaServico = await client.PostAsJsonAsync(
            "/api/servicos",
            servicoRequest);

        Assert.Equal(HttpStatusCode.Created, respostaServico.StatusCode);

        var servico = await respostaServico.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(servico);

        servicoId = servico.Id;

        var expediente = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var respostaExpediente = await client.PutAsJsonAsync(
            "/api/expediente/2",
            expediente);

        Assert.Equal(HttpStatusCode.OK, respostaExpediente.StatusCode);
    }

    private async Task<AgendamentoResponse> CriarAgendamentoAsync(
        DateTime inicio)
    {
        var request = new CriarAgendamentoRequest
        {
            ClienteId = clienteId,
            ServicoId = servicoId,
            Inicio = inicio
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var agendamento = await resposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(agendamento);

        return agendamento;
    }

    [Theory]
    [InlineData(StatusAgendamento.Concluido)]
    [InlineData(StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Faltou)]
    public async Task AlterarStatus_ApartirDeAgendado_DeveRetornar200(
        StatusAgendamento novoStatus)
    {
        await PrepararContaAsync("ana@example.test");

        var original = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        var request = new AlterarStatusRequest
        {
            Status = novoStatus
        };

        using var resposta = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{original.Id}/status",
            request);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        using var documento = await resposta.Content
            .ReadFromJsonAsync<JsonDocument>();

        Assert.NotNull(documento);

        Assert.Equal(
            novoStatus.ToString(),
            documento.RootElement.GetProperty("status").GetString());

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.Equal(novoStatus, salvo.Status);
        Assert.Equal(original.ClienteId, salvo.ClienteId);
        Assert.Equal(original.ServicoId, salvo.ServicoId);
        Assert.Equal(original.Inicio, salvo.Inicio);
        Assert.Equal(original.Fim, salvo.Fim);
        Assert.Equal(original.PrecoAplicado, salvo.PrecoAplicado);
    }

    [Theory]
    [InlineData(StatusAgendamento.Concluido)]
    [InlineData(StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Faltou)]
    public async Task AlterarStatus_AposStatusFinal_DeveRetornar409(
        StatusAgendamento statusFinal)
    {
        await PrepararContaAsync("ana@example.test");

        var agendamento = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        using var primeiraResposta = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{agendamento.Id}/status",
            new AlterarStatusRequest
            {
                Status = statusFinal
            });

        Assert.Equal(HttpStatusCode.OK, primeiraResposta.StatusCode);

        var tentativas = new[]
        {
            StatusAgendamento.Agendado,
            StatusAgendamento.Concluido,
            StatusAgendamento.Cancelado,
            StatusAgendamento.Faltou
        };

        foreach (var status in tentativas)
        {
            using var resposta = await client.PatchAsJsonAsync(
                $"/api/agendamentos/{agendamento.Id}/status",
                new AlterarStatusRequest
                {
                    Status = status
                });

            Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        }

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamento.Id);

        Assert.Equal(statusFinal, salvo.Status);
    }

    [Fact]
    public async Task AlterarStatus_DeAgendadoParaAgendado_DeveRetornar409()
    {
        await PrepararContaAsync("ana@example.test");

        var agendamento = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        using var resposta = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{agendamento.Id}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Agendado
            });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamento.Id);

        Assert.Equal(StatusAgendamento.Agendado, salvo.Status);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"status\":null}")]
    [InlineData("{\"status\":\"Desconhecido\"}")]
    [InlineData("{\"status\":\"\"}")]
    [InlineData("{\"status\":0}")]
    [InlineData("{\"status\":1}")]
    [InlineData("{\"status\":2}")]
    [InlineData("{\"status\":3}")]
    [InlineData("{\"status\":99}")]
    public async Task AlterarStatus_ComEntradaInvalida_DeveRetornar400(
        string json)
    {
        await PrepararContaAsync("ana@example.test");

        var agendamento = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        using var conteudo = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var resposta = await client.PatchAsync(
            $"/api/agendamentos/{agendamento.Id}/status",
            conteudo);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamento.Id);

        Assert.Equal(StatusAgendamento.Agendado, salvo.Status);
    }

    [Fact]
    public async Task AlterarStatus_DeAgendamentoInexistente_DeveRetornar404()
    {
        await PrepararContaAsync("ana@example.test");

        using var resposta = await client.PatchAsJsonAsync(
            "/api/agendamentos/999/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Concluido
            });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task AlterarStatus_DeOutraConta_DeveRetornar404()
    {
        await PrepararContaAsync("conta.a@example.test");

        var agendamento = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        await PrepararContaAsync("conta.b@example.test");

        using var resposta = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{agendamento.Id}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Cancelado
            });

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamento.Id);

        Assert.Equal(StatusAgendamento.Agendado, salvo.Status);
    }

    [Fact]
    public async Task AlterarStatus_SemToken_DeveRetornar401()
    {
        using var resposta = await client.PatchAsJsonAsync(
            "/api/agendamentos/1/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Concluido
            });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Theory]
    [InlineData(StatusAgendamento.Cancelado, HttpStatusCode.Created)]
    [InlineData(StatusAgendamento.Faltou, HttpStatusCode.Conflict)]
    [InlineData(StatusAgendamento.Concluido, HttpStatusCode.Conflict)]
    public async Task AlterarStatus_DeveAtualizarOcupacaoDoIntervalo(
        StatusAgendamento status,
        HttpStatusCode resultadoEsperado)
    {
        await PrepararContaAsync("ana@example.test");

        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        var original = await CriarAgendamentoAsync(inicio);

        using var respostaStatus = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{original.Id}/status",
            new AlterarStatusRequest
            {
                Status = status
            });

        Assert.Equal(HttpStatusCode.OK, respostaStatus.StatusCode);

        using var respostaCliente = await client.PostAsJsonAsync(
            "/api/clientes",
            new ClienteRequest
            {
                Nome = "Outra Cliente",
                Telefone = "(51) 98888-0000"
            });

        Assert.Equal(HttpStatusCode.Created, respostaCliente.StatusCode);

        var outraCliente = await respostaCliente.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(outraCliente);

        using var respostaNovoAgendamento = await client.PostAsJsonAsync(
            "/api/agendamentos",
            new CriarAgendamentoRequest
            {
                ClienteId = outraCliente.Id,
                ServicoId = servicoId,
                Inicio = inicio
            });

        Assert.Equal(
            resultadoEsperado,
            respostaNovoAgendamento.StatusCode);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var originalSalvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.Equal(status, originalSalvo.Status);

        var quantidadeEsperada =
            status == StatusAgendamento.Cancelado ? 2 : 1;

        Assert.Equal(
            quantidadeEsperada,
            await contexto.Agendamentos.CountAsync());

        if (status == StatusAgendamento.Cancelado)
        {
            var novo = await contexto.Agendamentos
                .AsNoTracking()
                .SingleAsync(item => item.Id != original.Id);

            Assert.Equal(outraCliente.Id, novo.ClienteId);
            Assert.Equal(StatusAgendamento.Agendado, novo.Status);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Remarcar_DevePreservarOriginalCancelado(
        bool destinoOcupado)
    {
        await PrepararContaAsync("ana@example.test");

        var original = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        var novoInicio = new DateTime(2026, 12, 15, 11, 0, 0);

        if (destinoOcupado)
        {
            await CriarAgendamentoAsync(novoInicio);
        }

        using var respostaCancelamento = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{original.Id}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Cancelado
            });

        Assert.Equal(HttpStatusCode.OK, respostaCancelamento.StatusCode);

        using var respostaNovo = await client.PostAsJsonAsync(
            "/api/agendamentos",
            new CriarAgendamentoRequest
            {
                ClienteId = clienteId,
                ServicoId = servicoId,
                Inicio = novoInicio
            });

        var statusEsperado = destinoOcupado
            ? HttpStatusCode.Conflict
            : HttpStatusCode.Created;

        Assert.Equal(statusEsperado, respostaNovo.StatusCode);

        if (!destinoOcupado)
        {
            var novo = await respostaNovo.Content
                .ReadFromJsonAsync<AgendamentoResponse>();

            Assert.NotNull(novo);
            Assert.NotEqual(original.Id, novo.Id);
            Assert.Equal(StatusAgendamento.Agendado, novo.Status);
            Assert.Equal(novoInicio, novo.Inicio);
        }

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var originalSalvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.Equal(
            StatusAgendamento.Cancelado,
            originalSalvo.Status);

        Assert.Equal(original.Inicio, originalSalvo.Inicio);
        Assert.Equal(original.Fim, originalSalvo.Fim);

        // Sucesso: original cancelado + nova reserva.
        // Falha: original cancelado + reserva que já ocupava o destino.
        Assert.Equal(2, await contexto.Agendamentos.CountAsync());
    }

    [Theory]
    [InlineData(StatusAgendamento.Concluido, StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Concluido, StatusAgendamento.Concluido)]
    public async Task AlterarStatus_Simultaneamente_DevePermitirUmaUnicaMudanca(
        StatusAgendamento primeiroStatus,
        StatusAgendamento segundoStatus)
    {
        await PrepararContaAsync("ana@example.test");

        var agendamento = await CriarAgendamentoAsync(
            new DateTime(2026, 12, 15, 10, 0, 0));

        var sinalDeInicio = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var primeiraTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await client.PatchAsJsonAsync(
                $"/api/agendamentos/{agendamento.Id}/status",
                new AlterarStatusRequest
                {
                    Status = primeiroStatus
                });
        });

        var segundaTarefa = Task.Run(async () =>
        {
            await sinalDeInicio.Task;

            return await client.PatchAsJsonAsync(
                $"/api/agendamentos/{agendamento.Id}/status",
                new AlterarStatusRequest
                {
                    Status = segundoStatus
                });
        });

        sinalDeInicio.SetResult(true);

        var respostas = await Task.WhenAll(
            primeiraTarefa,
            segundaTarefa);

        using var primeiraResposta = respostas[0];
        using var segundaResposta = respostas[1];

        var respostaVencedora = Assert.Single(
            respostas,
            resposta => resposta.StatusCode == HttpStatusCode.OK);

        Assert.Single(
            respostas,
            resposta => resposta.StatusCode == HttpStatusCode.Conflict);

        var resultadoVencedor = await respostaVencedora.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(resultadoVencedor);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamento.Id);

        Assert.Equal(resultadoVencedor.Status, salvo.Status);
        Assert.Equal(agendamento.Inicio, salvo.Inicio);
        Assert.Equal(agendamento.Fim, salvo.Fim);
        Assert.Equal(agendamento.PrecoAplicado, salvo.PrecoAplicado);
        Assert.Equal(1, await contexto.Agendamentos.CountAsync());
    }
}