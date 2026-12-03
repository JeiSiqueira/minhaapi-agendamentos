using System.Net;
using System.Net.Mail;

namespace MinhaApi.Services.Auth;

public interface IEmailSender
{
    /// <summary>Envia o e-mail. Com <paramref name="html"/>, vai em HTML com o texto como alternativa.</summary>
    Task EnviarAsync(string para, string assunto, string corpo, string? html = null);
}

/// <summary>Configuração SMTP lida das variáveis de ambiente SMTP_*.</summary>
public class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string? User { get; set; }
    public string? Password { get; set; }
    public string From { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;

    public static SmtpOptions? FromEnvironment()
    {
        var host = Environment.GetEnvironmentVariable("SMTP_HOST");
        if (string.IsNullOrWhiteSpace(host)) return null;

        var user = Environment.GetEnvironmentVariable("SMTP_USER");
        return new SmtpOptions
        {
            Host = host,
            Port = int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out var p) ? p : 587,
            User = user,
            Password = Environment.GetEnvironmentVariable("SMTP_PASS"),
            From = Environment.GetEnvironmentVariable("SMTP_FROM") ?? user ?? string.Empty,
            EnableSsl = !string.Equals(Environment.GetEnvironmentVariable("SMTP_SSL"), "false", StringComparison.OrdinalIgnoreCase)
        };
    }
}

public class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;

    public SmtpEmailSender(SmtpOptions options)
    {
        _options = options;
    }

    public async Task EnviarAsync(string para, string assunto, string corpo, string? html = null)
    {
        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            Credentials = string.IsNullOrEmpty(_options.User)
                ? null
                : new NetworkCredential(_options.User, _options.Password)
        };
        using var message = new MailMessage(_options.From, para, assunto, corpo)
        {
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };
        if (html != null)
            message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, System.Text.Encoding.UTF8, "text/html"));
        await client.SendMailAsync(message);
    }
}

/// <summary>
/// Usado quando não há SMTP configurado. Em desenvolvimento escreve o e-mail no log
/// (é assim que se vê o código localmente); fora dele, só avisa que nada foi enviado,
/// para o código nunca ficar exposto nos logs de produção.
/// </summary>
public class LogEmailSender : IEmailSender
{
    private readonly ILogger<LogEmailSender> _logger;
    private readonly IHostEnvironment _env;

    public LogEmailSender(ILogger<LogEmailSender> logger, IHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public Task EnviarAsync(string para, string assunto, string corpo, string? html = null)
    {
        if (_env.IsDevelopment())
            _logger.LogWarning("SMTP não configurado. E-mail para {Para} | {Assunto}\n{Corpo}", para, assunto, corpo);
        else
            _logger.LogError("SMTP não configurado: e-mail '{Assunto}' NÃO foi enviado. Defina SMTP_HOST e as demais variáveis SMTP_*.", assunto);
        return Task.CompletedTask;
    }
}
