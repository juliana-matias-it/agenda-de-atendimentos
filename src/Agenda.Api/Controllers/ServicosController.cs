using Agenda.Api.DTOs.Servicos;
using Agenda.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/servicos")]
public class ServicosController : ControllerBase
{
    private readonly ServicoService _servicoService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;

    public ServicosController(
        ServicoService servicoService,
        ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _servicoService = servicoService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ServicoResponse>> Cadastrar(
        [FromBody] ServicoRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _servicoService.CadastrarAsync(
            profissionalId,
            request);

        return StatusCode(StatusCodes.Status201Created, resposta);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ServicoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ServicoResponse>>> Listar()
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _servicoService.ListarAsync(profissionalId);

        return Ok(resposta);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ServicoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ServicoResponse>> Atualizar(
        int id,
        [FromBody] ServicoRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _servicoService.AtualizarAsync(
            id,
            profissionalId,
            request);

        if (resposta is null)
        {
            return NotFound();
        }

        return Ok(resposta);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remover(int id)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var removido = await _servicoService.RemoverAsync(
            id,
            profissionalId);

        if (!removido)
        {
            return NotFound();
        }

        return NoContent();
    }
}