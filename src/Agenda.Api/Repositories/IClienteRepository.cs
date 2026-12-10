using Agenda.Api.Models;

namespace Agenda.Api.Repositories;

public interface IClienteRepository
{
    Task AdicionarAsync(Cliente cliente);

    Task<List<Cliente>> ListarAsync(int profissionalId);

    Task<Cliente?> BuscarPorIdAsync(int id, int profissionalId);

    Task SalvarAlteracoesAsync();

    Task<bool> PossuiAgendamentosAsync(int clienteId);

    Task RemoverAsync(Cliente cliente);
}