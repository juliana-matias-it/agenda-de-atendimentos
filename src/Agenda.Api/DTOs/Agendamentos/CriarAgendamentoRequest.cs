using System.ComponentModel.DataAnnotations;

namespace Agenda.Api.DTOs.Agendamentos;

public class CriarAgendamentoRequest
{
    [Required(ErrorMessage = "A cliente é obrigatória.")]
    [Range(1, int.MaxValue, ErrorMessage = "Informe um id de cliente válido.")]
    public int? ClienteId { get; set; }

    [Required(ErrorMessage = "O serviço é obrigatório.")]
    [Range(1, int.MaxValue, ErrorMessage = "Informe um id de serviço válido.")]
    public int? ServicoId { get; set; }

    [Required(ErrorMessage = "O início é obrigatório.")]
    public DateTime? Inicio { get; set; }
}