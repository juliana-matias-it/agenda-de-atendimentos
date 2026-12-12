using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class ServicosControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    public ServicosControllerTests()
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

    private async Task<ServicoResponse> CadastrarServicoAsync()
    {
        var request = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/servicos",
            request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var servico = await resposta.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(servico);

        return servico;
    }

    private async Task<int> CriarAgendamentoAsync(
        int servicoId,
        StatusAgendamento status)
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var servico = await contexto.Servicos
            .SingleAsync(item => item.Id == servicoId);

        var cliente = new Cliente
        {
            Nome = "Cliente Fictícia",
            Telefone = "(51) 99999-0000",
            ProfissionalId = servico.ProfissionalId
        };

        contexto.Clientes.Add(cliente);
        await contexto.SaveChangesAsync();

        var inicio = new DateTime(2026, 12, 14, 10, 0, 0);

        var agendamento = new Agendamento
        {
            ProfissionalId = servico.ProfissionalId,
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = inicio,
            Fim = inicio.AddMinutes(servico.DuracaoMinutos),
            PrecoAplicado = servico.Preco,
            Status = status
        };

        contexto.Agendamentos.Add(agendamento);
        await contexto.SaveChangesAsync();

        return agendamento.Id;
    }

    [Theory]
    [InlineData(60, "70.00")]
    [InlineData(5, "0")]
    [InlineData(60, "70.35")]
    public async Task CadastrarServico_ComDadosValidos_DeveSalvarEListar(
        int duracao,
        string precoTexto)
    {
        await AutenticarAsync("ana@example.test");

        var preco = decimal.Parse(
            precoTexto,
            CultureInfo.InvariantCulture);

        var request = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = duracao,
            Preco = preco
        };

        using var respostaCadastro = await client.PostAsJsonAsync(
            "/api/servicos",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            respostaCadastro.StatusCode);

        var servico = await respostaCadastro.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(servico);
        Assert.True(servico.Id > 0);
        Assert.Equal(request.Nome, servico.Nome);
        Assert.Equal(duracao, servico.DuracaoMinutos);
        Assert.Equal(preco, servico.Preco);

        using var respostaConsulta = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var servicos = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicos);

        var servicoSalvo = Assert.Single(servicos);

        Assert.Equal(servico.Id, servicoSalvo.Id);
        Assert.Equal(request.Nome, servicoSalvo.Nome);
        Assert.Equal(duracao, servicoSalvo.DuracaoMinutos);
        Assert.Equal(preco, servicoSalvo.Preco);
    }

    [Fact]
    public async Task ListarServicos_SemCadastro_DeveRetornarListaVazia()
    {
        await AutenticarAsync("ana@example.test");

        using var resposta = await client.GetAsync("/api/servicos");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var servicos = await resposta.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicos);
        Assert.Empty(servicos);
    }

    [Fact]
    public async Task AtualizarServico_Proprio_DeveSalvarAlteracoes()
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        var request = new ServicoRequest
        {
            Nome = "Pé e mão atualizado",
            DuracaoMinutos = 75,
            Preco = 80m
        };

        using var resposta = await client.PutAsJsonAsync(
            $"/api/servicos/{servico.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var atualizado = await resposta.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(atualizado);
        Assert.Equal(servico.Id, atualizado.Id);
        Assert.Equal(request.Nome, atualizado.Nome);
        Assert.Equal(75, atualizado.DuracaoMinutos);
        Assert.Equal(80m, atualizado.Preco);

        using var respostaConsulta = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var servicos = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicos);

        var salvo = Assert.Single(servicos);

        Assert.Equal(servico.Id, salvo.Id);
        Assert.Equal(request.Nome, salvo.Nome);
        Assert.Equal(75, salvo.DuracaoMinutos);
        Assert.Equal(80m, salvo.Preco);
    }

    [Fact]
    public async Task RemoverServico_SemAgendamento_DeveRetornar204()
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        using var resposta = await client.DeleteAsync(
            $"/api/servicos/{servico.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        using var respostaConsulta = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var servicos = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicos);
        Assert.Empty(servicos);

        using var segundaRemocao = await client.DeleteAsync(
            $"/api/servicos/{servico.Id}");

        Assert.Equal(HttpStatusCode.NotFound, segundaRemocao.StatusCode);
    }

    [Theory]
    [InlineData(
        "{\"nome\":\"A\",\"duracaoMinutos\":60,\"preco\":70}",
        "Nome")]
    [InlineData(
        "{\"nome\":\" A \",\"duracaoMinutos\":60,\"preco\":70}",
        "Nome")]
    [InlineData(
        "{\"nome\":\"\",\"duracaoMinutos\":60,\"preco\":70}",
        "Nome")]
    [InlineData(
        "{\"nome\":\"   \",\"duracaoMinutos\":60,\"preco\":70}",
        "Nome")]
    [InlineData(
        "{\"duracaoMinutos\":60,\"preco\":70}",
        "Nome")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":0,\"preco\":70}",
        "DuracaoMinutos")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":4,\"preco\":70}",
        "DuracaoMinutos")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":7,\"preco\":70}",
        "DuracaoMinutos")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"preco\":70}",
        "DuracaoMinutos")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":null,\"preco\":70}",
        "DuracaoMinutos")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":60,\"preco\":-1}",
        "Preco")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":60}",
        "Preco")]
    [InlineData(
        "{\"nome\":\"Pé e mão\",\"duracaoMinutos\":60,\"preco\":null}",
        "Preco")]
    public async Task SalvarServico_ComDadosInvalidos_DeveRetornar400(
        string json,
        string campo)
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        using var conteudoPost = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var respostaPost = await client.PostAsync(
            "/api/servicos",
            conteudoPost);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPost.StatusCode);

        var problemaPost = await respostaPost.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPost);
        Assert.True(problemaPost.Errors.ContainsKey(campo));

        using var conteudoPut = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var respostaPut = await client.PutAsync(
            $"/api/servicos/{servico.Id}",
            conteudoPut);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPut.StatusCode);

        var problemaPut = await respostaPut.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPut);
        Assert.True(problemaPut.Errors.ContainsKey(campo));

        using var respostaConsulta = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var servicos = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicos);

        var preservado = Assert.Single(servicos);

        Assert.Equal(servico.Id, preservado.Id);
        Assert.Equal("Pé e mão", preservado.Nome);
        Assert.Equal(60, preservado.DuracaoMinutos);
        Assert.Equal(70m, preservado.Preco);
    }

    [Fact]
    public async Task SalvarServico_ComNomeMuitoLongo_DeveRetornar400()
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        var request = new ServicoRequest
        {
            Nome = new string('A', 101),
            DuracaoMinutos = 60,
            Preco = 70m
        };

        using var respostaPost = await client.PostAsJsonAsync(
            "/api/servicos",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPost.StatusCode);

        var problemaPost = await respostaPost.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPost);
        Assert.True(problemaPost.Errors.ContainsKey("Nome"));

        using var respostaPut = await client.PutAsJsonAsync(
            $"/api/servicos/{servico.Id}",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPut.StatusCode);

        var problemaPut = await respostaPut.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPut);
        Assert.True(problemaPut.Errors.ContainsKey("Nome"));
    }

    [Fact]
    public async Task AlterarOuRemoverServico_Inexistente_DeveRetornar404()
    {
        await AutenticarAsync("ana@example.test");

        var request = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 75,
            Preco = 80m
        };

        using var respostaPut = await client.PutAsJsonAsync(
            "/api/servicos/999",
            request);

        Assert.Equal(HttpStatusCode.NotFound, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            "/api/servicos/999");

        Assert.Equal(HttpStatusCode.NotFound, respostaDelete.StatusCode);
    }

    [Fact]
    public async Task Servicos_DeOutraProfissional_DevemPermanecerIsolados()
    {
        await AutenticarAsync("conta.a@example.test");

        var autorizacaoContaA = client.DefaultRequestHeaders.Authorization;

        var servico = await CadastrarServicoAsync();

        await AutenticarAsync("conta.b@example.test");

        using var consultaContaB = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, consultaContaB.StatusCode);

        var servicosContaB = await consultaContaB.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicosContaB);
        Assert.Empty(servicosContaB);

        var request = new ServicoRequest
        {
            Nome = "Alterado pela conta B",
            DuracaoMinutos = 75,
            Preco = 80m
        };

        using var respostaPut = await client.PutAsJsonAsync(
            $"/api/servicos/{servico.Id}",
            request);

        Assert.Equal(HttpStatusCode.NotFound, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            $"/api/servicos/{servico.Id}");

        Assert.Equal(HttpStatusCode.NotFound, respostaDelete.StatusCode);

        client.DefaultRequestHeaders.Authorization = autorizacaoContaA;

        using var consultaContaA = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.OK, consultaContaA.StatusCode);

        var servicosContaA = await consultaContaA.Content
            .ReadFromJsonAsync<List<ServicoResponse>>();

        Assert.NotNull(servicosContaA);

        var preservado = Assert.Single(servicosContaA);

        Assert.Equal(servico.Id, preservado.Id);
        Assert.Equal("Pé e mão", preservado.Nome);
        Assert.Equal(60, preservado.DuracaoMinutos);
        Assert.Equal(70m, preservado.Preco);
    }

    [Theory]
    [InlineData(StatusAgendamento.Agendado)]
    [InlineData(StatusAgendamento.Concluido)]
    [InlineData(StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Faltou)]
    public async Task RemoverServico_ComAgendamento_DeveRetornar409(
        StatusAgendamento status)
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        var agendamentoId = await CriarAgendamentoAsync(
            servico.Id,
            status);

        using var resposta = await client.DeleteAsync(
            $"/api/servicos/{servico.Id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);

        var problema = await resposta.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problema);

        Assert.Equal(
            "Não é possível excluir um serviço com agendamentos vinculados.",
            problema.Detail);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        Assert.True(await contexto.Servicos
            .AnyAsync(item => item.Id == servico.Id));

        var agendamento = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamentoId);

        Assert.Equal(servico.Id, agendamento.ServicoId);
        Assert.Equal(status, agendamento.Status);
    }

    [Fact]
    public async Task AtualizarServico_DevePreservarHorarioEPrecoDoAgendamento()
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        var agendamentoId = await CriarAgendamentoAsync(
            servico.Id,
            StatusAgendamento.Agendado);

        var request = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 75,
            Preco = 80m
        };

        using var resposta = await client.PutAsJsonAsync(
            $"/api/servicos/{servico.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var atualizado = await resposta.Content
            .ReadFromJsonAsync<ServicoResponse>();

        Assert.NotNull(atualizado);
        Assert.Equal(75, atualizado.DuracaoMinutos);
        Assert.Equal(80m, atualizado.Preco);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var servicoSalvo = await contexto.Servicos
            .AsNoTracking()
            .SingleAsync(item => item.Id == servico.Id);

        Assert.Equal(75, servicoSalvo.DuracaoMinutos);
        Assert.Equal(80m, servicoSalvo.Preco);

        var agendamento = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamentoId);

        Assert.Equal(
            new DateTime(2026, 12, 14, 10, 0, 0),
            agendamento.Inicio);

        Assert.Equal(
            new DateTime(2026, 12, 14, 11, 0, 0),
            agendamento.Fim);

        Assert.Equal(70m, agendamento.PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);
    }

    [Fact]
    public async Task RemoverNoRepository_ComVinculo_DeveTratarRestricaoDoBanco()
    {
        await AutenticarAsync("ana@example.test");

        var servico = await CadastrarServicoAsync();

        await CriarAgendamentoAsync(
            servico.Id,
            StatusAgendamento.Cancelado);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var repository = escopo.ServiceProvider
            .GetRequiredService<IServicoRepository>();

        var servicoSalvo = await contexto.Servicos
            .SingleAsync(item => item.Id == servico.Id);

        await Assert.ThrowsAsync<ServicoComAgendamentoException>(
            () => repository.RemoverAsync(servicoSalvo));
    }

    [Fact]
    public async Task AcessarServicos_SemToken_DeveRetornar401()
    {
        var request = new ServicoRequest
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m
        };

        using var respostaPost = await client.PostAsJsonAsync(
            "/api/servicos",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaPost.StatusCode);

        using var respostaGet = await client.GetAsync(
            "/api/servicos");

        Assert.Equal(HttpStatusCode.Unauthorized, respostaGet.StatusCode);

        using var respostaPut = await client.PutAsJsonAsync(
            "/api/servicos/1",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            "/api/servicos/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            respostaDelete.StatusCode);
    }
}