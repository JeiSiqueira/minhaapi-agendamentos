namespace MinhaApi.Models;

public class Servico
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public int DuracaoMinutos { get; set; }

    /// <summary>Exclusão lógica: o registro continua no banco para manter o histórico de agendamentos.</summary>
    public bool IsDeleted { get; set; }
}
