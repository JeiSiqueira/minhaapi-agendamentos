using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MinhaApi.Data;
using MinhaApi.Services.Auth;

var builder = WebApplication.CreateBuilder(args);

// Load .env file into environment variables if present (do not override existing variables)
var envFile = Path.Combine(builder.Environment.ContentRootPath ?? Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFile))
{
    foreach (var rawLine in File.ReadAllLines(envFile))
    {
        var line = rawLine.Trim();
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            continue;

        var idx = line.IndexOf('=');
        if (idx <= 0) continue;

        var key = line.Substring(0, idx).Trim();
        var val = line.Substring(idx + 1).Trim();

        // Remove optional quotes
        if ((val.StartsWith("\"") && val.EndsWith("\"")) || (val.StartsWith("'") && val.EndsWith("'")))
            val = val.Substring(1, val.Length - 2);

        // Do not override existing environment variables
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
        {
            Environment.SetEnvironmentVariable(key, val);
        }
    }
}

// Build connection string: prefer explicit DEFAULT_CONNECTION env var, then individual DB_* vars, then appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

var envConnection = Environment.GetEnvironmentVariable("DEFAULT_CONNECTION");
if (!string.IsNullOrWhiteSpace(envConnection))
{
    connectionString = envConnection;
}
else
{
    var dbHost = Environment.GetEnvironmentVariable("DB_HOST");
    var dbName = Environment.GetEnvironmentVariable("DB_NAME");
    var dbUser = Environment.GetEnvironmentVariable("DB_USER");
    var dbPass = Environment.GetEnvironmentVariable("DB_PASS");

    if (!string.IsNullOrWhiteSpace(dbHost) && !string.IsNullOrWhiteSpace(dbName) && !string.IsNullOrWhiteSpace(dbUser))
    {
        connectionString = $"Server={dbHost};Database={dbName};User={dbUser};Password={dbPass};";
    }
}

if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Connection string não configurada. Defina DB_HOST/DB_NAME/DB_USER/DB_PASS ou DEFAULT_CONNECTION.");

// MYSQL_SERVER_VERSION fixa a versão do servidor e evita depender do banco já estar no ar durante o start
var mysqlVersion = Environment.GetEnvironmentVariable("MYSQL_SERVER_VERSION");
var serverVersion = !string.IsNullOrWhiteSpace(mysqlVersion)
    ? new MySqlServerVersion(Version.Parse(mysqlVersion))
    : ServerVersion.AutoDetect(connectionString);

// Configure DbContext (MySQL via Pomelo)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));

// Register repositories and services
builder.Services.AddScoped<MinhaApi.Repositories.Interfaces.IAgendamentoRepository, MinhaApi.Repositories.Implementations.AgendamentoRepository>();
builder.Services.AddScoped<MinhaApi.Repositories.Interfaces.IUsuarioRepository, MinhaApi.Repositories.Implementations.UsuarioRepository>();

builder.Services.AddScoped<MinhaApi.Repositories.Interfaces.IServicoRepository, MinhaApi.Repositories.Implementations.ServicoRepository>();
builder.Services.AddScoped<MinhaApi.Repositories.Interfaces.IProfissionalRepository, MinhaApi.Repositories.Implementations.ProfissionalRepository>();

builder.Services.AddScoped<MinhaApi.Services.Interfaces.IAgendamentoService, MinhaApi.Services.Implementations.AgendamentoService>();
builder.Services.AddScoped<MinhaApi.Services.Interfaces.IUsuarioService, MinhaApi.Services.Implementations.UsuarioService>();

builder.Services.AddScoped<MinhaApi.Services.Interfaces.IServicoService, MinhaApi.Services.Implementations.ServicoService>();
builder.Services.AddScoped<MinhaApi.Services.Interfaces.IProfissionalService, MinhaApi.Services.Implementations.ProfissionalService>();

// ---------- Autenticação JWT ----------
// JWT_KEY é obrigatória fora do ambiente de desenvolvimento (mínimo 32 caracteres)
var jwtKey = Environment.GetEnvironmentVariable("JWT_KEY");
if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("Defina a variável de ambiente JWT_KEY (mínimo 32 caracteres).");
    jwtKey = "chave-local-de-desenvolvimento-nao-usar-em-producao";
}
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("JWT_KEY precisa ter pelo menos 32 caracteres.");

var jwtOptions = new JwtOptions
{
    Key = jwtKey,
    Issuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "MinhaApi",
    Audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "minhaapp-agendamentos",
    ExpirationHours = int.TryParse(Environment.GetEnvironmentVariable("JWT_EXPIRATION_HOURS"), out var horas) && horas > 0 ? horas : 8,
    AdminEmails = (Environment.GetEnvironmentVariable("ADMIN_EMAILS") ?? string.Empty)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
};
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Escrita em serviços/profissionais e listagem de usuários: só administradores (ADMIN_EMAILS)
    options.AddPolicy("Admin", p => p.RequireRole("admin"));
});

// Limita tentativas de login/cadastro por IP (proteção contra força bruta)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// Add controllers and Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS: origens permitidas vêm de CORS_ORIGINS (separadas por vírgula); padrão = frontend dev server
var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS") ?? "http://localhost:5173,https://localhost:5173")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Atrás do proxy reverso (Caddy): usa X-Forwarded-For/Proto para obter o IP real e o esquema https
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // A API só é acessível pela rede interna do Docker, atrás do proxy
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseHttpsRedirection(); // em produção o HTTPS é terminado no proxy reverso
}

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Health check usado pelo Docker e pelo deploy: confirma que a API responde e alcança o banco
app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "ok", database = "ok" })
        : Results.Json(new { status = "erro", database = "indisponivel" }, statusCode: 503));

// Map controllers so Swagger shows the controller endpoints
app.MapControllers();

app.Run();
