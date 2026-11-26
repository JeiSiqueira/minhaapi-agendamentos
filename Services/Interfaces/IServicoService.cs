using MinhaApi.DTOs.Servico;

namespace MinhaApi.Services.Interfaces;

public interface IServicoService
{
    IEnumerable<ServicoResponseDto> Listar();
    ServicoResponseDto? ObterPorId(int id);
    ServicoResponseDto Criar(ServicoCreateDto dto);
    ServicoResponseDto? Atualizar(ServicoUpdateDto dto);
    bool Remover(int id);
}
