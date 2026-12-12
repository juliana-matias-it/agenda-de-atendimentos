using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.DTOs.Auth;
using Agenda.Api.DTOs.Clientes;
using Agenda.Api.DTOs.Expediente;
using Agenda.Api.DTOs.Faturamento;
using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Agenda.Api.Tests.Endpoints;

public class FluxoAgendaTests
{
    [Fact]
    public async Task FluxoCompleto_DeveCadastrarConcluirEConsultarFaturamento()
    {
        using var factory = new AgendaApiFactory();
        factory.InicializarBanco();

        using var client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        // 1. Cadastrar a profissional.
        var cadastroRequest = new CadastroRequest
        {
            Nome = "Profissional Teste",
            Email = "fluxo@example.test",
            Senha = "Teste123!"
        };

        using var respostaCadastro = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            cadastroRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var profissional = await respostaCadastro.Content
            .ReadFromJsonAsync<CadastroResponse>();

        Assert.NotNull(profissional);
        Assert.True(profissional.Id > 0);
        Assert.Equal(cadastroRequest.Nome, profissional.Nome);
        Assert.Equal(cadastroRequest.Email, profissional.Email);

        // 2. Fazer login.
        using var respostaLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest
            {
                Email = cadastroRequest.Email,
                Senha = cadastroRequest.Senha
            });

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var login = await respostaLogin.Content
            .ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.True(login.ExpiraEm > DateTimeOffset.UtcNow);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);

        // 3. Definir expediente de terça-feira.
        using var respostaExpediente = await client.PutAsJsonAsync(
            "/api/expediente/2",
            new ExpedienteRequest
            {
                Inicio = new TimeOnly(9, 0),
                Fim = new TimeOnly(18, 0)
            });

        Assert.Equal(HttpStatusCode.OK, respostaExpediente.StatusCode);

        var expediente = await respostaExpediente.Content
            .ReadFromJsonAsync<ExpedienteResponse>();

        Assert.NotNull(expediente);
        Assert.Equal(2, expediente.DiaDaSemana);
        Assert.Equal(new TimeOnly(9, 0), expediente.Inicio);
        Assert.Equal(new TimeOnly(18, 0), expediente.Fim);

        // 4. Cadastrar a cliente.
        using var respostaCliente = await client.PostAsJsonAsync(
            "/api/clientes",
            new ClienteRequest
            {
                Nome = "Lia",
                Telefone = "(51) 99999-0000"
            });

        Assert.Equal(HttpStatusCode.Created, respostaCliente.StatusCode);

        var cliente = await respostaCliente.Content
            .ReadFromJsonAsync<ClienteResponse>();

        Assert.NotNull(cliente);
        Assert.True(cliente.Id > 0);
        Assert.Equal("Lia", cliente.Nome);
        Assert.Equal("(51) 99999-0000", cliente.Telefone);

        // 5. Cadastrar o serviço.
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
        Assert.True(servico.Id > 0);
        Assert.Equal("Pé e mão", servico.Nome);
        Assert.Equal(60, servico.DuracaoMinutos);
        Assert.Equal(70m, servico.Preco);

        // 6. Criar o agendamento.
        var inicio = new DateTime(2026, 12, 15, 10, 0, 0);

        var agendamentoRequest = new CriarAgendamentoRequest
        {
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = inicio
        };

        using var respostaAgendamento = await client.PostAsJsonAsync(
            "/api/agendamentos",
            agendamentoRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            respostaAgendamento.StatusCode);

        var agendamento = await respostaAgendamento.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(agendamento);
        Assert.True(agendamento.Id > 0);
        Assert.Equal(cliente.Id, agendamento.ClienteId);
        Assert.Equal("Lia", agendamento.NomeCliente);
        Assert.Equal(servico.Id, agendamento.ServicoId);
        Assert.Equal("Pé e mão", agendamento.NomeServico);
        Assert.Equal(inicio, agendamento.Inicio);
        Assert.Equal(inicio.AddHours(1), agendamento.Fim);
        Assert.Equal(70m, agendamento.PrecoAplicado);
        Assert.Equal(StatusAgendamento.Agendado, agendamento.Status);

        // 7. Repetir a reserva deve gerar conflito.
        using var respostaConflito = await client.PostAsJsonAsync(
            "/api/agendamentos",
            agendamentoRequest);

        Assert.Equal(HttpStatusCode.Conflict, respostaConflito.StatusCode);

        // 8. Enquanto está Agendado, não entra no faturamento.
        using var respostaFaturamentoInicial = await client.GetAsync(
            "/api/faturamento?ano=2026&mes=12");

        Assert.Equal(
            HttpStatusCode.OK,
            respostaFaturamentoInicial.StatusCode);

        var faturamentoInicial = await respostaFaturamentoInicial.Content
            .ReadFromJsonAsync<FaturamentoResponse>();

        Assert.NotNull(faturamentoInicial);
        Assert.Equal(0, faturamentoInicial.Quantidade);
        Assert.Equal(0m, faturamentoInicial.Total);

        // 9. Concluir o atendimento.
        using var respostaStatus = await client.PatchAsJsonAsync(
            $"/api/agendamentos/{agendamento.Id}/status",
            new AlterarStatusRequest
            {
                Status = StatusAgendamento.Concluido
            });

        Assert.Equal(HttpStatusCode.OK, respostaStatus.StatusCode);

        var concluido = await respostaStatus.Content
            .ReadFromJsonAsync<AgendamentoResponse>();

        Assert.NotNull(concluido);
        Assert.Equal(agendamento.Id, concluido.Id);
        Assert.Equal(StatusAgendamento.Concluido, concluido.Status);
        Assert.Equal(inicio.AddHours(1), concluido.Fim);
        Assert.Equal(70m, concluido.PrecoAplicado);

        // 10. Consultar a agenda diária.
        using var respostaAgenda = await client.GetAsync(
            "/api/agendamentos?data=2026-12-15");

        Assert.Equal(HttpStatusCode.OK, respostaAgenda.StatusCode);

        var agenda = await respostaAgenda.Content
            .ReadFromJsonAsync<List<AgendamentoResponse>>();

        Assert.NotNull(agenda);

        var atendimento = Assert.Single(agenda);

        Assert.Equal(agendamento.Id, atendimento.Id);
        Assert.Equal("Lia", atendimento.NomeCliente);
        Assert.Equal("Pé e mão", atendimento.NomeServico);
        Assert.Equal(inicio, atendimento.Inicio);
        Assert.Equal(inicio.AddHours(1), atendimento.Fim);
        Assert.Equal(StatusAgendamento.Concluido, atendimento.Status);

        // 11. Conferir o faturamento após a conclusão.
        using var respostaFaturamentoFinal = await client.GetAsync(
            "/api/faturamento?ano=2026&mes=12");

        Assert.Equal(
            HttpStatusCode.OK,
            respostaFaturamentoFinal.StatusCode);

        var faturamentoFinal = await respostaFaturamentoFinal.Content
            .ReadFromJsonAsync<FaturamentoResponse>();

        Assert.NotNull(faturamentoFinal);
        Assert.Equal(2026, faturamentoFinal.Ano);
        Assert.Equal(12, faturamentoFinal.Mes);
        Assert.Equal(1, faturamentoFinal.Quantidade);
        Assert.Equal(70m, faturamentoFinal.Total);

        // 12. O histórico impede excluir a cliente e o serviço.
        using var respostaExcluirCliente = await client.DeleteAsync(
            $"/api/clientes/{cliente.Id}");

        Assert.Equal(
            HttpStatusCode.Conflict,
            respostaExcluirCliente.StatusCode);

        using var respostaExcluirServico = await client.DeleteAsync(
            $"/api/servicos/{servico.Id}");

        Assert.Equal(
            HttpStatusCode.Conflict,
            respostaExcluirServico.StatusCode);
    }
}