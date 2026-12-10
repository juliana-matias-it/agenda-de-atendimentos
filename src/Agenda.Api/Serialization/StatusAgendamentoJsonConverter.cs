using System.Text.Json.Serialization;
using Agenda.Api.Models;

namespace Agenda.Api.Serialization;

public class StatusAgendamentoJsonConverter
    : JsonStringEnumConverter<StatusAgendamento>
{
    public StatusAgendamentoJsonConverter()
        : base(namingPolicy: null, allowIntegerValues: false)
    {
    }
}