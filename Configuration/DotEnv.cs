namespace MinhaApi.Configuration;

/// <summary>
/// Carrega um arquivo <c>.env</c> (CHAVE=valor) para as variáveis de ambiente.
/// Variáveis que já existem não são sobrescritas, então Docker/CI sempre têm prioridade.
/// </summary>
public static class DotEnv
{
    public static void Carregar(string caminho)
    {
        if (!File.Exists(caminho)) return;

        foreach (var linhaBruta in File.ReadAllLines(caminho))
        {
            var linha = linhaBruta.Trim();
            if (linha.Length == 0 || linha.StartsWith('#')) continue;

            var separador = linha.IndexOf('=');
            if (separador <= 0) continue;

            var chave = linha[..separador].Trim();
            var valor = RemoverAspas(linha[(separador + 1)..].Trim());

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(chave)))
                Environment.SetEnvironmentVariable(chave, valor);
        }
    }

    private static string RemoverAspas(string valor) =>
        valor.Length >= 2 && (valor[0] == '"' || valor[0] == '\'') && valor[^1] == valor[0]
            ? valor[1..^1]
            : valor;
}
