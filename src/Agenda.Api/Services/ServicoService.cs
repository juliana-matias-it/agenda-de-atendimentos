using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public class ServicoService
{
    private readonly IServicoRepository _repository;

    public ServicoService(IServicoRepository repository)
    {
        _repository = repository;
    }

    public async Task<ServicoResponse> CadastrarAsync(
        int profissionalId,
        ServicoRequest request)
    {
        ValidarDados(request);

        var servico = new Servico
        {
            Nome = request.Nome.Trim(),
            DuracaoMinutos = request.DuracaoMinutos.Value,
            Preco = request.Preco.Value,
            ProfissionalId = profissionalId
        };

        await _repository.AdicionarAsync(servico);

        return CriarResposta(servico);
    }

    public async Task<List<ServicoResponse>> ListarAsync(
        int profissionalId)
    {
        var servicos = await _repository.ListarAsync(profissionalId);

        var resposta = new List<ServicoResponse>();

        foreach (var servico in servicos)
        {
            resposta.Add(CriarResposta(servico));
        }

        return resposta;
    }

    public async Task<ServicoResponse?> AtualizarAsync(
        int id,
        int profissionalId,
        ServicoRequest request)
    {
        var servico = await _repository.BuscarPorIdAsync(
            id,
            profissionalId);

        if (servico is null)
        {
            return null;
        }

        ValidarDados(request);

        servico.Nome = request.Nome.Trim();
        servico.DuracaoMinutos = request.DuracaoMinutos.Value;
        servico.Preco = request.Preco.Value;

        await _repository.SalvarAlteracoesAsync();

        return CriarResposta(servico);
    }

    public async Task<bool> RemoverAsync(int id, int profissionalId)
    {
        var servico = await _repository.BuscarPorIdAsync(
            id,
            profissionalId);

        if (servico is null)
        {
            return false;
        }

        var possuiAgendamentos = await _repository
            .PossuiAgendamentosAsync(servico.Id);

        if (possuiAgendamentos)
        {
            throw new ServicoComAgendamentoException();
        }

        await _repository.RemoverAsync(servico);

        return true;
    }

    private static void ValidarDados(ServicoRequest request)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome)
            || nome.Length < 2
            || nome.Length > 100)
        {
            throw new ValidacaoException(
                "O nome deve conter entre 2 e 100 caracteres.");
        }

        if (!request.DuracaoMinutos.HasValue)
        {
            throw new ValidacaoException("A duração é obrigatória.");
        }

        if (!request.Preco.HasValue)
        {
            throw new ValidacaoException("O preço é obrigatório.");
        }

        var duracao = request.DuracaoMinutos.Value;

        if (duracao < 5 || duracao % 5 != 0)
        {
            throw new ValidacaoException(
                "A duração deve ser de pelo menos 5 minutos e múltipla de 5.");
        }

        if (request.Preco.Value < 0)
        {
            throw new ValidacaoException(
                "O preço deve ser maior ou igual a zero.");
        }
    }

    private static ServicoResponse CriarResposta(Servico servico)
    {
        return new ServicoResponse
        {
            Id = servico.Id,
            Nome = servico.Nome,
            DuracaoMinutos = servico.DuracaoMinutos,
            Preco = servico.Preco
        };
    }
}