using MinhaApi.DTOs.Profissional;

namespace MinhaApi.Services.Interfaces;

public interface IProfissionalService
{
    IEnumerable<ProfissionalResponseDto> Listar();
    ProfissionalResponseDto? ObterPorId(int id);
    ProfissionalResponseDto Criar(ProfissionalCreateDto dto);
    ProfissionalResponseDto? Atualizar(ProfissionalUpdateDto dto);
    bool Remover(int id);
}
