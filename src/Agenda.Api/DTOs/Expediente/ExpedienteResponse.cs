namespace Agenda.Api.DTOs.Expediente;

public class ExpedienteResponse
{
    public int DiaDaSemana { get; set; }
    public TimeOnly Inicio { get; set; }
    public TimeOnly Fim { get; set; }
}