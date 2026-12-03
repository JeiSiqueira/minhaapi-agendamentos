namespace MinhaApi.DTOs.Usuario;

public class EsqueciSenhaDto
{
    public required string Email { get; set; }
}

public class RedefinirSenhaDto
{
    /// <summary>Token que chega no link do e-mail (/redefinir-senha?token=...).</summary>
    public required string Token { get; set; }
    public required string NovaSenha { get; set; }
}
