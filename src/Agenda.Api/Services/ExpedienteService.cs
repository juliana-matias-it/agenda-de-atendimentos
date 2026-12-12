using Agenda.Api.DTOs.Expediente;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public class ExpedienteService
{
    private readonly IExpedienteRepository _repository;

    public ExpedienteService(IExpedienteRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<ExpedienteResponse>> ListarAsync(
        int profissionalId)
    {
        var expedientes = await _repository.ListarAsync(profissionalId);

        var resposta = new List<ExpedienteResponse>();

        foreach (var expediente in expedientes)
        {
            resposta.Add(CriarResposta(expediente));
        }

        return resposta;
    }

    public async Task<ExpedienteResponse> SalvarAsync(
        int profissionalId,
        int dia,
        ExpedienteRequest request)
    {
        ValidarDia(dia);

        if (request.Inicio is null || request.Fim is null)
        {
            throw new ValidacaoException(
                "Os horários de início e fim são obrigatórios.");
        }

        var inicio = request.Inicio.Value;
        var fim = request.Fim.Value;

        if (inicio >= fim)
        {
            throw new ValidacaoException(
                "O horário de início deve ser anterior ao horário de fim.");
        }

        var diaDaSemana = (DayOfWeek)dia;

        var expediente = await _repository.BuscarPorDiaAsync(
            profissionalId,
            diaDaSemana);

        if (expediente is null)
        {
            expediente = new Expediente
            {
                ProfissionalId = profissionalId,
                DiaDaSemana = diaDaSemana,
                Inicio = inicio,
                Fim = fim
            };

            await _repository.AdicionarAsync(expediente);
        }
        else
        {
            expediente.Inicio = inicio;
            expediente.Fim = fim;
        }

        await _repository.SalvarAlteracoesAsync();

        return CriarResposta(expediente);
    }

    public async Task<bool> RemoverAsync(int profissionalId, int dia)
    {
        ValidarDia(dia);

        var expediente = await _repository.BuscarPorDiaAsync(
            profissionalId,
            (DayOfWeek)dia);

        if (expediente is null)
        {
            return false;
        }

        await _repository.RemoverAsync(expediente);
        await _repository.SalvarAlteracoesAsync();

        return true;
    }

    private static void ValidarDia(int dia)
    {
        if (dia < 0 || dia > 6)
        {
            throw new ValidacaoException(
                "O dia deve estar entre 0 (domingo) e 6 (sábado).");
        }
    }

    private static ExpedienteResponse CriarResposta(Expediente expediente)
    {
        return new ExpedienteResponse
        {
            DiaDaSemana = (int)expediente.DiaDaSemana,
            Inicio = expediente.Inicio,
            Fim = expediente.Fim
        };
    }
}