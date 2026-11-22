namespace MinhaApi.DTOs.Agendamento;

/// <summary>Intervalo já reservado na agenda de um profissional (sem dados do cliente).</summary>
public class HorarioOcupadoDto
{
    public DateTime Inicio { get; set; }
    public DateTime Fim { get; set; }
}
