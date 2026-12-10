namespace Agenda.Api.Exceptions;

public class ConflitoAgendamentoException : Exception
{
    public ConflitoAgendamentoException()
        : base("Já existe um agendamento nesse intervalo.")
    {
    }
}