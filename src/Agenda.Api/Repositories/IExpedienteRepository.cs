using Agenda.Api.Models;

namespace Agenda.Api.Repositories;

public interface IExpedienteRepository
{
    Task<List<Expediente>> ListarAsync(int profissionalId);

    Task<Expediente?> BuscarPorDiaAsync(
        int profissionalId,
        DayOfWeek dia);

    Task AdicionarAsync(Expediente expediente);

    Task RemoverAsync(Expediente expediente);

    Task SalvarAlteracoesAsync();
}