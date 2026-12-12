using Agenda.Api.DTOs.Clientes;
using Agenda.Api.Exceptions;
using Agenda.Api.Models;
using Agenda.Api.Repositories;

namespace Agenda.Api.Services;

public class ClienteService
{
    private readonly IClienteRepository _repository;

    public ClienteService(IClienteRepository repository)
    {
        _repository = repository;
    }

    public async Task<ClienteResponse> CadastrarAsync(
        int profissionalId,
        ClienteRequest request)
    {
        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome)
            || nome.Length < 2
            || nome.Length > 100)
        {
            throw new ValidacaoException(
                "O nome deve conter entre 2 e 100 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(request.Telefone))
        {
            throw new ValidacaoException(
                "O telefone é obrigatório.");
        }

        var cliente = new Cliente
        {
            Nome = nome,
            Telefone = request.Telefone,
            ProfissionalId = profissionalId
        };

        await _repository.AdicionarAsync(cliente);

        return new ClienteResponse
        {
            Id = cliente.Id,
            Nome = cliente.Nome,
            Telefone = cliente.Telefone
        };
    }

    public async Task<List<ClienteResponse>> ListarAsync(int profissionalId)
    {
        var clientes = await _repository.ListarAsync(profissionalId);

        var resposta = new List<ClienteResponse>();

        foreach (var cliente in clientes)
        {
            resposta.Add(new ClienteResponse
            {
                Id = cliente.Id,
                Nome = cliente.Nome,
                Telefone = cliente.Telefone
            });
        }

        return resposta;
    }

    public async Task<ClienteResponse?> AtualizarAsync(
    int id,
    int profissionalId,
    ClienteRequest request)
    {
        var cliente = await _repository.BuscarPorIdAsync(id, profissionalId);

        if (cliente is null)
        {
            return null;
        }

        var nome = request.Nome?.Trim();

        if (string.IsNullOrWhiteSpace(nome)
            || nome.Length < 2
            || nome.Length > 100)
        {
            throw new ValidacaoException(
                "O nome deve conter entre 2 e 100 caracteres.");
        }

        if (string.IsNullOrWhiteSpace(request.Telefone))
        {
            throw new ValidacaoException("O telefone é obrigatório.");
        }

        cliente.Nome = nome;
        cliente.Telefone = request.Telefone;

        await _repository.SalvarAlteracoesAsync();

        return new ClienteResponse
        {
            Id = cliente.Id,
            Nome = cliente.Nome,
            Telefone = cliente.Telefone
        };
    }

    public async Task<bool> RemoverAsync(int id, int profissionalId)
    {
        var cliente = await _repository.BuscarPorIdAsync(id, profissionalId);

        if (cliente is null)
        {
            return false;
        }

        var possuiAgendamentos = await _repository
            .PossuiAgendamentosAsync(cliente.Id);

        if (possuiAgendamentos)
        {
            throw new ClienteComAgendamentoException();
        }

        await _repository.RemoverAsync(cliente);

        return true;
    }
}