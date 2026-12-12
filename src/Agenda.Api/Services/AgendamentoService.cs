using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public class AgendamentoService
{
    private readonly IAgendamentoRepository _agendamentoRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IServicoRepository _servicoRepository;
    private readonly IExpedienteRepository _expedienteRepository;

    public AgendamentoService(
        IAgendamentoRepository agendamentoRepository,
        IClienteRepository clienteRepository,
        IServicoRepository servicoRepository,
        IExpedienteRepository expedienteRepository)
    {
        _agendamentoRepository = agendamentoRepository;
        _clienteRepository = clienteRepository;
        _servicoRepository = servicoRepository;
        _expedienteRepository = expedienteRepository;
    }

    public async Task<AgendamentoResponse?> CriarAsync(
        int profissionalId,
        CriarAgendamentoRequest request)
    {
        if (!request.ClienteId.HasValue
            || !request.ServicoId.HasValue
            || !request.Inicio.HasValue)
        {
            throw new ValidacaoException(
                "Cliente, serviço e início são obrigatórios.");
        }

        var clienteId = request.ClienteId.Value;
        var servicoId = request.ServicoId.Value;
        var inicio = request.Inicio.Value;

        if (clienteId <= 0 || servicoId <= 0)
        {
            throw new ValidacaoException(
                "Os ids de cliente e serviço devem ser maiores que zero.");
        }

        if (inicio.Kind != DateTimeKind.Unspecified)
        {
            throw new ValidacaoException(
                "Informe o início no horário local da agenda, sem sufixo de fuso.");
        }

        var cliente = await _clienteRepository.BuscarPorIdAsync(
            clienteId,
            profissionalId);

        if (cliente is null)
        {
            return null;
        }

        var servico = await _servicoRepository.BuscarPorIdAsync(
            servicoId,
            profissionalId);

        if (servico is null)
        {
            return null;
        }

        var expediente = await _expedienteRepository.BuscarPorDiaAsync(
            profissionalId,
            inicio.DayOfWeek);

        if (expediente is null)
        {
            throw new ValidacaoException(
                "Não há expediente definido para esse dia da semana.");
        }

        DateTime fim;

        try
        {
            fim = inicio.AddMinutes(servico.DuracaoMinutos);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new ValidacaoException(
                "O início informado não permite calcular o fim do atendimento.");
        }

        if (fim <= inicio || fim.Date != inicio.Date)
        {
            throw new ValidacaoException(
                "O atendimento deve começar e terminar no mesmo dia.");
        }

        var horarioInicio = TimeOnly.FromDateTime(inicio);
        var horarioFim = TimeOnly.FromDateTime(fim);

        if (horarioInicio < expediente.Inicio
            || horarioFim > expediente.Fim)
        {
            throw new ValidacaoException(
                "O atendimento deve ocorrer dentro do expediente.");
        }

        var possuiConflito = await _agendamentoRepository
            .PossuiConflitoAsync(profissionalId, inicio, fim);

        if (possuiConflito)
        {
            throw new ConflitoAgendamentoException();
        }

        var agendamento = new Agendamento
        {
            ProfissionalId = profissionalId,
            ClienteId = cliente.Id,
            ServicoId = servico.Id,
            Inicio = inicio,
            Fim = fim,
            PrecoAplicado = servico.Preco,
            Status = StatusAgendamento.Agendado
        };

        var adicionado = await _agendamentoRepository
            .TentarAdicionarAsync(agendamento);

        if (!adicionado)
        {
            throw new ConflitoAgendamentoException();
        }

        return CriarResposta(
            agendamento,
            cliente.Nome,
            servico.Nome);
    }

    public async Task<AgendamentoResponse?> AlterarStatusAsync(
        int id,
        int profissionalId,
        AlterarStatusRequest request)
    {
        if (!request.Status.HasValue)
        {
            throw new ValidacaoException("O status é obrigatório.");
        }

        var novoStatus = request.Status.Value;

        if (!Enum.IsDefined(novoStatus))
        {
            throw new ValidacaoException("O status informado é inválido.");
        }

        var agendamento = await _agendamentoRepository.BuscarPorIdAsync(
            id,
            profissionalId);

        if (agendamento is null)
        {
            return null;
        }

        if (agendamento.Status != StatusAgendamento.Agendado
            || novoStatus == StatusAgendamento.Agendado)
        {
            throw new AlteracaoStatusNaoPermitidaException();
        }

        var cliente = await _clienteRepository.BuscarPorIdAsync(
            agendamento.ClienteId,
            profissionalId);

        var servico = await _servicoRepository.BuscarPorIdAsync(
            agendamento.ServicoId,
            profissionalId);

        if (cliente is null || servico is null)
        {
            return null;
        }

        var alterado = await _agendamentoRepository.TentarAlterarStatusAsync(
            id,
            profissionalId,
            novoStatus);

        if (!alterado)
        {
            throw new AlteracaoStatusNaoPermitidaException();
        }

        agendamento.Status = novoStatus;

        return CriarResposta(
            agendamento,
            cliente.Nome,
            servico.Nome);
    }

    public async Task<List<AgendamentoResponse>> ListarPorDiaAsync(
        int profissionalId,
        DateOnly data)
    {
        if (data == DateOnly.MaxValue)
        {
            throw new ValidacaoException(
                "A data deve permitir calcular o início do próximo dia.");
        }

        var inicioPeriodo = data.ToDateTime(TimeOnly.MinValue);
        var fimPeriodo = inicioPeriodo.AddDays(1);

        return await _agendamentoRepository.ListarPorPeriodoAsync(
            profissionalId,
            inicioPeriodo,
            fimPeriodo);
    }

    private static AgendamentoResponse CriarResposta(
        Agendamento agendamento,
        string nomeCliente,
        string nomeServico)
    {
        return new AgendamentoResponse
        {
            Id = agendamento.Id,
            ClienteId = agendamento.ClienteId,
            NomeCliente = nomeCliente,
            ServicoId = agendamento.ServicoId,
            NomeServico = nomeServico,
            Inicio = agendamento.Inicio,
            Fim = agendamento.Fim,
            PrecoAplicado = agendamento.PrecoAplicado,
            Status = agendamento.Status
        };
    }
}