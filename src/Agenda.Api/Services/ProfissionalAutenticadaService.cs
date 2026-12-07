using Agenda.Api.Exceptions;

namespace Agenda.Api.Services;

public class ProfissionalAutenticadaService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ProfissionalAutenticadaService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int ObterId()
    {
        var usuario = _httpContextAccessor.HttpContext?.User;

        if (usuario?.Identity?.IsAuthenticated != true)
        {
            throw new CredenciaisInvalidasException("Autenticação necessária.");
        }

        var profissionalIdTexto = usuario.FindFirst("sub")?.Value;
        if (!int.TryParse(profissionalIdTexto, out var profissionalId)
               || profissionalId <= 0)
        {
            throw new CredenciaisInvalidasException("Identificação da profissional inválida.");
        }
        return profissionalId;
    }
}