namespace MinhaApi.Models;

public class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    /// <summary>Hash BCrypt da senha (nunca o texto da senha).</summary>
    public string Senha { get; set; } = string.Empty;

    /// <summary>Exclusão lógica: o registro continua no banco para manter o histórico de agendamentos.</summary>
    public bool IsDeleted { get; set; }
}
