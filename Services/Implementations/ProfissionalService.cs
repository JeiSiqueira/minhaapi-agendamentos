using MinhaApi.DTOs.Profissional;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Services.Implementations;

public class ProfissionalService : IProfissionalService
{
    private readonly IProfissionalRepository _repository;

    public ProfissionalService(IProfissionalRepository repository)
    {
        _repository = repository;
    }

    private static ProfissionalResponseDto ParaDto(Profissional p) => new() { Id = p.Id, Nome = p.Nome };

    public IEnumerable<ProfissionalResponseDto> Listar() =>
        _repository.Listar().Select(ParaDto).ToList();

    public ProfissionalResponseDto? ObterPorId(int id)
    {
        var profissional = _repository.ObterPorId(id);
        return profissional == null ? null : ParaDto(profissional);
    }

    public ProfissionalResponseDto Criar(ProfissionalCreateDto dto)
    {
        var profissional = new Profissional { Nome = dto.Nome.Trim() };

        _repository.Add(profissional);
        return ParaDto(profissional);
    }

    public ProfissionalResponseDto? Atualizar(ProfissionalUpdateDto dto)
    {
        var profissional = _repository.ObterPorId(dto.Id);
        if (profissional == null) return null;

        profissional.Nome = dto.Nome.Trim();

        _repository.Update(profissional);
        return ParaDto(profissional);
    }

    public bool Remover(int id)
    {
        if (_repository.ObterPorId(id) == null) return false;

        _repository.RemoveSoft(id);
        return true;
    }
}
