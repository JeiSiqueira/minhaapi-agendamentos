using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhaApi.DTOs.Agendamento;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Implementations;
using MinhaApi.Services.Interfaces;
using System;

namespace MinhaApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AgendamentosController : ControllerBase
{
    private readonly IAgendamentoService _service;

    public AgendamentosController(IAgendamentoService service)
    {
        _service = service;
    }

    private bool EhAdmin => User.IsInRole("admin");

    // Cliente vê só os próprios agendamentos; administrador pode ver todos ou filtrar por usuário
    [HttpGet]
    public IActionResult Listar([FromQuery] Guid? usuarioId)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        if (!EhAdmin)
            return Ok(_service.ObterPorUsuario(atual.Value));

        if (usuarioId.HasValue)
            return Ok(_service.ObterPorUsuario(usuarioId.Value));

        return Ok(_service.Listar());
    }

    [HttpGet("usuario/{usuarioId}")]
    public IActionResult ListarPorUsuario(Guid usuarioId)
    {
        if (!EhAdmin && User.ObterUsuarioId() != usuarioId) return Forbid();
        var ags = _service.ObterPorUsuario(usuarioId);
        return Ok(ags);
    }

    /// <summary>
    /// Intervalos já ocupados na agenda de um profissional (sem dados de clientes),
    /// usados pelo frontend para mostrar os horários indisponíveis.
    /// </summary>
    [HttpGet("ocupados")]
    public IActionResult HorariosOcupados([FromQuery] int profissionalId, [FromQuery] DateTime inicio, [FromQuery] DateTime fim)
    {
        try
        {
            return Ok(_service.ObterHorariosOcupados(profissionalId, inicio, fim));
        }
        catch (ArgumentException ae)
        {
            return BadRequest(new { message = ae.Message });
        }
    }

    [HttpGet("{id}")]
    public IActionResult ObterPorId(Guid id)
    {
        var ag = _service.ObterPorId(id);
        if (ag == null) return NotFound();
        if (!EhAdmin && ag.UsuarioId != User.ObterUsuarioId()) return NotFound();
        return Ok(ag);
    }

    [HttpPost]
    public IActionResult Criar(AgendamentoCreateDto dto)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        // O cliente sempre agenda para si mesmo (o id vem do token, não do corpo da requisição)
        if (!EhAdmin || dto.UsuarioId == Guid.Empty)
            dto.UsuarioId = atual.Value;

        try
        {
            var agendamento = _service.Criar(dto);
            return CreatedAtAction(nameof(ObterPorId), new { id = agendamento.Id }, agendamento);
        }
        catch (HorarioIndisponivelException hi)
        {
            return Conflict(new { message = hi.Message });
        }
        catch (KeyNotFoundException knf)
        {
            return NotFound(new { message = knf.Message });
        }
        catch (ArgumentException ae)
        {
            return BadRequest(new { message = ae.Message });
        }
    }

    [HttpPut]
    public IActionResult Atualizar(AgendamentoUpdateDto dto)
    {
        var atual = User.ObterUsuarioId();
        if (atual == null) return Unauthorized();

        if (!EhAdmin)
        {
            var existente = _service.ObterPorId(dto.Id);
            if (existente == null || existente.UsuarioId != atual.Value) return NotFound();
            dto.UsuarioId = atual.Value;
        }

        try
        {
            var updated = _service.Atualizar(dto);
            if (updated == null) return NotFound();
            return Ok(updated);
        }
        catch (HorarioIndisponivelException hi)
        {
            return Conflict(new { message = hi.Message });
        }
        catch (KeyNotFoundException knf)
        {
            return NotFound(new { message = knf.Message });
        }
        catch (ArgumentException ae)
        {
            return BadRequest(new { message = ae.Message });
        }
    }

    [HttpDelete("{id}")]
    public IActionResult Remover(Guid id)
    {
        if (!EhAdmin)
        {
            var existente = _service.ObterPorId(id);
            if (existente == null || existente.UsuarioId != User.ObterUsuarioId()) return NotFound();
        }

        var ok = _service.Remover(id);
        if (!ok) return NotFound();
        return NoContent();
    }
}
