namespace MinhaApi.Services.Auth;

/// <summary>
/// Hash de senhas com BCrypt. O "salt" é gerado a cada hash e fica embutido nele,
/// por isso a mesma senha gera hashes diferentes e a comparação usa <see cref="Verificar"/>.
/// </summary>
public static class SenhaHasher
{
    private const int WorkFactor = 11;

    public static string Gerar(string senha) => BCrypt.Net.BCrypt.HashPassword(senha, WorkFactor);

    public static bool Verificar(string senha, string hash) => BCrypt.Net.BCrypt.Verify(senha, hash);

    /// <summary>Usuários antigos podem ter a senha em texto puro (antes do BCrypt).</summary>
    public static bool EstaComHash(string valor) =>
        valor.StartsWith("$2a$") || valor.StartsWith("$2b$") || valor.StartsWith("$2y$");
}
