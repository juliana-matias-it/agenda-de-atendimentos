namespace Agenda.Api.Exceptions;

public class ServicoComAgendamentoException : Exception
{
    public ServicoComAgendamentoException()
        : base("Não é possível excluir um serviço com agendamentos vinculados.")
    {
    }
}