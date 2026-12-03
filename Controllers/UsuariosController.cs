using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MinhaApi.Configuration;
using MinhaApi.DTOs.Usuario;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Controllers;

/// <summary>
/// Cadastro, login e redefinição de senha (públicos) e dados do próprio usuário.
/// Cada usuário só acessa os próprios dados; o administrador acessa todos.
/// </summary>
[ApiController]
[Authorize]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private const int TamanhoMinimoSenha = 6;

    private readonly IUsuarioService _service;
    private readonly ITokenService _tokenService;

    public UsuariosController(IUsuarioService service, ITokenService tokenService)
    {
        _service = service;
        _tokenService = tokenService;
    }

    /// <summary>Cria a conta e já devolve o token, para a pessoa entrar direto. 409 se o e-mail já existir.</summary>
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.LimiteAutenticacao)]
    [HttpPost]
    public IActionResult Criar(UsuarioCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome) || string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { message = "Nome e e-mail são obrigatórios." });
        if (SenhaCurta(dto.Senha))
            return BadRequest(new { message = $"A senha deve ter pelo menos {TamanhoMinimoSenha} caracteres." });

        try
        {
            var criado = _service.Criar(dto);
            return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, ComToken(criado));
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    /// <summary>Login com e-mail e senha. Devolve o token JWT.</summary>
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.LimiteAutenticacao)]
    [HttpPost("login")]
    public async Task<IActionResult> Login(UsuarioLoginDto dto)
    {
        var usuario = await _service.AutenticarAsync(dto);
        return usuario == null
            ? Unauthorized(new { message = "E-mail ou senha incorretos." })
            : Ok(ComToken(usuario));
    }

    /// <summary>
    /// Envia um link de redefinição para o e-mail, se ele estiver cadastrado.
    /// A resposta é sempre a mesma, para não revelar quais e-mails existem.
    /// </summary>
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.LimiteAutenticacao)]
    [HttpPost("esqueci-senha")]
    public async Task<IActionResult> EsqueciSenha(EsqueciSenhaDto dto, [FromServices] IPasswordResetService reset)
    {
        if (string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { message = "Informe o e-mail." });

        await reset.SolicitarAsync(dto.Email);
        return Ok(new { message = "Se o e-mail estiver cadastrado, você vai receber um link para redefinir a senha." });
    }

    /// <summary>Troca a senha usando o token do link recebido por e-mail.</summary>
    [AllowAnonymous]
    [EnableRateLimiting(ServiceCollectionExtensions.LimiteAutenticacao)]
    [HttpPost("redefinir-senha")]
    public async Task<IActionResult> RedefinirSenha(RedefinirSenhaDto dto, [FromServices] IPasswordResetService reset)
    {
        if (SenhaCurta(dto.NovaSenha))
            return BadRequest(new { message = $"A senha deve ter pelo menos {TamanhoMinimoSenha} caracteres." });

        return await reset.RedefinirAsync(dto.Token, dto.NovaSenha)
            ? Ok(new { message = "Senha alterada. Você já pode entrar com a nova senha." })
            : BadRequest(new { message = "Link inválido ou expirado. Peça um novo link de redefinição." });
    }

    /// <summary>Lista todos os usuários (somente administradores).</summary>
    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpGet]
    public IActionResult Listar() => Ok(_service.Listar());

    [HttpGet("{id}")]
    public async Task<IActionResult> ObterPorId(Guid id)
    {
        if (!PodeAcessar(id)) return Forbid();

        var usuario = await _service.ObterPorIdAsync(id);
        return usuario == null ? NotFound() : Ok(usuario);
    }

    [HttpPut]
    public IActionResult Atualizar(UsuarioUpdateDto dto)
    {
        if (!PodeAcessar(dto.Id)) return Forbid();

        var atualizado = _service.Atualizar(dto);
        return atualizado == null ? NotFound() : Ok(atualizado);
    }

    /// <summary>Exclusão lógica da conta.</summary>
    [HttpDelete("{id}")]
    public IActionResult Remover(Guid id)
    {
        if (!PodeAcessar(id)) return Forbid();
        return _service.Remover(id) ? NoContent() : NotFound();
    }

    private bool PodeAcessar(Guid usuarioId) => User.EhAdmin() || User.ObterUsuarioId() == usuarioId;

    private static bool SenhaCurta(string? senha) => string.IsNullOrEmpty(senha) || senha.Length < TamanhoMinimoSenha;

    // "usuarioId" e "id" trazem o mesmo valor: o frontend usa "usuarioId"
    private object ComToken(UsuarioResponseDto u) =>
        new { id = u.Id, usuarioId = u.Id, nome = u.Nome, email = u.Email, token = _tokenService.GerarToken(u) };
}
