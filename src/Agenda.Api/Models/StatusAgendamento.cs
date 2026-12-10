using System.Text.Json.Serialization;
using Agenda.Api.Serialization;

namespace Agenda.Api.Models;

[JsonConverter(typeof(StatusAgendamentoJsonConverter))]
public enum StatusAgendamento
{
    Agendado = 0,
    Concluido = 1,
    Cancelado = 2,
    Faltou = 3
}