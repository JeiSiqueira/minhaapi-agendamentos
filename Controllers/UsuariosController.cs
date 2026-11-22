using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MinhaApi.DTOs.Usuario;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Interfaces;
using System;
using System.Threading.Tasks;

[ApiController]
[Authorize]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _service;
    private readonly ITokenService _tokenService;

    public UsuariosController(IUsuarioService service, ITokenService tokenService)
    {
        _service = service;
        _tokenService = tokenService;
    }

    private bool EhAdmin => User.IsInRole("admin");

    // Cadastro: público, já devolve o token para o usuário entrar direto
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost]
    public IActionResult Criar(UsuarioCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Nome) || string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest(new { message = "Nome e e-mail são obrigatórios." });
        if (string.IsNullOrEmpty(dto.Senha) || dto.Senha.Length < 6)
            return BadRequest(new { message = "A senha deve ter pelo menos 6 caracteres." });

        try
        {
            var created = _service.Criar(dto);
            var token = _tokenService.GerarToken(created);
            return CreatedAtAction(nameof(GetById), new { id = created.Id },
                new { id = created.Id, usuarioId = created.Id, nome = created.Nome, email = created.Email, token });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(UsuarioLoginDto dto)
    {
        var user = await _service.AutenticarAsync(dto);
        if (user == null) return Unauthorized(new { message = "Credenciais inválidas" });

        var token = _tokenService.GerarToken(user);
        return Ok(new { usuarioId = user.Id, nome = user.Nome, email = user.Email, token });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        if (!EhAdmin && User.ObterUsuarioId() != id) return Forbid();
        var u = await _service.ObterPorIdAsync(id);
        if (u == null) return NotFound();
        return Ok(u);
    }

    [HttpPut]
    public IActionResult Atualizar(UsuarioUpdateDto dto)
    {
        if (!EhAdmin && User.ObterUsuarioId() != dto.Id) return Forbid();
        var updated = _service.Atualizar(dto);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id}")]
    public IActionResult Remover(Guid id)
    {
        if (!EhAdmin && User.ObterUsuarioId() != id) return Forbid();
        var ok = _service.Remover(id);
        if (!ok) return NotFound();
        return NoContent();
    }

    // Lista de todos os usuários: só administradores
    [Authorize(Policy = "Admin")]
    [HttpGet]
    public IActionResult Listar()
    {
        var usuarios = _service.Listar();
        return Ok(usuarios);
    }
}
