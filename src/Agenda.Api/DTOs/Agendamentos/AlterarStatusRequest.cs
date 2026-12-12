using System.ComponentModel.DataAnnotations;
using Agenda.Api.Models;

namespace Agenda.Api.DTOs.Agendamentos;

public class AlterarStatusRequest
{
    [Required(ErrorMessage = "O status é obrigatório.")]
    public StatusAgendamento? Status { get; set; }
}