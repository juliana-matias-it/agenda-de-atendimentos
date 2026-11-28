namespace Agenda.Api.Services;

using Agenda.Api.DTOs.Auth;
using Agenda.Api.Models;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

public class TokenService
{
    private readonly IConfiguration _configuration;

    public TokenService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public LoginResponse GerarToken(Profissional profissional)
    {
        var chave = _configuration["Jwt:Chave"];

        if (string.IsNullOrWhiteSpace(chave))
        {
            throw new InvalidOperationException("A chave de assinatura JWT não foi configurada.");
        }

        var issuer = _configuration["Jwt:Issuer"];
        var audience = _configuration["Jwt:Audience"];
        var expiracaoMinutosTexto = _configuration["Jwt:ExpiracaoMinutos"];

        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("O emissor e a audiência do JWT devem ser configurados.");
        }

        if (!int.TryParse(expiracaoMinutosTexto, out var expiracaoMinutos) || expiracaoMinutos <= 0)
        {
            throw new InvalidOperationException("A expiração do JWT deve ser um número inteiro maior que zero.");
        }

        var expiraEm = DateTimeOffset.UtcNow.AddMinutes(expiracaoMinutos);
        var chaveBytes = Convert.FromBase64String(chave);
        var chaveDeSeguranca = new SymmetricSecurityKey(chaveBytes);
        var credenciaisDeAssinatura = new SigningCredentials(chaveDeSeguranca, SecurityAlgorithms.HmacSha256);
        Claim[] claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, profissional.Id.ToString())
        };
        var token = new JwtSecurityToken(
        issuer: issuer,
        audience: audience,
        claims: claims,
        expires: expiraEm.UtcDateTime,
        signingCredentials: credenciaisDeAssinatura);
        var handler = new JwtSecurityTokenHandler();
        var tokenTexto = handler.WriteToken(token);

        return new LoginResponse()
        {
            Token = tokenTexto,
            ExpiraEm = expiraEm

        };
    }
}