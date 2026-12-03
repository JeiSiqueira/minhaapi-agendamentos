using System.Buffers.Binary;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Services.Auth;

public interface IPasswordResetService
{
    /// <summary>Envia o link de redefinição para o e-mail, se ele estiver cadastrado.</summary>
    Task SolicitarAsync(string email);

    /// <summary>Troca a senha se o token do link for válido. Retorna false se inválido ou expirado.</summary>
    Task<bool> RedefinirAsync(string token, string novaSenha);
}

/// <summary>Endereço do frontend usado no link do e-mail.</summary>
public class PasswordResetOptions
{
    public required string FrontendUrl { get; init; }
}

/// <summary>
/// Redefinição de senha por link enviado por e-mail (mesmo padrão do Controle Financeiro).
///
/// O token do link é assinado (HMAC-SHA256 com chave derivada da JWT_KEY), então não precisa
/// de tabela no banco e continua valendo se a API reiniciar. Ele carrega:
/// - o id do usuário e a data de expiração (30 minutos);
/// - uma "impressão digital" do hash da senha atual: quando a senha muda, o link deixa
///   de valer. Por isso ele é de uso único e qualquer link anterior também é invalidado.
/// Um novo e-mail só é enviado 60 s depois do anterior (evita spam na caixa de entrada).
/// </summary>
public class PasswordResetService : IPasswordResetService
{
    public static readonly TimeSpan Validade = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan IntervaloReenvio = TimeSpan.FromSeconds(60);

    private const byte VersaoToken = 1;
    private const int TamanhoImpressao = 16;
    // versão (1) + id do usuário (16) + expiração em segundos Unix (8) + impressão da senha (16)
    private const int TamanhoPayload = 1 + 16 + 8 + TamanhoImpressao;

    private readonly IUsuarioRepository _usuarios;
    private readonly IMemoryCache _cache;
    private readonly IEmailSender _email;
    private readonly PasswordResetOptions _options;
    private readonly byte[] _chave;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        IUsuarioRepository usuarios,
        IMemoryCache cache,
        IEmailSender email,
        PasswordResetOptions options,
        JwtOptions jwt,
        ILogger<PasswordResetService> logger)
    {
        _usuarios = usuarios;
        _cache = cache;
        _email = email;
        _options = options;
        _logger = logger;
        // Chave própria para este uso: um token de redefinição nunca serve como JWT e vice-versa
        _chave = HMACSHA256.HashData(Encoding.UTF8.GetBytes(jwt.Key), Encoding.UTF8.GetBytes("redefinicao-de-senha"));
    }

    private static string ChaveReenvio(string email) => "reset-senha:" + email.Trim().ToLowerInvariant();

    public async Task SolicitarAsync(string email)
    {
        var usuario = await _usuarios.ObterPorEmailAsync(email.Trim());
        // E-mail não cadastrado: não faz nada (a resposta da API é a mesma nos dois casos)
        if (usuario == null) return;

        if (_cache.TryGetValue(ChaveReenvio(email), out _))
            return;
        _cache.Set(ChaveReenvio(email), true, IntervaloReenvio);

        var expiraEm = DateTimeOffset.UtcNow.Add(Validade);
        var token = GerarToken(usuario.Id, expiraEm, usuario.Senha);
        var link = $"{_options.FrontendUrl.TrimEnd('/')}/redefinir-senha?token={Uri.EscapeDataString(token)}";
        var minutos = (int)Validade.TotalMinutes;

        var texto =
            $"Olá, {usuario.Nome}!\n\n" +
            "Recebemos um pedido para redefinir a senha da sua conta no Agendamento.\n" +
            "Acesse o link abaixo para criar uma nova senha:\n\n" +
            $"{link}\n\n" +
            $"O link vale por {minutos} minutos e só pode ser usado uma vez.\n" +
            "Se não foi você quem pediu, ignore este e-mail: sua senha continua a mesma.";

        var html = MontarHtml(WebUtility.HtmlEncode(usuario.Nome), WebUtility.HtmlEncode(link), minutos);

        // Envio em segundo plano: a resposta não demora mais quando o e-mail existe,
        // o que permitiria descobrir e-mails cadastrados pelo tempo de resposta.
        var destino = usuario.Email;
        _ = Task.Run(async () =>
        {
            try { await _email.EnviarAsync(destino, "Redefinição de senha - Agendamento", texto, html); }
            catch (Exception ex) { _logger.LogError(ex, "Falha ao enviar o e-mail de redefinição de senha."); }
        });
    }

    public async Task<bool> RedefinirAsync(string token, string novaSenha)
    {
        if (!TentarLerToken(token, out var usuarioId, out var expiraEm, out var impressao))
            return false;

        if (DateTimeOffset.UtcNow >= expiraEm)
            return false;

        var usuario = await _usuarios.ObterPorIdAsync(usuarioId);
        if (usuario == null) return false;

        // A senha mudou desde que o link foi gerado (link já usado ou senha trocada depois)
        if (!CryptographicOperations.FixedTimeEquals(impressao, ImpressaoDaSenha(usuario.Senha)))
            return false;

        usuario.Senha = SenhaHasher.Gerar(novaSenha);
        await _usuarios.UpdateAsync(usuario);
        _cache.Remove(ChaveReenvio(usuario.Email));
        return true;
    }

    private string GerarToken(Guid usuarioId, DateTimeOffset expiraEm, string hashSenha)
    {
        var payload = new byte[TamanhoPayload];
        payload[0] = VersaoToken;
        usuarioId.TryWriteBytes(payload.AsSpan(1, 16));
        BinaryPrimitives.WriteInt64BigEndian(payload.AsSpan(17, 8), expiraEm.ToUnixTimeSeconds());
        ImpressaoDaSenha(hashSenha).CopyTo(payload, 25);

        var assinatura = HMACSHA256.HashData(_chave, payload);
        return Base64Url(payload) + "." + Base64Url(assinatura);
    }

    private bool TentarLerToken(string? token, out Guid usuarioId, out DateTimeOffset expiraEm, out byte[] impressao)
    {
        usuarioId = Guid.Empty;
        expiraEm = default;
        impressao = Array.Empty<byte>();

        var partes = (token ?? string.Empty).Trim().Split('.');
        if (partes.Length != 2) return false;

        var payload = DeBase64Url(partes[0]);
        var assinatura = DeBase64Url(partes[1]);
        if (payload is not { Length: TamanhoPayload } || assinatura == null || payload[0] != VersaoToken)
            return false;

        // Só aceita a codificação exata gerada aqui (Base64 tem variações que decodificam igual)
        if (Base64Url(payload) != partes[0] || Base64Url(assinatura) != partes[1])
            return false;

        if (!CryptographicOperations.FixedTimeEquals(assinatura, HMACSHA256.HashData(_chave, payload)))
            return false;

        usuarioId = new Guid(payload.AsSpan(1, 16));
        expiraEm = DateTimeOffset.FromUnixTimeSeconds(BinaryPrimitives.ReadInt64BigEndian(payload.AsSpan(17, 8)));
        impressao = payload[25..];
        return true;
    }

    private byte[] ImpressaoDaSenha(string hashSenha) =>
        HMACSHA256.HashData(_chave, Encoding.UTF8.GetBytes(hashSenha))[..TamanhoImpressao];

    private static string Base64Url(byte[] dados) =>
        Convert.ToBase64String(dados).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[]? DeBase64Url(string texto)
    {
        var base64 = texto.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '=');
        try { return Convert.FromBase64String(base64); }
        catch (FormatException) { return null; }
    }

    private static string MontarHtml(string nome, string link, int minutos) => $"""
        <!DOCTYPE html>
        <html lang="pt-BR">
        <body style="margin:0;padding:24px;background:#fdf2f8;font-family:Arial,Helvetica,sans-serif;color:#1f2937;">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:520px;margin:0 auto;background:#ffffff;border-radius:12px;padding:32px;">
            <tr><td>
              <h1 style="font-size:20px;margin:0 0 16px;">Redefinição de senha</h1>
              <p style="margin:0 0 12px;">Olá, {nome}!</p>
              <p style="margin:0 0 24px;">Recebemos um pedido para redefinir a senha da sua conta no <strong>Agendamento</strong>. Clique no botão abaixo para criar uma nova senha:</p>
              <p style="margin:0 0 24px;text-align:center;">
                <a href="{link}" style="display:inline-block;background:#db2777;color:#ffffff;text-decoration:none;padding:12px 24px;border-radius:8px;font-weight:bold;">Redefinir minha senha</a>
              </p>
              <p style="margin:0 0 12px;font-size:14px;color:#4b5563;">O link vale por {minutos} minutos e só pode ser usado uma vez.</p>
              <p style="margin:0 0 12px;font-size:14px;color:#4b5563;">Se você não pediu a redefinição, ignore este e-mail: sua senha continua a mesma.</p>
              <p style="margin:24px 0 0;font-size:12px;color:#9ca3af;word-break:break-all;">Se o botão não funcionar, copie e cole no navegador:<br>{link}</p>
            </td></tr>
          </table>
        </body>
        </html>
        """;
}
