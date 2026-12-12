using Agenda.Api.Models;

namespace Agenda.Api.Repositories;

public interface IServicoRepository
{
    Task AdicionarAsync(Servico servico);

    Task<List<Servico>> ListarAsync(int profissionalId);

    Task<Servico?> BuscarPorIdAsync(int id, int profissionalId);

    Task SalvarAlteracoesAsync();

    Task<bool> PossuiAgendamentosAsync(int servicoId);

    Task RemoverAsync(Servico servico);
}