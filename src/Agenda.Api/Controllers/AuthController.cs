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
    public AuthController(AuthService authService)
    {
        _authService = authService;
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
        var profissionalIdTexto = User.FindFirst("sub")?.Value;

        if (!int.TryParse(profissionalIdTexto, out var profissionalId) || profissionalId <= 0)
        {
            return Unauthorized();
        }

        return Ok(new { Id = profissionalId });
    }



}