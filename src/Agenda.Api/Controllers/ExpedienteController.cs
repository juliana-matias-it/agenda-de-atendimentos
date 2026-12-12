using Agenda.Api.DTOs.Expediente;
using Agenda.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/expediente")]
public class ExpedienteController : ControllerBase
{
    private readonly ExpedienteService _expedienteService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;

    public ExpedienteController(
        ExpedienteService expedienteService,
        ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _expedienteService = expedienteService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ExpedienteResponse>>> Listar()
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _expedienteService.ListarAsync(profissionalId);

        return Ok(resposta);
    }

    [HttpPut("{dia:int}")]
    public async Task<ActionResult<ExpedienteResponse>> Salvar(
        int dia,
        [FromBody] ExpedienteRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _expedienteService.SalvarAsync(
            profissionalId,
            dia,
            request);

        return Ok(resposta);
    }

    [HttpDelete("{dia:int}")]
    public async Task<IActionResult> Remover(int dia)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var removido = await _expedienteService.RemoverAsync(
            profissionalId,
            dia);

        if (!removido)
        {
            return NotFound();
        }

        return NoContent();
    }
}