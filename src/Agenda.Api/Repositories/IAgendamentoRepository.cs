using Agenda.Api.Models;

namespace Agenda.Api.Repositories;

public interface IAgendamentoRepository
{
    Task<bool> PossuiConflitoAsync(
        int profissionalId,
        DateTime inicio,
        DateTime fim);

    Task<bool> TentarAdicionarAsync(Agendamento agendamento);

    Task<Agendamento?> BuscarPorIdAsync(
        int id,
        int profissionalId);

    Task<bool> TentarAlterarStatusAsync(
        int id,
        int profissionalId,
        StatusAgendamento novoStatus);
}