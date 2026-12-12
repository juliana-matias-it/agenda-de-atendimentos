using Agenda.Api.Data;
using Agenda.Api.Models;
using Microsoft.EntityFrameworkCore;
using Agenda.Api.Exceptions;
using Microsoft.Data.Sqlite;

namespace Agenda.Api.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly AgendaDbContext _contexto;

    public ClienteRepository(AgendaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task AdicionarAsync(Cliente cliente)
    {
        await _contexto.Clientes.AddAsync(cliente);
        await _contexto.SaveChangesAsync();
    }

    public async Task<List<Cliente>> ListarAsync(int profissionalId)
    {
        return await _contexto.Clientes
            .AsNoTracking()
            .Where(cliente => cliente.ProfissionalId == profissionalId)
            .OrderBy(cliente => cliente.Nome)
            .ThenBy(cliente => cliente.Id)
            .ToListAsync();
    }

    public async Task<Cliente?> BuscarPorIdAsync(int id, int profissionalId)
    {
        return await _contexto.Clientes
            .FirstOrDefaultAsync(cliente =>
                cliente.Id == id
                && cliente.ProfissionalId == profissionalId);
    }

    public async Task SalvarAlteracoesAsync()
    {
        await _contexto.SaveChangesAsync();
    }

    public async Task<bool> PossuiAgendamentosAsync(int clienteId)
    {
        return await _contexto.Agendamentos
            .AnyAsync(agendamento => agendamento.ClienteId == clienteId);
    }

    public async Task RemoverAsync(Cliente cliente)
    {
        _contexto.Clientes.Remove(cliente);

        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException erroSqlite
            && erroSqlite.SqliteErrorCode == 19
            && erroSqlite.Message.Contains("FOREIGN KEY constraint failed"))
        {
            throw new ClienteComAgendamentoException();
        }
    }
}