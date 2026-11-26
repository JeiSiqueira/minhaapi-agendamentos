using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MinhaApi.Configuration;
using MinhaApi.DTOs.Servico;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Controllers;

/// <summary>Serviços oferecidos. Leitura pública; cadastro e alterações só para administradores.</summary>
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
        var servico = _service.ObterPorId(id);
        return servico == null ? NotFound() : Ok(servico);
    }

    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpPost]
    public IActionResult Criar(ServicoCreateDto dto)
    {
        var criado = _service.Criar(dto);
        return CreatedAtAction(nameof(ObterPorId), new { id = criado.Id }, criado);
    }

    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpPut]
    public IActionResult Atualizar(ServicoUpdateDto dto)
    {
        var atualizado = _service.Atualizar(dto);
        return atualizado == null ? NotFound() : Ok(atualizado);
    }

    /// <summary>Exclusão lógica: o serviço some das listas, mas o histórico de agendamentos é mantido.</summary>
    [Authorize(Policy = ServiceCollectionExtensions.PoliticaAdmin)]
    [HttpDelete("{id}")]
    public IActionResult Remover(int id) => _service.Remover(id) ? NoContent() : NotFound();
}
