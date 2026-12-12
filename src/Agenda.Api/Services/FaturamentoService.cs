using Agenda.Api.DTOs.Faturamento;
using Agenda.Api.Exceptions;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public class FaturamentoService
{
    private readonly IAgendamentoRepository _agendamentoRepository;

    public FaturamentoService(
        IAgendamentoRepository agendamentoRepository)
    {
        _agendamentoRepository = agendamentoRepository;
    }

    public async Task<FaturamentoResponse> ConsultarAsync(
        int profissionalId,
        int? ano,
        int? mes)
    {
        if (!ano.HasValue || !mes.HasValue)
        {
            throw new ValidacaoException(
                "O ano e o mês são obrigatórios.");
        }

        var anoInformado = ano.Value;
        var mesInformado = mes.Value;

        if (anoInformado < 1 || anoInformado > 9999)
        {
            throw new ValidacaoException(
                "O ano deve estar entre 1 e 9999.");
        }

        if (mesInformado < 1 || mesInformado > 12)
        {
            throw new ValidacaoException(
                "O mês deve estar entre 1 e 12.");
        }

        if (anoInformado == 9999 && mesInformado == 12)
        {
            throw new ValidacaoException(
                "O período deve permitir calcular o início do mês seguinte.");
        }

        var inicioPeriodo = new DateTime(
            anoInformado,
            mesInformado,
            1);

        var fimPeriodo = inicioPeriodo.AddMonths(1);

        return await _agendamentoRepository.ConsultarFaturamentoAsync(
            profissionalId,
            inicioPeriodo,
            fimPeriodo);
    }
}