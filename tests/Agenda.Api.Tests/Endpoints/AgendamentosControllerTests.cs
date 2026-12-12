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

public class AgendamentosControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    private int profissionalId;
    private int clienteId;
    private int servicoId;

    public AgendamentosControllerTests()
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

        await DefinirExpedienteAsync(2);
    }

    private async Task DefinirExpedienteAsync(int dia)
    {
        var expediente = new ExpedienteRequest
        {
            Inicio = new TimeOnly(9, 0),
            Fim = new TimeOnly(12, 0)
        };

        using var resposta = await client.PutAsJsonAsync(
            $"/api/expediente/{dia}",
            expediente);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    private CriarAgendamentoRequest CriarRequest(DateTime inicio)
    {
        return new CriarAgendamentoRequest
        {
            ClienteId = clienteId,
            ServicoId = servicoId,
            Inicio = inicio
        };
    }

    private async Task InserirReservaAsync(StatusAgendamento status)
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteId = clienteId,
            ServicoId = servicoId,
            Inicio = new DateTime(2026, 12, 15, 10, 0, 0),
            Fim = new DateTime(2026, 12, 15, 11, 0, 0),
            PrecoAplicado = 70m,
            Status = status
        };

        contexto.Agendamentos.Add(agendamento);
        await contexto.SaveChangesAsync();
    }

    private async Task<int> ContarAgendamentosAsync()
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        return await contexto.Agendamentos.CountAsync();
    }

    [Fact]
    public async Task CriarAgendamento_Valido_DeveCalcularFimEPreco()
    {
        await PrepararContaAsync("ana@example.test");

        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var agendamento = await resposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(agendamento);
        Assert.True(agendamento.Id > 0);
        Assert.Equal(clienteId, agendamento.ClienteId);
        Assert.Equal(servicoId, agendamento.ServicoId);
        Assert.Equal(inicio, agendamento.Inicio);
        Assert.Equal(inicio.AddMinutes(60), agendamento.Fim);
        Assert.Equal(70m, agendamento.PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var salvo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync();

        Assert.Equal(profissionalId, salvo.ProfissionalId);
        Assert.Equal(agendamento.Id, salvo.Id);
        Assert.Equal(inicio.AddMinutes(60), salvo.Fim);
        Assert.Equal(70m, salvo.PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, salvo.Status);
    }

    [Theory]
    [InlineData(10, 0, 60)]
    [InlineData(10, 30, 60)]
    [InlineData(10, 15, 30)]
    [InlineData(9, 30, 120)]
    [InlineData(9, 30, 60)]
    public async Task CriarAgendamento_ComSobreposicao_DeveRetornar409(
        int hora,
        int minuto,
        int duracao)
    {
        await PrepararContaAsync("ana@example.test");

        await InserirReservaAsync(StatusAgendamento.Agendado);

        using (var escopo = factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider
                .GetRequiredService<AgendaDbContext>();

            var servico = await contexto.Servicos
                .SingleAsync(item => item.Id == servicoId);

            servico.DuracaoMinutos = duracao;
            await contexto.SaveChangesAsync();
        }

        var inicio = new DateTime(2026, 12, 15, hora, minuto, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(1, await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(9)]
    [InlineData(11)]
    public async Task CriarAgendamento_ComHorarioEncostado_DeveRetornar201(
        int hora)
    {
        await PrepararContaAsync("ana@example.test");

        await InserirReservaAsync(StatusAgendamento.Agendado);

        var inicio = new DateTime(2026, 12, 15, hora, 0, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        Assert.Equal(2, await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(8, 30)]
    [InlineData(11, 30)]
    public async Task CriarAgendamento_ForaDoExpediente_DeveRetornar400(
        int hora,
        int minuto)
    {
        await PrepararContaAsync("ana@example.test");

        var inicio = new DateTime(2026, 12, 15, hora, minuto, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task CriarAgendamento_SemExpedienteNoDia_DeveRetornar400()
    {
        await PrepararContaAsync("ana@example.test");

        // Quarta-feira. A preparação cadastrou apenas terça-feira.
        var inicio = new DateTime(2026, 12, 16, 10, 0, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task CriarAgendamento_TerminandoNoDiaSeguinte_DeveRetornar400()
    {
        await PrepararContaAsync("ana@example.test");

        using (var escopo = factory.Services.CreateScope())
        {
            var contexto = escopo.ServiceProvider
                .GetRequiredService<AgendaDbContext>();

            var servico = await contexto.Servicos
                .SingleAsync(item => item.Id == servicoId);

            servico.DuracaoMinutos = 1440;
            await contexto.SaveChangesAsync();
        }

        var inicio = new DateTime(2026, 12, 15, 9, 0, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(StatusAgendamento.Cancelado, HttpStatusCode.Created)]
    [InlineData(StatusAgendamento.Concluido, HttpStatusCode.Conflict)]
    [InlineData(StatusAgendamento.Faltou, HttpStatusCode.Conflict)]
    public async Task CriarAgendamento_DeveConsiderarStatusDaReservaExistente(
        StatusAgendamento status,
        HttpStatusCode esperado)
    {
        await PrepararContaAsync("ana@example.test");

        await InserirReservaAsync(status);

        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(esperado, resposta.StatusCode);

        var quantidadeEsperada =
            status == StatusAgendamento.Cancelado ? 2 : 1;

        Assert.Equal(
            quantidadeEsperada,
            await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CriarAgendamento_ComClienteOuServicoInexistente_DeveRetornar404(
        bool clienteInexistente)
    {
        await PrepararContaAsync("ana@example.test");

        var request = CriarRequest(
            new DateTime(2026, 12, 15, 10, 0, 0));

        if (clienteInexistente)
        {
            request.ClienteId = int.MaxValue;
        }
        else
        {
            request.ServicoId = int.MaxValue;
        }

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            request);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CriarAgendamento_ComDadosDeOutraConta_DeveRetornar404(
        bool usarClienteDeOutraConta)
    {
        await PrepararContaAsync("conta.a@example.test");

        var clienteContaA = clienteId;
        var servicoContaA = servicoId;

        await PrepararContaAsync("conta.b@example.test");

        var request = CriarRequest(
            new DateTime(2026, 12, 15, 10, 0, 0));

        if (usarClienteDeOutraConta)
        {
            request.ClienteId = clienteContaA;
        }
        else
        {
            request.ServicoId = servicoContaA;
        }

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            request);

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task CriarAgendamento_NoMesmoHorarioDeOutraConta_DeveRetornar201()
    {
        await PrepararContaAsync("conta.a@example.test");

        var profissionalContaA = profissionalId;
        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        using var respostaContaA = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.Created, respostaContaA.StatusCode);

        await PrepararContaAsync("conta.b@example.test");

        var profissionalContaB = profissionalId;

        using var respostaContaB = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.Created, respostaContaB.StatusCode);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        Assert.Equal(2, await contexto.Agendamentos.CountAsync());

        Assert.Equal(
            1,
            await contexto.Agendamentos.CountAsync(
                item => item.ProfissionalId == profissionalContaA));

        Assert.Equal(
            1,
            await contexto.Agendamentos.CountAsync(
                item => item.ProfissionalId == profissionalContaB));
    }

    [Fact]
    public async Task CriarRetornoQuinzenal_DeveSalvarDoisAgendamentosIndependentes()
    {
        await PrepararContaAsync("ana@example.test");

        await DefinirExpedienteAsync(3);

        var primeiroInicio = new DateTime(2026, 12, 15, 10, 0, 0);
        var segundoInicio = primeiroInicio.AddDays(15);

        using var primeiraResposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(primeiroInicio));

        Assert.Equal(HttpStatusCode.Created, primeiraResposta.StatusCode);

        using var segundaResposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(segundoInicio));

        Assert.Equal(HttpStatusCode.Created, segundaResposta.StatusCode);

        var primeiro = await primeiraResposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        var segundo = await segundaResposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(primeiro);
        Assert.NotNull(segundo);
        Assert.NotEqual(primeiro.Id, segundo.Id);
        Assert.Equal(primeiro.ClienteId, segundo.ClienteId);
        Assert.Equal(primeiro.ServicoId, segundo.ServicoId);
        Assert.Equal(primeiro.Inicio.AddDays(15), segundo.Inicio);
        Assert.Equal(2, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task EditarServico_DevePreservarAgendamentoAntigoEAplicarNovosValores()
    {
        await PrepararContaAsync("ana@example.test");

        var primeiroInicio = new DateTime(2026, 12, 15, 9, 0, 0);

        using var primeiraResposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(primeiroInicio));

        Assert.Equal(HttpStatusCode.Created, primeiraResposta.StatusCode);

        var primeiro = await primeiraResposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(primeiro);

        var alteracao = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 75,
            Preco = 80m
        };

        using var respostaAlteracao = await client.PutAsJsonAsync(
            $"/api/servicos/{servicoId}",
            alteracao);

        Assert.Equal(HttpStatusCode.OK, respostaAlteracao.StatusCode);

        var segundoInicio = new DateTime(2026, 12, 15, 10, 0, 0);

        using var segundaResposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(segundoInicio));

        Assert.Equal(HttpStatusCode.Created, segundaResposta.StatusCode);

        var segundo = await segundaResposta.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(segundo);
        Assert.Equal(segundoInicio.AddMinutes(75), segundo.Fim);
        Assert.Equal(80m, segundo.PrecoAplicado);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var antigo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == primeiro.Id);

        Assert.Equal(primeiroInicio, antigo.Inicio);
        Assert.Equal(primeiroInicio.AddMinutes(60), antigo.Fim);
        Assert.Equal(70m, antigo.PrecoAplicado);

        var novo = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == segundo.Id);

        Assert.Equal(segundoInicio.AddMinutes(75), novo.Fim);
        Assert.Equal(80m, novo.PrecoAplicado);
    }

    [Theory]
    [InlineData("ClienteId", true)]
    [InlineData("ServicoId", true)]
    [InlineData("Inicio", true)]
    [InlineData("ClienteId", false)]
    [InlineData("ServicoId", false)]
    [InlineData("Inicio", false)]
    public async Task CriarAgendamento_ComCampoObrigatorioAusente_DeveRetornar400(
        string campo,
        bool omitir)
    {
        await PrepararContaAsync("ana@example.test");

        var dados = new Dictionary<string, object?>
        {
            ["ClienteId"] = clienteId,
            ["ServicoId"] = servicoId,
            ["Inicio"] = "2026-12-15T10:00:00"
        };

        if (omitir)
        {
            dados.Remove(campo);
        }
        else
        {
            dados[campo] = null;
        }

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            dados);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var problema = await resposta.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problema);
        Assert.True(problema.Errors.ContainsKey(campo));
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public async Task CriarAgendamento_ComIdInvalido_DeveRetornar400(
        int id,
        bool alterarCliente)
    {
        await PrepararContaAsync("ana@example.test");

        var request = CriarRequest(
            new DateTime(2026, 12, 15, 10, 0, 0));

        if (alterarCliente)
        {
            request.ClienteId = id;
        }
        else
        {
            request.ServicoId = id;
        }

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task CriarAgendamento_ComInicioUtc_DeveRetornar400()
    {
        await PrepararContaAsync("ana@example.test");

        var inicio = new DateTime(
            2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            CriarRequest(inicio));

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }

    [Fact]
    public async Task CriarAgendamento_SemToken_DeveRetornar401()
    {
        var request = new CriarAgendamentoRequest
        {
            ClienteId = 1,
            ServicoId = 1,
            Inicio = new DateTime(2026, 12, 15, 10, 0, 0)
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/agendamentos",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal(0, await ContarAgendamentosAsync());
    }
}