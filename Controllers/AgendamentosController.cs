using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhaApi.DTOs.Agendamento;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Exceptions;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Controllers;

/// <summary>
/// Agendamentos. O cliente só vê e altera os próprios; o administrador vê e altera todos.
/// </summary>
[ApiController]
[Authorize]
[Route("api/agendamentos")]
public class AgendamentosController : ControllerBase
{
    private readonly IAgendamentoService _service;

    public AgendamentosController(IAgendamentoService service)
    {
        _service = service;
    }

    /// <summary>Lista os agendamentos do usuário logado (administrador: todos, ou filtrados por usuário).</summary>
    [HttpGet]
    public IActionResult Listar([FromQuery] Guid? usuarioId)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        if (!User.EhAdmin()) return Ok(_service.ObterPorUsuario(atual.Value));
        return Ok(usuarioId.HasValue ? _service.ObterPorUsuario(usuarioId.Value) : _service.Listar());
    }

    /// <summary>Agendamentos de um usuário específico.</summary>
    [HttpGet("usuario/{usuarioId}")]
    public IActionResult ListarPorUsuario(Guid usuarioId)
    {
        if (!User.EhAdmin() && User.ObterUsuarioId() != usuarioId) return Forbid();
        return Ok(_service.ObterPorUsuario(usuarioId));
    }

    /// <summary>Intervalos já ocupados na agenda de um profissional (sem dados de clientes).</summary>
    [HttpGet("ocupados")]
    public IActionResult HorariosOcupados([FromQuery] int profissionalId, [FromQuery] DateTime inicio, [FromQuery] DateTime fim) =>
        Executar(() => Ok(_service.ObterHorariosOcupados(profissionalId, inicio, fim)));

    [HttpGet("{id}")]
    public IActionResult ObterPorId(Guid id)
    {
        var agendamento = _service.ObterPorId(id);
        if (agendamento == null || !PodeAcessar(agendamento.UsuarioId)) return NotFound();
        return Ok(agendamento);
    }

    /// <summary>Cria um agendamento. 409 se o horário já estiver ocupado.</summary>
    [HttpPost]
    public IActionResult Criar(AgendamentoCreateDto dto)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        // O cliente sempre agenda para si mesmo: o id vem do token, não do corpo da requisição
        if (!User.EhAdmin() || dto.UsuarioId == Guid.Empty)
            dto.UsuarioId = atual.Value;

        return Executar(() =>
        {
            var criado = _service.Criar(dto);
            return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, criado);
        });
    }

    /// <summary>Altera serviço, profissional ou horário. 409 se o novo horário estiver ocupado.</summary>
    [HttpPut]
    public IActionResult Atualizar(AgendamentoUpdateDto dto)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        if (!User.EhAdmin())
        {
            var existente = _service.ObterPorId(dto.Id);
            if (existente == null || existente.UsuarioId != atual.Value) return NotFound();
            dto.UsuarioId = atual.Value;
        }

        return Executar(() =>
        {
            var atualizado = _service.Atualizar(dto);
            return atualizado == null ? NotFound() : Ok(atualizado);
        });
    }

    /// <summary>Cancela (exclui) um agendamento.</summary>
    [HttpDelete("{id}")]
    public IActionResult Remover(Guid id)
    {
        var existente = _service.ObterPorId(id);
        if (existente == null || !PodeAcessar(existente.UsuarioId)) return NotFound();

        return _service.Remover(id) ? NoContent() : NotFound();
    }

    // Para quem não é dono, o agendamento "não existe" (404), sem revelar que ele existe
    private bool PodeAcessar(Guid donoId) => User.EhAdmin() || donoId == User.ObterUsuarioId();

    /// <summary>Converte as exceções de regra de negócio nos status HTTP correspondentes.</summary>
    private IActionResult Executar(Func<IActionResult> acao)
    {
        try
        {
            return acao();
        }
        catch (HorarioIndisponivelException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
