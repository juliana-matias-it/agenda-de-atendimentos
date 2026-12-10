using Agenda.Api.Data;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Repositories;

public class ServicoRepository : IServicoRepository
{
    private readonly AgendaDbContext _contexto;

    public ServicoRepository(AgendaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task AdicionarAsync(Servico servico)
    {
        await _contexto.Servicos.AddAsync(servico);
        await _contexto.SaveChangesAsync();
    }

    public async Task<List<Servico>> ListarAsync(int profissionalId)
    {
        return await _contexto.Servicos
            .AsNoTracking()
            .Where(servico => servico.ProfissionalId == profissionalId)
            .OrderBy(servico => servico.Nome)
            .ThenBy(servico => servico.Id)
            .ToListAsync();
    }

    public async Task<Servico?> BuscarPorIdAsync(
        int id,
        int profissionalId)
    {
        return await _contexto.Servicos
            .FirstOrDefaultAsync(servico =>
                servico.Id == id
                && servico.ProfissionalId == profissionalId);
    }

    public async Task SalvarAlteracoesAsync()
    {
        await _contexto.SaveChangesAsync();
    }

    public async Task<bool> PossuiAgendamentosAsync(int servicoId)
    {
        return await _contexto.Agendamentos
            .AnyAsync(agendamento => agendamento.ServicoId == servicoId);
    }

    public async Task RemoverAsync(Servico servico)
    {
        _contexto.Servicos.Remove(servico);

        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException erroSqlite
            && erroSqlite.SqliteErrorCode == 19
            && erroSqlite.Message.Contains("FOREIGN KEY constraint failed"))
        {
            throw new ServicoComAgendamentoException();
        }
    }
}