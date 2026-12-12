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
        var dados = ValidarDados(request);

        var servico = new Servico
        {
            Nome = dados.Nome,
            DuracaoMinutos = dados.DuracaoMinutos,
            Preco = dados.Preco,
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

        var dados = ValidarDados(request);

        servico.Nome = dados.Nome;
        servico.DuracaoMinutos = dados.DuracaoMinutos;
        servico.Preco = dados.Preco;

        await _repository.SalvarAlteracoesAsync();

        return CriarResposta(servico);
    }

    public async Task<bool> RemoverAsync(
        int id,
        int profissionalId)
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

    private static (string Nome, int DuracaoMinutos, decimal Preco)
        ValidarDados(ServicoRequest request)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome)
            || nome.Length < 2
            || nome.Length > 100)
        {
            throw new ValidacaoException(
                "O nome deve conter entre 2 e 100 caracteres.");
        }

        var duracao = request.DuracaoMinutos
            ?? throw new ValidacaoException(
                "A duração é obrigatória.");

        var preco = request.Preco
            ?? throw new ValidacaoException(
                "O preço é obrigatório.");

        if (duracao < 5 || duracao % 5 != 0)
        {
            throw new ValidacaoException(
                "A duração deve ser de pelo menos 5 minutos e múltipla de 5.");
        }

        if (preco < 0)
        {
            throw new ValidacaoException(
                "O preço deve ser maior ou igual a zero.");
        }

        return (nome, duracao, preco);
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