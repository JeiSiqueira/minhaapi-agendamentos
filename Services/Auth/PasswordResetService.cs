using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Services.Auth;

public interface IPasswordResetService
{
    /// <summary>Gera e envia um código para o e-mail, se ele estiver cadastrado.</summary>
    Task SolicitarAsync(string email);

    /// <summary>Troca a senha se o código for válido. Retorna false se inválido ou expirado.</summary>
    Task<bool> RedefinirAsync(string email, string codigo, string novaSenha);
}

/// <summary>
/// Redefinição de senha com código de 6 dígitos enviado por e-mail.
///
/// O código fica só na memória da API (sem tabela no banco):
/// - vale por 15 minutos e só pode ser usado uma vez;
/// - depois de 5 tentativas erradas ele é descartado;
/// - um novo código só é enviado 60 s depois do anterior (evita spam na caixa de entrada);
/// - guardamos apenas o hash SHA-256 do código, nunca o código em si.
/// Se a API reiniciar, os códigos pendentes se perdem e basta pedir outro.
/// </summary>
public class PasswordResetService : IPasswordResetService
{
    private static readonly TimeSpan Validade = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan IntervaloReenvio = TimeSpan.FromSeconds(60);
    private const int MaxTentativas = 5;

    private readonly IUsuarioRepository _usuarios;
    private readonly IMemoryCache _cache;
    private readonly IEmailSender _email;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(IUsuarioRepository usuarios, IMemoryCache cache, IEmailSender email, ILogger<PasswordResetService> logger)
    {
        _usuarios = usuarios;
        _cache = cache;
        _email = email;
        _logger = logger;
    }

    private sealed class CodigoPendente
    {
        public required byte[] Hash { get; init; }
        public required DateTimeOffset CriadoEm { get; init; }
        public int Tentativas;
    }

    private static string Chave(string email) => "reset-senha:" + email.Trim().ToLowerInvariant();

    private static byte[] HashCodigo(string codigo) => SHA256.HashData(Encoding.UTF8.GetBytes(codigo));

    public async Task SolicitarAsync(string email)
    {
        var usuario = await _usuarios.ObterPorEmailAsync(email.Trim());
        // E-mail não cadastrado: não faz nada (a resposta da API é a mesma nos dois casos)
        if (usuario == null) return;

        if (_cache.TryGetValue(Chave(email), out CodigoPendente? anterior) && anterior != null
            && DateTimeOffset.UtcNow - anterior.CriadoEm < IntervaloReenvio)
            return;

        var codigo = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        _cache.Set(Chave(email), new CodigoPendente { Hash = HashCodigo(codigo), CriadoEm = DateTimeOffset.UtcNow }, Validade);

        var corpo =
            $"Olá, {usuario.Nome}!\n\n" +
            $"Seu código para redefinir a senha é: {codigo}\n\n" +
            $"Ele vale por {Validade.TotalMinutes:0} minutos. Se não foi você quem pediu, ignore este e-mail.";

        // Envio em segundo plano: a resposta não demora mais quando o e-mail existe,
        // o que permitiria descobrir e-mails cadastrados pelo tempo de resposta.
        var destino = usuario.Email;
        _ = Task.Run(async () =>
        {
            try { await _email.EnviarAsync(destino, "Código para redefinir sua senha", corpo); }
            catch (Exception ex) { _logger.LogError(ex, "Falha ao enviar o e-mail de redefinição de senha."); }
        });
    }

    public async Task<bool> RedefinirAsync(string email, string codigo, string novaSenha)
    {
        var chave = Chave(email);
        if (!_cache.TryGetValue(chave, out CodigoPendente? pendente) || pendente == null)
            return false;

        if (Interlocked.Increment(ref pendente.Tentativas) > MaxTentativas)
        {
            _cache.Remove(chave);
            return false;
        }

        if (!CryptographicOperations.FixedTimeEquals(pendente.Hash, HashCodigo(codigo.Trim())))
            return false;

        var usuario = await _usuarios.ObterPorEmailAsync(email.Trim());
        if (usuario == null) return false;

        _cache.Remove(chave); // código de uso único
        usuario.Senha = SenhaHasher.Gerar(novaSenha);
        await _usuarios.UpdateAsync(usuario);
        return true;
    }
}
