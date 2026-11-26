using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhaApi.Configuration;
using MinhaApi.DTOs.Profissional;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Controllers;

/// <summary>Profissionais da equipe. Leitura pública; cadastro e alterações só para administradores.</summary>
[ApiController]
[Route("api/profissionais")]
public class ProfissionaisController : ControllerBase
{
    private readonly IProfissionalService _service;

    public ProfissionaisController(IProfissionalService service)
    {
        _service = service;
    }

    [HttpGet]
    public IActionResult Listar() => Ok(_service.Listar());

    [HttpGet("{id}")]
    public IActionResult ObterPorId(int id)
    {
        var profissional = _service.ObterPorId(id);
        return profissional == null ? NotFound() : Ok(profissional);
    }

    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpPost]
    public IActionResult Criar(ProfissionalCreateDto dto)
    {
        var criado = _service.Criar(dto);
        return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, criado);
    }

    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpPut]
    public IActionResult Atualizar(ProfissionalUpdateDto dto)
    {
        var atualizado = _service.Atualizar(dto);
        return atualizado == null ? NotFound() : Ok(atualizado);
    }

    /// <summary>Exclusão lógica: o profissional some das listas, mas o histórico de agendamentos é mantido.</summary>
    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpDelete("{id}")]
    public IActionResult Remover(int id) => _service.Remover(id) ? NoContent() : NotFound();
}
