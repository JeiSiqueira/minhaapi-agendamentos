using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using MinhaApi.DTOs.Servico;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Controllers;

[ApiController]
[Route("api/servicos")]
public class ServicosController : ControllerBase
{
    private readonly IServicoService _service;

    public ServicosController(IServicoService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Listar() => Ok(_service.Listar());

    [HttpGet("{id}")]
    public IActionResult ObterPorId(int id)
    {
        var s = _service.ObterPorId(id);
        if (s == null) return NotFound();
        return Ok(s);
    }

    [Authorize(Policy = "Admin")]
    [HttpPost]
    public IActionResult Criar(ServicoResponseDto dto)
    {
        var created = _service.Criar(dto);
        return CreatedAtAction(nameof(ObterPorId), new { id = created.Id }, created);
    }

    [Authorize(Policy = "Admin")]
    [HttpPut]
    public IActionResult Atualizar(ServicoUpdateDto dto)
    {
        var updated = _service.Atualizar(dto);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [Authorize(Policy = "Admin")]
    [HttpDelete("{id}")]
    public IActionResult Remover(int id)
    {
        var ok = _service.Remover(id);
        if (!ok) return NotFound();
        return NoContent();
    }
}
