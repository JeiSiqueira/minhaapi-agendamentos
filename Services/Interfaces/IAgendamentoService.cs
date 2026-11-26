using MinhaApi.DTOs.Agendamento;

namespace MinhaApi.Services.Interfaces;

public interface IAgendamentoService
{
    IEnumerable<AgendamentoResponseDto> Listar();
    IEnumerable<AgendamentoResponseDto> ObterPorUsuario(Guid usuarioId);
    AgendamentoResponseDto? ObterPorId(Guid id);
    AgendamentoResponseDto Criar(AgendamentoCreateDto dto);
    AgendamentoResponseDto? Atualizar(AgendamentoUpdateDto dto);
    bool Remover(Guid id);

    /// <summary>Intervalos já reservados na agenda de um profissional, sem dados de clientes.</summary>
    IEnumerable<HorarioOcupadoDto> ObterHorariosOcupados(int profissionalId, DateTime inicio, DateTime fim);
}
