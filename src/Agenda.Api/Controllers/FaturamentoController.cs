using Agenda.Api.DTOs.Faturamento;
using Agenda.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/faturamento")]
public class FaturamentoController : ControllerBase
{
    private readonly FaturamentoService _faturamentoService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;

    public FaturamentoController(
        FaturamentoService faturamentoService,
        ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _faturamentoService = faturamentoService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(FaturamentoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<FaturamentoResponse>> Consultar(
        [FromQuery] int? ano,
        [FromQuery] int? mes)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _faturamentoService.ConsultarAsync(
            profissionalId,
            ano,
            mes);

        return Ok(resposta);
    }
}