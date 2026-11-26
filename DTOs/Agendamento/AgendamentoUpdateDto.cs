namespace MinhaApi.DTOs.Agendamento;

public class AgendamentoUpdateDto
{
    public Guid Id { get; set; }

    /// <summary>Usado só por administradores; para clientes a API mantém o dono do agendamento.</summary>
    public Guid UsuarioId { get; set; }
    public int ServicoId { get; set; }
    public int ProfissionalId { get; set; }

    /// <summary>Início do atendimento. Envie em UTC (ex.: 2026-11-26T20:00:00Z).</summary>
    public DateTime Data { get; set; }
}
