using System.Globalization;
using Agenda.Api.DTOs.Agendamentos;
using Agenda.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/agendamentos")]
public class AgendamentosController : ControllerBase
{
    private readonly AgendamentoService _agendamentoService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;

    public AgendamentosController(
        AgendamentoService agendamentoService,
        ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _agendamentoService = agendamentoService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AgendamentoResponse>> Criar(
        [FromBody] CriarAgendamentoRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _agendamentoService.CriarAsync(
            profissionalId,
            request);

        if (resposta is null)
        {
            return NotFound();
        }

        return StatusCode(StatusCodes.Status201Created, resposta);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<AgendamentoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<AgendamentoResponse>>> ListarPorDia(
        [FromQuery] string? data)
    {
        var dataValida = DateOnly.TryParseExact(
            data,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var dia);

        if (!dataValida)
        {
            ModelState.AddModelError(
                "data",
                "Informe uma data válida no formato yyyy-MM-dd.");

            return ValidationProblem(ModelState);
        }

        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _agendamentoService.ListarPorDiaAsync(
            profissionalId,
            dia);

        return Ok(resposta);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(typeof(AgendamentoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AgendamentoResponse>> AlterarStatus(
        int id,
        [FromBody] AlterarStatusRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _agendamentoService.AlterarStatusAsync(
            id,
            profissionalId,
            request);

        if (resposta is null)
        {
            return NotFound();
        }

        return Ok(resposta);
    }
}