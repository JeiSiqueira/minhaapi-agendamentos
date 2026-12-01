using MinhaApi.Configuration;
using MinhaApi.Data;

var builder = WebApplication.CreateBuilder(args);

// Variáveis locais em .env (ignorado pelo git); em Docker/produção elas vêm do ambiente
DotEnv.Carregar(Path.Combine(builder.Environment.ContentRootPath, ".env"));

builder.Services
    .AddBancoDeDados(builder.Configuration)
    .AddRepositoriosEServicos()
    .AddAutenticacaoJwt(builder.Environment)
    .AddRedefinicaoDeSenha()
    .AddLimiteDeTentativas()
    .AddCorsFrontend()
    .AddProxyReverso()
    .AddSwaggerComJwt()
    .AddControllers();

var app = builder.Build();

// Serviços e profissionais iniciais (só quando as tabelas estão vazias)
await app.SemearDadosIniciaisAsync();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.UseHttpsRedirection(); // em produção o HTTPS termina no proxy reverso
}

app.UseCors(ServiceCollectionExtensions.CorsFrontend);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Usado pelo healthcheck do Docker e pelo deploy: confirma que a API alcança o banco
app.MapGet("/health", async (AppDbContext db) =>
    await db.Database.CanConnectAsync()
        ? Results.Ok(new { status = "ok", database = "ok" })
        : Results.Json(new { status = "erro", database = "indisponivel" }, statusCode: 503));

app.MapControllers();

app.Run();
