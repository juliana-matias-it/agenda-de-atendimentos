using Agenda.Api.DTOs.Clientes;
using Agenda.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/clientes")]
public class ClientesController : ControllerBase
{
    private readonly ClienteService _clienteService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;

    public ClientesController(
        ClienteService clienteService,
        ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _clienteService = clienteService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ClienteResponse>> Cadastrar(
        [FromBody] ClienteRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _clienteService.CadastrarAsync(
            profissionalId,
            request);

        return StatusCode(StatusCodes.Status201Created, resposta);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ClienteResponse>>> Listar()
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _clienteService.ListarAsync(profissionalId);

        return Ok(resposta);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ClienteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClienteResponse>> Atualizar(
    int id,
    [FromBody] ClienteRequest request)
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();

        var resposta = await _clienteService.AtualizarAsync(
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

        var removida = await _clienteService.RemoverAsync(
            id,
            profissionalId);

        if (!removida)
        {
            return NotFound();
        }

        return NoContent();
    }
}