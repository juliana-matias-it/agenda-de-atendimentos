using Agenda.Api.Data;
using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.DTOs.Faturamento;
using Agenda.Api.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Repositories;

public class AgendamentoRepository : IAgendamentoRepository
{
    private readonly AgendaDbContext _contexto;

    public AgendamentoRepository(AgendaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> PossuiConflitoAsync(
        int profissionalId,
        DateTime inicio,
        DateTime fim)
    {
        return await _contexto.Agendamentos
            .AnyAsync(agendamento =>
                agendamento.ProfissionalId == profissionalId
                && agendamento.Status != StatusAgendamento.Cancelado
                && inicio < agendamento.Fim
                && fim > agendamento.Inicio);
    }

    public async Task<bool> TentarAdicionarAsync(Agendamento agendamento)
    {
        await _contexto.Database.OpenConnectionAsync();

        try
        {
            var conexao = (SqliteConnection)_contexto.Database
                .GetDbConnection();

            using var transacao = conexao.BeginTransaction(
                deferred: false);

            await using var transacaoEf = await _contexto.Database
                .UseTransactionAsync(transacao);

            var possuiConflito = await PossuiConflitoAsync(
                agendamento.ProfissionalId,
                agendamento.Inicio,
                agendamento.Fim);

            if (possuiConflito)
            {
                return false;
            }

            await _contexto.Agendamentos.AddAsync(agendamento);
            await _contexto.SaveChangesAsync();

            await transacao.CommitAsync();

            return true;
        }
        finally
        {
            await _contexto.Database.CloseConnectionAsync();
        }
    }

    public async Task<Agendamento?> BuscarPorIdAsync(
        int id,
        int profissionalId)
    {
        return await _contexto.Agendamentos
            .AsNoTracking()
            .FirstOrDefaultAsync(agendamento =>
                agendamento.Id == id
                && agendamento.ProfissionalId == profissionalId);
    }

    public async Task<bool> TentarAlterarStatusAsync(
        int id,
        int profissionalId,
        StatusAgendamento novoStatus)
    {
        var registrosAlterados = await _contexto.Agendamentos
            .Where(agendamento =>
                agendamento.Id == id
                && agendamento.ProfissionalId == profissionalId
                && agendamento.Status == StatusAgendamento.Agendado)
            .ExecuteUpdateAsync(alteracoes => alteracoes
                .SetProperty(
                    agendamento => agendamento.Status,
                    novoStatus));

        return registrosAlterados == 1;
    }

    public async Task<List<AgendamentoResponse>> ListarPorPeriodoAsync(
        int profissionalId,
        DateTime inicioPeriodo,
        DateTime fimPeriodo)
    {
        var consulta =
            from agendamento in _contexto.Agendamentos.AsNoTracking()
            join cliente in _contexto.Clientes
                on agendamento.ClienteId equals cliente.Id
            join servico in _contexto.Servicos
                on agendamento.ServicoId equals servico.Id
            where agendamento.ProfissionalId == profissionalId
                && cliente.ProfissionalId == profissionalId
                && servico.ProfissionalId == profissionalId
                && agendamento.Inicio >= inicioPeriodo
                && agendamento.Inicio < fimPeriodo
            orderby agendamento.Inicio, agendamento.Id
            select new AgendamentoResponse
            {
                Id = agendamento.Id,
                ClienteId = cliente.Id,
                NomeCliente = cliente.Nome,
                ServicoId = servico.Id,
                NomeServico = servico.Nome,
                Inicio = agendamento.Inicio,
                Fim = agendamento.Fim,
                PrecoAplicado = agendamento.PrecoAplicado,
                Status = agendamento.Status
            };

        return await consulta.ToListAsync();
    }

    public async Task<FaturamentoResponse> ConsultarFaturamentoAsync(
        int profissionalId,
        DateTime inicioPeriodo,
        DateTime fimPeriodo)
    {
        var precos = await _contexto.Agendamentos
            .AsNoTracking()
            .Where(agendamento =>
                agendamento.ProfissionalId == profissionalId
                && agendamento.Status == StatusAgendamento.Concluido
                && agendamento.Inicio >= inicioPeriodo
                && agendamento.Inicio < fimPeriodo)
            .Select(agendamento => agendamento.PrecoAplicado)
            .ToListAsync();

        return new FaturamentoResponse
        {
            Ano = inicioPeriodo.Year,
            Mes = inicioPeriodo.Month,
            Quantidade = precos.Count,
            Total = precos.Sum()
        };
    }
}