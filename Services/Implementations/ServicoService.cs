using MinhaApi.DTOs.Servico;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Services.Implementations;

public class ServicoService : IServicoService
{
    private readonly IServicoRepository _repository;

    public ServicoService(IServicoRepository repository)
    {
        _repository = repository;
    }

    private static ServicoResponseDto ParaDto(Servico s) => new()
    {
        Id = s.Id,
        Nome = s.Nome,
        Preco = s.Preco,
        DuracaoMinutos = s.DuracaoMinutos
    };

    public IEnumerable<ServicoResponseDto> Listar() =>
        _repository.Listar().Select(ParaDto).ToList();

    public ServicoResponseDto? ObterPorId(int id)
    {
        var servico = _repository.ObterPorId(id);
        return servico == null ? null : ParaDto(servico);
    }

    public ServicoResponseDto Criar(ServicoCreateDto dto)
    {
        var servico = new Servico
        {
            Nome = dto.Nome.Trim(),
            Preco = dto.Preco,
            DuracaoMinutos = dto.DuracaoMinutos
        };

        _repository.Add(servico);
        return ParaDto(servico);
    }

    public ServicoResponseDto? Atualizar(ServicoUpdateDto dto)
    {
        var servico = _repository.ObterPorId(dto.Id);
        if (servico == null) return null;

        servico.Nome = dto.Nome.Trim();
        servico.Preco = dto.Preco;
        servico.DuracaoMinutos = dto.DuracaoMinutos;

        _repository.Update(servico);
        return ParaDto(servico);
    }

    public bool Remover(int id)
    {
        if (_repository.ObterPorId(id) == null) return false;

        _repository.RemoveSoft(id);
        return true;
    }
}
