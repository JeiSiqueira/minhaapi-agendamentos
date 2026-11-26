namespace MinhaApi.DTOs.Usuario;

/// <summary>Atualiza nome e e-mail. A senha é trocada pelo fluxo de redefinição de senha.</summary>
public class UsuarioUpdateDto
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
