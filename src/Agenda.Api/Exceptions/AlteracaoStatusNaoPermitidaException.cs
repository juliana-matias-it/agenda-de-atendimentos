namespace Agenda.Api.Exceptions;

public class AlteracaoStatusNaoPermitidaException : Exception
{
    public AlteracaoStatusNaoPermitidaException()
        : base(
            "Só é permitido alterar um agendamento com status Agendado " +
            "para Concluido, Cancelado ou Faltou.")
    {
    }
}