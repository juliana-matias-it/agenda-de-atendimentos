using Microsoft.AspNetCore.Mvc;
using Agenda.Api.Services;
using Agenda.Api.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;

namespace Agenda.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    private readonly ProfissionalAutenticadaService _profissionalAutenticadaService;
    public AuthController(AuthService authService, ProfissionalAutenticadaService profissionalAutenticadaService)
    {
        _authService = authService;
        _profissionalAutenticadaService = profissionalAutenticadaService;
    }

    [AllowAnonymous]
    [HttpPost("cadastro")]
    public async Task<ActionResult<CadastroResponse>> Cadastrar(
        [FromBody] CadastroRequest request)
    {
        var resposta = await _authService.CadastrarAsync(request);

        return StatusCode(StatusCodes.Status201Created, resposta);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var resposta = await _authService.ValidarLoginAsync(request);
        return Ok(resposta);
    }

    [HttpGet("profissional-autenticada")]
    [Authorize]
    public IActionResult ObterProfissionalAutenticada()
    {
        var profissionalId = _profissionalAutenticadaService.ObterId();
        return Ok(new { Id = profissionalId });
    }



}