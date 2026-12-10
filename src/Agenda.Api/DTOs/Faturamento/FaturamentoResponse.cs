namespace Agenda.Api.DTOs.Faturamento;

public class FaturamentoResponse
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public int Quantidade { get; set; }
    public decimal Total { get; set; }
}