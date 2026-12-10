namespace Agenda.Api.Exceptions;

public class ClienteComAgendamentoException : Exception
{
    public ClienteComAgendamentoException()
        : base("Não é possível excluir uma cliente com agendamentos vinculados.")
    {
    }
}