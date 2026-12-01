using Microsoft.EntityFrameworkCore;
using MinhaApi.Models;

namespace MinhaApi.Data;

/// <summary>
/// Cadastra os serviços e profissionais iniciais quando as tabelas estão vazias.
/// Roda a cada inicialização da API, mas só insere se ainda não houver nenhum registro
/// (nem excluído): não duplica nem sobrescreve o que já foi cadastrado.
/// Para desligar, defina SEED_DADOS_INICIAIS=false.
/// </summary>
public static class SeedDados
{
    private static readonly Servico[] Servicos =
    {
        new() { Nome = "Corte de cabelo", Preco = 50.00m, DuracaoMinutos = 30 },
        new() { Nome = "Manicure", Preco = 35.00m, DuracaoMinutos = 45 },
        new() { Nome = "Escova", Preco = 60.00m, DuracaoMinutos = 40 },
    };

    private static readonly Profissional[] Profissionais =
    {
        new() { Nome = "Ana Souza" },
        new() { Nome = "Carlos Lima" },
    };

    public static async Task SemearDadosIniciaisAsync(this WebApplication app)
    {
        if (string.Equals(Environment.GetEnvironmentVariable("SEED_DADOS_INICIAIS"), "false", StringComparison.OrdinalIgnoreCase))
            return;

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            if (!await db.Servicos.IgnoreQueryFilters().AnyAsync())
            {
                db.Servicos.AddRange(Servicos.Select(s => new Servico { Nome = s.Nome, Preco = s.Preco, DuracaoMinutos = s.DuracaoMinutos }));
                logger.LogInformation("Seed: cadastrando {Quantidade} serviços iniciais.", Servicos.Length);
            }

            if (!await db.Profissionais.IgnoreQueryFilters().AnyAsync())
            {
                db.Profissionais.AddRange(Profissionais.Select(p => new Profissional { Nome = p.Nome }));
                logger.LogInformation("Seed: cadastrando {Quantidade} profissionais iniciais.", Profissionais.Length);
            }

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Não impede a API de subir (ex.: banco ainda iniciando); tenta de novo no próximo start
            logger.LogWarning(ex, "Seed: não foi possível cadastrar os dados iniciais.");
        }
    }
}
