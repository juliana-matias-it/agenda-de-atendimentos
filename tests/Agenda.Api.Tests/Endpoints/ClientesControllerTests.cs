using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Agenda.Api.Data;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Clientes;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class ClientesControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    public ClientesControllerTests()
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

    private async Task<ClienteResponse> CadastrarClienteAsync()
    {
        var request = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000"
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/clientes",
            request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var cliente = await resposta.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);

        return cliente;
    }

    private async Task<int> CriarAgendamentoAsync(
        int clienteId,
        StatusAgendamento status)
    {
        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var cliente = await contexto.Clientes
            .SingleAsync(item => item.Id == clienteId);

        var servico = new Servico
        {
            Nome = "Pé e mão",
            DuracaoMinutos = 60,
            Preco = 70m,
            ProfissionalId = cliente.ProfissionalId
        };

        contexto.Servicos.Add(servico);
        await contexto.SaveChangesAsync();

        var agendamento = new Agendamento
        {
            ProfissionalId = cliente.ProfissionalId,
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = new DateTime(2026, 12, 14, 10, 0, 0),
            Fim = new DateTime(2026, 12, 14, 11, 0, 0),
            PrecoAplicado = 70m,
            Status = status
        };

        contexto.Agendamentos.Add(agendamento);
        await contexto.SaveChangesAsync();

        return agendamento.Id;
    }

    [Fact]
    public async Task CadastrarCliente_ComDadosValidos_DevePreservarTelefone()
    {
        await AutenticarAsync("ana@example.test");

        var request = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "  (051) 09999-0000  "
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/clientes",
            request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        var cliente = await resposta.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);
        Assert.True(cliente.Id > 0);
        Assert.Equal(request.Nome, cliente.Nome);
        Assert.Equal(request.Telefone, cliente.Telefone);

        using var respostaConsulta = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var clientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientes);

        var clienteSalva = Assert.Single(clientes);

        Assert.Equal(cliente.Id, clienteSalva.Id);
        Assert.Equal(request.Nome, clienteSalva.Nome);
        Assert.Equal(request.Telefone, clienteSalva.Telefone);
    }

    [Fact]
    public async Task ListarClientes_SemCadastro_DeveRetornarListaVazia()
    {
        await AutenticarAsync("ana@example.test");

        using var resposta = await client.GetAsync("/api/clientes");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var clientes = await resposta.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientes);
        Assert.Empty(clientes);
    }

    [Fact]
    public async Task AtualizarCliente_Propria_DeveSalvarNomeETelefone()
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        var request = new ClienteRequest
        {
            Nome = "Lia Atualizada",
            Telefone = "  (51) 98888-0000  "
        };

        using var resposta = await client.PutAsJsonAsync(
            $"/api/clientes/{cliente.Id}",
            request);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var clienteAtualizada = await resposta.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(clienteAtualizada);
        Assert.Equal(cliente.Id, clienteAtualizada.Id);
        Assert.Equal(request.Nome, clienteAtualizada.Nome);
        Assert.Equal(request.Telefone, clienteAtualizada.Telefone);

        using var respostaConsulta = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var clientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientes);

        var clienteSalva = Assert.Single(clientes);

        Assert.Equal(cliente.Id, clienteSalva.Id);
        Assert.Equal(request.Nome, clienteSalva.Nome);
        Assert.Equal(request.Telefone, clienteSalva.Telefone);
    }

    [Fact]
    public async Task RemoverCliente_SemAgendamento_DeveRetornar204()
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        using var resposta = await client.DeleteAsync(
            $"/api/clientes/{cliente.Id}");

        Assert.Equal(HttpStatusCode.NoContent, resposta.StatusCode);

        using var respostaConsulta = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var clientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientes);
        Assert.Empty(clientes);

        using var segundaRemocao = await client.DeleteAsync(
            $"/api/clientes/{cliente.Id}");

        Assert.Equal(HttpStatusCode.NotFound, segundaRemocao.StatusCode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(101)]
    public async Task SalvarCliente_ComTamanhoNomeInvalido_DeveRetornar400(
        int tamanho)
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        var request = new ClienteRequest
        {
            Nome = new string('A', tamanho),
            Telefone = "(51) 99999-0000"
        };

        using var respostaPost = await client.PostAsJsonAsync(
            "/api/clientes",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPost.StatusCode);

        var problemaPost = await respostaPost.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPost);
        Assert.True(problemaPost.Errors.ContainsKey("Nome"));

        using var respostaPut = await client.PutAsJsonAsync(
            $"/api/clientes/{cliente.Id}",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPut.StatusCode);

        var problemaPut = await respostaPut.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPut);
        Assert.True(problemaPut.Errors.ContainsKey("Nome"));

        using var respostaConsulta = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, respostaConsulta.StatusCode);

        var clientes = await respostaConsulta.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientes);

        var clienteSalva = Assert.Single(clientes);

        Assert.Equal(cliente.Id, clienteSalva.Id);
        Assert.Equal("Lia", clienteSalva.Nome);
        Assert.Equal("(51) 99999-0000", clienteSalva.Telefone);
    }

    [Theory]
    [InlineData("{\"telefone\":\"123\"}", "Nome")]
    [InlineData("{\"nome\":\"\",\"telefone\":\"123\"}", "Nome")]
    [InlineData("{\"nome\":\"   \",\"telefone\":\"123\"}", "Nome")]
    [InlineData("{\"nome\":\"Lia\"}", "Telefone")]
    [InlineData("{\"nome\":\"Lia\",\"telefone\":\"\"}", "Telefone")]
    [InlineData("{\"nome\":\"Lia\",\"telefone\":\"   \"}", "Telefone")]
    public async Task SalvarCliente_ComCampoObrigatorioAusente_DeveRetornar400(
        string json,
        string campo)
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        using var conteudoPost = new StringContent(
            json,
            Encoding.UTF8,
            "application/json");

        using var respostaPost = await client.PostAsync(
            "/api/clientes",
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
            $"/api/clientes/{cliente.Id}",
            conteudoPut);

        Assert.Equal(HttpStatusCode.BadRequest, respostaPut.StatusCode);

        var problemaPut = await respostaPut.Content
            .ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.NotNull(problemaPut);
        Assert.True(problemaPut.Errors.ContainsKey(campo));
    }

    [Fact]
    public async Task AlterarOuRemoverCliente_Inexistente_DeveRetornar404()
    {
        await AutenticarAsync("ana@example.test");

        var request = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000"
        };

        using var respostaPut = await client.PutAsJsonAsync(
            "/api/clientes/999",
            request);

        Assert.Equal(HttpStatusCode.NotFound, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            "/api/clientes/999");

        Assert.Equal(HttpStatusCode.NotFound, respostaDelete.StatusCode);
    }

    [Fact]
    public async Task Clientes_DeOutraProfissional_DevemPermanecerIsoladas()
    {
        await AutenticarAsync("conta.a@example.test");

        var autorizacaoContaA = client.DefaultRequestHeaders.Authorization;

        var cliente = await CadastrarClienteAsync();

        await AutenticarAsync("conta.b@example.test");

        using var consultaContaB = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, consultaContaB.StatusCode);

        var clientesContaB = await consultaContaB.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientesContaB);
        Assert.Empty(clientesContaB);

        var alteracao = new ClienteRequest
        {
            Nome = "Nome Alterado Pela Conta B",
            Telefone = "123"
        };

        using var respostaPut = await client.PutAsJsonAsync(
            $"/api/clientes/{cliente.Id}",
            alteracao);

        Assert.Equal(HttpStatusCode.NotFound, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            $"/api/clientes/{cliente.Id}");

        Assert.Equal(HttpStatusCode.NotFound, respostaDelete.StatusCode);

        client.DefaultRequestHeaders.Authorization = autorizacaoContaA;

        using var consultaContaA = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.OK, consultaContaA.StatusCode);

        var clientesContaA = await consultaContaA.Content
            .ReadFromJsonAsync<List<ClienteResponse>>();

        Assert.NotNull(clientesContaA);

        var clientePreservada = Assert.Single(clientesContaA);

        Assert.Equal(cliente.Id, clientePreservada.Id);
        Assert.Equal("Lia", clientePreservada.Nome);
        Assert.Equal("(51) 99999-0000", clientePreservada.Telefone);
    }

    [Theory]
    [InlineData(StatusAgendamento.Agendado)]
    [InlineData(StatusAgendamento.Concluido)]
    [InlineData(StatusAgendamento.Cancelado)]
    [InlineData(StatusAgendamento.Faltou)]
    public async Task RemoverCliente_ComAgendamento_DeveRetornar409(
        StatusAgendamento status)
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        var agendamentoId = await CriarAgendamentoAsync(
            cliente.Id,
            status);

        using var resposta = await client.DeleteAsync(
            $"/api/clientes/{cliente.Id}");

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);

        var problema = await resposta.Content
            .ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problema);

        Assert.Equal(
            "Não é possível excluir uma cliente com agendamentos vinculados.",
            problema.Detail);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var clientePreservada = await contexto.Clientes
            .AsNoTracking()
            .SingleAsync(item => item.Id == cliente.Id);

        var agendamentoPreservado = await contexto.Agendamentos
            .AsNoTracking()
            .SingleAsync(item => item.Id == agendamentoId);

        Assert.Equal("Lia", clientePreservada.Nome);
        Assert.Equal(cliente.Id, agendamentoPreservado.ClienteId);
        Assert.Equal(status, agendamentoPreservado.Status);
    }

    [Fact]
    public async Task RemoverNoRepository_ComVinculo_DeveTratarRestricaoDoBanco()
    {
        await AutenticarAsync("ana@example.test");

        var cliente = await CadastrarClienteAsync();

        await CriarAgendamentoAsync(
            cliente.Id,
            StatusAgendamento.Cancelado);

        using var escopo = factory.Services.CreateScope();

        var contexto = escopo.ServiceProvider
            .GetRequiredService<AgendaDbContext>();

        var repository = escopo.ServiceProvider
            .GetRequiredService<IClienteRepository>();

        var clienteSalva = await contexto.Clientes
            .SingleAsync(item => item.Id == cliente.Id);

        await Assert.ThrowsAsync<ClienteComAgendamentoException>(
            () => repository.RemoverAsync(clienteSalva));
    }

    [Fact]
    public async Task AcessarClientes_SemToken_DeveRetornar401()
    {
        var request = new ClienteRequest
        {
            Nome = "Lia",
            Telefone = "(51) 99999-0000"
        };

        using var respostaPost = await client.PostAsJsonAsync(
            "/api/clientes",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaPost.StatusCode);

        using var respostaGet = await client.GetAsync(
            "/api/clientes");

        Assert.Equal(HttpStatusCode.Unauthorized, respostaGet.StatusCode);

        using var respostaPut = await client.PutAsJsonAsync(
            "/api/clientes/1",
            request);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaPut.StatusCode);

        using var respostaDelete = await client.DeleteAsync(
            "/api/clientes/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            respostaDelete.StatusCode);
    }
}