using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Agenda.Api.DTOs.Auth;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Agenda.Api.Tests.Endpoints;

public class AuthControllerTests : IDisposable
{
    private readonly AgendaApiFactory factory;
    private readonly HttpClient client;

    public AuthControllerTests()
    {
        factory = new AgendaApiFactory();
        factory.InicializarBanco();

        client = factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    [Fact]
    public async Task Cadastrar_ComDadosValidos_DeveRetornar201()
    {
        var request = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            request);

        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);

        using var documento = await resposta.Content
            .ReadFromJsonAsync<JsonDocument>();

        Assert.NotNull(documento);

        var cadastro = documento.RootElement;

        Assert.True(cadastro.GetProperty("id").GetInt32() > 0);
        Assert.Equal(
            request.Nome,
            cadastro.GetProperty("nome").GetString());
        Assert.Equal(
            request.Email,
            cadastro.GetProperty("email").GetString());

        Assert.False(cadastro.TryGetProperty("senha", out _));
        Assert.False(cadastro.TryGetProperty("senhaHash", out _));
    }

    [Fact]
    public async Task Cadastrar_ComSenhaCurta_DeveRetornar400()
    {
        var request = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste12"
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var documento = await resposta.Content
            .ReadFromJsonAsync<JsonDocument>();

        Assert.NotNull(documento);

        var erros = documento.RootElement.GetProperty("errors");

        Assert.True(erros.TryGetProperty("Senha", out var errosSenha));
        Assert.Contains(
            "A senha deve conter no mínimo 8 caracteres.",
            errosSenha.EnumerateArray().Select(erro => erro.GetString()));
    }

    [Fact]
    public async Task Cadastrar_ComEmailInvalido_DeveRetornar400()
    {
        var request = new CadastroRequest
        {
            Nome = "Ana",
            Email = "email-invalido",
            Senha = "Teste123!"
        };

        using var resposta = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        using var documento = await resposta.Content
            .ReadFromJsonAsync<JsonDocument>();

        Assert.NotNull(documento);

        var erros = documento.RootElement.GetProperty("errors");

        Assert.True(erros.TryGetProperty("Email", out var errosEmail));
        Assert.Contains(
            "Informe um e-mail válido.",
            errosEmail.EnumerateArray().Select(erro => erro.GetString()));
    }

    [Fact]
    public async Task Cadastrar_ComEmailJaCadastrado_DeveRetornar409()
    {
        var primeiroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };

        using var primeiraResposta = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            primeiroRequest);

        Assert.Equal(HttpStatusCode.Created, primeiraResposta.StatusCode);

        var segundoRequest = new CadastroRequest
        {
            Nome = "Maria",
            Email = "ANA@example.test",
            Senha = "Outra123!"
        };

        using var segundaResposta = await client.PostAsJsonAsync(
            "/api/auth/cadastro",
            segundoRequest);

        Assert.Equal(HttpStatusCode.Conflict, segundaResposta.StatusCode);
    }

    [Fact]
    public async Task Login_ComCredenciaisValidas_DeveRetornar200ComToken()
    {
        var cadastroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };
        using var respostaCadastro = await client.PostAsJsonAsync(
                   "/api/auth/cadastro",
                   cadastroRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var loginRequest = new LoginRequest()
        {
            Email = cadastroRequest.Email,
            Senha = cadastroRequest.Senha
        };

        using var respostaLogin = await client.PostAsJsonAsync(
                   "/api/auth/login",
                   loginRequest);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var loginResponse = await respostaLogin.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResponse);
        Assert.False(string.IsNullOrWhiteSpace(loginResponse.Token));
        Assert.True(loginResponse.ExpiraEm > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_ComSenhaIncorreta_DeveRetornar401()
    {
        var cadastroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };
        using var respostaCadastro = await client.PostAsJsonAsync(
                   "/api/auth/cadastro",
                   cadastroRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var loginRequest = new LoginRequest()
        {
            Email = cadastroRequest.Email,
            Senha = "SenhaErrada"
        };

        using var respostaLogin = await client.PostAsJsonAsync(
                   "/api/auth/login",
                   loginRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaLogin.StatusCode);

        var problema = await respostaLogin.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problema);
        Assert.Equal("E-mail ou senha inválidos.", problema.Detail);
    }

    [Fact]
    public async Task Login_ComEmailNaoCadastrado_DeveRetornar401()
    {
        var loginRequest = new LoginRequest()
        {
            Email = "EmailNaoCadastrado@mail.com",
            Senha = "SenhaErrada"
        };

        using var respostaLogin = await client.PostAsJsonAsync(
                   "/api/auth/login",
                   loginRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, respostaLogin.StatusCode);

        var problema = await respostaLogin.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problema);
        Assert.Equal("E-mail ou senha inválidos.", problema.Detail);
    }

    [Fact]
    public async Task ObterProfissionalAutenticada_SemToken_DeveRetornar401()
    {
        using var resposta = await client.GetAsync(
            "/api/auth/profissional-autenticada");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task ObterProfissionalAutenticada_ComTokenValido_DeveRetornar200()
    {
        var cadastroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };
        using var respostaCadastro = await client.PostAsJsonAsync(
                   "/api/auth/cadastro",
                   cadastroRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var loginRequest = new LoginRequest()
        {
            Email = cadastroRequest.Email,
            Senha = cadastroRequest.Senha
        };

        using var respostaLogin = await client.PostAsJsonAsync(
                   "/api/auth/login",
                   loginRequest);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var loginResponse = await respostaLogin.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResponse);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginResponse.Token);

        using var resposta = await client.GetAsync(
            "/api/auth/profissional-autenticada");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        var cadastroResponse = await respostaCadastro.Content.ReadFromJsonAsync<CadastroResponse>();
        Assert.NotNull(cadastroResponse);

        using var documento = await resposta.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(documento);
        var profissionalId = documento.RootElement.GetProperty("id").GetInt32();
        Assert.Equal(cadastroResponse.Id, profissionalId);
    }

    [Fact]
    public async Task ObterProfissionalAutenticada_ComAssinaturaInvalida_DeveRetornar401()
    {
        var cadastroRequest = new CadastroRequest
        {
            Nome = "Ana",
            Email = "ana@example.test",
            Senha = "Teste123!"
        };
        using var respostaCadastro = await client.PostAsJsonAsync(
                   "/api/auth/cadastro",
                   cadastroRequest);

        Assert.Equal(HttpStatusCode.Created, respostaCadastro.StatusCode);

        var loginRequest = new LoginRequest()
        {
            Email = cadastroRequest.Email,
            Senha = cadastroRequest.Senha
        };

        using var respostaLogin = await client.PostAsJsonAsync(
                   "/api/auth/login",
                   loginRequest);

        Assert.Equal(HttpStatusCode.OK, respostaLogin.StatusCode);

        var loginResponse = await respostaLogin.Content.ReadFromJsonAsync<LoginResponse>();

        Assert.NotNull(loginResponse);

        var partesToken = loginResponse.Token.Split('.');
        var assinaturaOriginal = partesToken[2];
        var novoCaractere = assinaturaOriginal[0] == 'A' ? 'B' : 'A';
        partesToken[2] = novoCaractere + assinaturaOriginal.Substring(1);
        var tokenAlterado = string.Join(".", partesToken);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenAlterado);

        using var resposta = await client.GetAsync(
            "/api/auth/profissional-autenticada");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task ObterProfissionalAutenticada_ComTokenExpirado_DeveRetornar401()
    {
        var configuracao = factory.Services
    .GetRequiredService<IConfiguration>();

        var chave = configuracao["Jwt:Chave"];

        if (string.IsNullOrWhiteSpace(chave))
        {
            throw new InvalidOperationException("Chave ausente.");
        }

        var chaveBytes = Convert.FromBase64String(chave);
        var chaveDeSeguranca = new SymmetricSecurityKey(chaveBytes);
        var credenciaisDeAssinatura = new SigningCredentials(chaveDeSeguranca, SecurityAlgorithms.HmacSha256);

        Claim[] claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "1")

        };

        var horaAtual = DateTime.UtcNow;
        var token = new JwtSecurityToken(
       issuer: configuracao["Jwt:Issuer"],
       audience: configuracao["Jwt:Audience"],
       claims: claims,
       notBefore: horaAtual.AddMinutes(-10),
       expires: horaAtual.AddMinutes(-5),
       signingCredentials: credenciaisDeAssinatura);
        var handler = new JwtSecurityTokenHandler();
        var tokenTexto = handler.WriteToken(token);
        client.DefaultRequestHeaders.Authorization =
           new AuthenticationHeaderValue("Bearer", tokenTexto);

        using var resposta = await client.GetAsync(
           "/api/auth/profissional-autenticada");

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);

    }
}