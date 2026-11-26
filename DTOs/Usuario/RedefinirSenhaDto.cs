namespace MinhaApi.DTOs.Usuario;

public class EsqueciSenhaDto
{
    public required string Email { get; set; }
}

public class RedefinirSenhaDto
{
    public required string Email { get; set; }
    public required string Codigo { get; set; }
    public required string NovaSenha { get; set; }
}
