using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MinhaApi.Data;
using MinhaApi.Repositories.Implementations;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Implementations;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Configuration;

/// <summary>Registro dos serviços da aplicação, agrupado por responsabilidade.</summary>
public static class ServiceCollectionExtensions
{
    public const string CorsFrontend = "Frontend";
    public const string PoliticaAdmin = "Admin";
    public const string LimiteAutenticacao = "auth";

    private static string? Env(string nome) => Environment.GetEnvironmentVariable(nome);

    private static string[] Lista(string? valor) =>
        (valor ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// MySQL via Pomelo. A conexão vem de DEFAULT_CONNECTION, ou de DB_HOST/DB_NAME/DB_USER/DB_PASS,
    /// ou, por último, de ConnectionStrings:DefaultConnection no appsettings.
    /// </summary>
    public static IServiceCollection AddBancoDeDados(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = Env("DEFAULT_CONNECTION");

        if (string.IsNullOrWhiteSpace(connectionString)
            && !string.IsNullOrWhiteSpace(Env("DB_HOST"))
            && !string.IsNullOrWhiteSpace(Env("DB_NAME"))
            && !string.IsNullOrWhiteSpace(Env("DB_USER")))
        {
            connectionString = $"Server={Env("DB_HOST")};Database={Env("DB_NAME")};User={Env("DB_USER")};Password={Env("DB_PASS")};";
        }

        if (string.IsNullOrWhiteSpace(connectionString))
            connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string não configurada. Defina DB_HOST/DB_NAME/DB_USER/DB_PASS ou DEFAULT_CONNECTION.");

        // MYSQL_SERVER_VERSION evita depender do banco já estar no ar durante o start
        var versao = Env("MYSQL_SERVER_VERSION");
        var serverVersion = string.IsNullOrWhiteSpace(versao)
            ? ServerVersion.AutoDetect(connectionString)
            : new MySqlServerVersion(Version.Parse(versao));

        return services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, serverVersion));
    }

    public static IServiceCollection AddRepositoriosEServicos(this IServiceCollection services)
    {
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IServicoRepository, ServicoRepository>();
        services.AddScoped<IProfissionalRepository, ProfissionalRepository>();
        services.AddScoped<IAgendamentoRepository, AgendamentoRepository>();

        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IServicoService, ServicoService>();
        services.AddScoped<IProfissionalService, ProfissionalService>();
        services.AddScoped<IAgendamentoService, AgendamentoService>();
        return services;
    }

    /// <summary>
    /// JWT Bearer. JWT_KEY é obrigatória fora de Development (mínimo 32 caracteres).
    /// Quem está em ADMIN_EMAILS recebe o perfil "admin".
    /// </summary>
    public static IServiceCollection AddAutenticacaoJwt(this IServiceCollection services, IHostEnvironment env)
    {
        var chave = Env("JWT_KEY");
        if (string.IsNullOrWhiteSpace(chave))
        {
            if (!env.IsDevelopment())
                throw new InvalidOperationException("Defina a variável de ambiente JWT_KEY (mínimo 32 caracteres).");
            chave = "chave-local-de-desenvolvimento-nao-usar-em-producao";
        }
        if (Encoding.UTF8.GetByteCount(chave) < 32)
            throw new InvalidOperationException("JWT_KEY precisa ter pelo menos 32 caracteres.");

        var jwt = new JwtOptions
        {
            Key = chave,
            Issuer = Env("JWT_ISSUER") ?? "MinhaApi",
            Audience = Env("JWT_AUDIENCE") ?? "minhaapp-agendamentos",
            ExpirationHours = int.TryParse(Env("JWT_EXPIRATION_HOURS"), out var horas) && horas > 0 ? horas : 8,
            AdminEmails = Lista(Env("ADMIN_EMAILS"))
        };
        services.AddSingleton(jwt);
        services.AddSingleton<ITokenService, TokenService>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = "name",
                    RoleClaimType = "role"
                };
            });

        // Escrita em serviços/profissionais e listagem de usuários
        services.AddAuthorization(options => options.AddPolicy(PoliticaAdmin, p => p.RequireRole("admin")));
        return services;
    }

    /// <summary>
    /// "Esqueci a senha": com SMTP_HOST definido o link vai por e-mail;
    /// sem ele, o e-mail aparece no log (somente em Development).
    /// O link aponta para FRONTEND_URL (padrão: a primeira origem de CORS_ORIGINS).
    /// </summary>
    public static IServiceCollection AddRedefinicaoDeSenha(this IServiceCollection services)
    {
        services.AddMemoryCache();

        var frontendUrl = Env("FRONTEND_URL");
        if (string.IsNullOrWhiteSpace(frontendUrl))
            frontendUrl = Lista(Env("CORS_ORIGINS") ?? "http://localhost:5173").FirstOrDefault() ?? "http://localhost:5173";
        services.AddSingleton(new PasswordResetOptions { FrontendUrl = frontendUrl });

        var smtp = SmtpOptions.FromEnvironment();
        if (smtp != null)
        {
            services.AddSingleton(smtp);
            services.AddSingleton<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }

        return services.AddScoped<IPasswordResetService, PasswordResetService>();
    }

    /// <summary>Até 10 tentativas por minuto, por IP, nos endpoints de login, cadastro e senha.</summary>
    public static IServiceCollection AddLimiteDeTentativas(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LimiteAutenticacao, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });

    /// <summary>Origens permitidas em CORS_ORIGINS (separadas por vírgula). Padrão: o Vite local.</summary>
    public static IServiceCollection AddCorsFrontend(this IServiceCollection services)
    {
        var origens = Lista(Env("CORS_ORIGINS") ?? "http://localhost:5173,https://localhost:5173");
        return services.AddCors(options =>
            options.AddPolicy(CorsFrontend, policy => policy.WithOrigins(origens).AllowAnyHeader().AllowAnyMethod()));
    }

    /// <summary>A API fica atrás de um proxy reverso (Caddy): usa X-Forwarded-For/Proto para o IP real e o https.</summary>
    public static IServiceCollection AddProxyReverso(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Só o proxy alcança a API (rede interna do Docker)
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });

    /// <summary>Swagger com os comentários XML dos endpoints e o botão "Authorize" para testar com JWT.</summary>
    public static IServiceCollection AddSwaggerComJwt(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        return services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "MinhaApi — Agendamentos",
                Version = "v1",
                Description = "API de agendamento para salão de beleza (.NET 8 + MySQL)."
            });

            var xml = Path.Combine(AppContext.BaseDirectory, $"{typeof(ServiceCollectionExtensions).Assembly.GetName().Name}.xml");
            if (File.Exists(xml)) options.IncludeXmlComments(xml);

            var esquema = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Cole o token retornado por POST /api/usuarios/login.",
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            };
            options.AddSecurityDefinition("Bearer", esquema);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = Array.Empty<string>() });
        });
    }
}
