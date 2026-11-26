namespace MinhaApi.Models;

public class Profissional
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    /// <summary>Exclusão lógica: o registro continua no banco para manter o histórico de agendamentos.</summary>
    public bool IsDeleted { get; set; }
}
