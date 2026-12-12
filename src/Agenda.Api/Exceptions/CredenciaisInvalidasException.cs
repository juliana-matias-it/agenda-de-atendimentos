namespace Agenda.Api.Exceptions;

public class CredenciaisInvalidasException : Exception
{
    public CredenciaisInvalidasException(string mensagem)
        : base(mensagem)
    {
    }
}