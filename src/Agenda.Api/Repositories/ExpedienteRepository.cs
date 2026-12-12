using Agenda.Api.Data;
using Agenda.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Repositories;

public class ExpedienteRepository : IExpedienteRepository
{
    private readonly AgendaDbContext _contexto;

    public ExpedienteRepository(AgendaDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<List<Expediente>> ListarAsync(int profissionalId)
    {
        return await _contexto.Expedientes
            .AsNoTracking()
            .Where(expediente =>
                expediente.ProfissionalId == profissionalId)
            .OrderBy(expediente => expediente.DiaDaSemana)
            .ToListAsync();
    }

    public async Task<Expediente?> BuscarPorDiaAsync(
        int profissionalId,
        DayOfWeek dia)
    {
        return await _contexto.Expedientes
            .FirstOrDefaultAsync(expediente =>
                expediente.ProfissionalId == profissionalId
                && expediente.DiaDaSemana == dia);
    }

    public async Task AdicionarAsync(Expediente expediente)
    {
        await _contexto.Expedientes.AddAsync(expediente);
    }

    public Task RemoverAsync(Expediente expediente)
    {
        _contexto.Expedientes.Remove(expediente);

        return Task.CompletedTask;
    }

    public async Task SalvarAlteracoesAsync()
    {
        await _contexto.SaveChangesAsync();
    }
}