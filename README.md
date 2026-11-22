# MinhaApi

API de agendamentos com .NET 8 e MySQL.

Resumo do projeto
- CRUD b·sico para Usu·rios, ServiÁos, Profissionais e Agendamentos.
- Soft delete implementado para Usu·rios, ServiÁos e Profissionais (`IsDeleted`).
- SeparaÁ„o em camadas: Controllers ? Services ? Repositories ? DbContext (AppDbContext).
- Mapeamento EF Core via `OnModelCreating` para usar nomes de tabelas/colunas em min˙sculas (compatÌvel com o schema MySQL fornecido).

Como rodar localmente
1. Configurar vari·veis/connection string
- Arquivo `appsettings.json` contÈm `DefaultConnection`. Atualize se necess·rio:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=minhaapidb;User=root;Password=Dev@2025#MySQL;"
}
```

2. Subir a aplicaÁ„o
- No terminal do projeto:

```sh
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run
```

3. Swagger (UI) para testar
- Em ambiente de desenvolvimento o Swagger È habilitado.
- URL (exemplo): `https://localhost:5138/swagger` (a porta pode variar; verifique saÌda do `dotnet run`).

4. Postman
- ColeÁ„o Postman disponÌvel em `postman/MinhaApi.postman_collection.json` no repositÛrio.
- Importe a coleÁ„o no Postman e altere a vari·vel `baseUrl` se necess·rio.

Carregar vari·veis de ambiente (.env)
- O `Program.cs` j· lÍ um arquivo `.env` na raiz do projeto (sem sobrescrever vari·veis de ambiente existentes). Para usar, crie `.env` com as vari·veis descritas abaixo.

OpÁıes para carregar vari·veis (exemplos):

- Usar `.env` (recomendado)
  - Coloque `.env` na raiz do projeto (j· incluÌdo no `.gitignore`). Depois apenas rode `dotnet run` ó o `Program.cs` ir· carregar automaticamente.

- PowerShell (sess„o atual)
```powershell
$env:DB_HOST = "localhost"
$env:DB_NAME = "minhaapidb"
$env:DB_USER = "root"
$env:DB_PASS = "Dev@2025#MySQL"
dotnet run
```

- Bash / Linux / macOS (sess„o atual)
```bash
export DB_HOST=localhost
export DB_NAME=minhaapidb
export DB_USER=root
export DB_PASS='Dev@2025#MySQL'
dotnet run
```

- Carregar `.env` em Bash
```bash
set -a
source .env
set +a
dotnet run
```

- VSCode (launch.json) ó exemplo de configuraÁ„o de depuraÁ„o
```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": ".NET Core Launch (web)",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "build",
      "program": "${workspaceFolder}/bin/Debug/net8.0/MinhaApi.dll",
      "args": [],
      "envFile": "${workspaceFolder}/.env",
      "cwd": "${workspaceFolder}",
      "stopAtEntry": false
    }
  ]
}
```

Rotas disponÌveis
- Usuarios
  - GET  /api/usuarios          ó lista usu·rios (n„o deletados)
  - GET  /api/usuarios/{id}     ó obter usu·rio por id
  - POST /api/usuarios          ó criar usu·rio
  - PUT  /api/usuarios          ó atualizar usu·rio
  - DELETE /api/usuarios/{id}   ó soft delete (IsDeleted = true)

- Servicos
  - GET  /api/servicos          ó lista serviÁos (n„o deletados)
  - GET  /api/servicos/{id}     ó obter serviÁo por id
  - POST /api/servicos          ó criar serviÁo
  - PUT  /api/servicos          ó atualizar serviÁo
  - DELETE /api/servicos/{id}   ó soft delete

- Profissionais
  - GET  /api/profissionais     ó lista profissionais (n„o deletados)
  - GET  /api/profissionais/{id}ó obter profissional por id
  - POST /api/profissionais     ó criar profissional
  - PUT  /api/profissionais     ó atualizar profissional
  - DELETE /api/profissionais/{id} ó soft delete

- Agendamentos
  - GET  /api/Agendamentos      ó lista agendamentos
  - GET  /api/Agendamentos/{id} ó obter agendamento por id
  - POST /api/Agendamentos      ó criar agendamento
  - PUT  /api/Agendamentos      ó atualizar agendamento
  - DELETE /api/Agendamentos/{id} ó remover agendamento

ObservaÁıes importantes
- IDs: `Usuario.Id` È `Guid` (armazenado como `binary(16)` no MySQL). `Servico.Id` e `Profissional.Id` s„o `int`.
- Antes de criar um agendamento, crie um usu·rio, serviÁo e profissional e use os IDs retornados (o serviÁo valida FKs antes de inserir).
- Senhas: atualmente armazenadas em texto. Para produÁ„o, implemente hashing (BCrypt/Argon2) e endpoints de autenticaÁ„o.
- SQL schema: se precisar recriar o banco, h· um arquivo `sql/schema_mysql.sql` com o DDL usado originalmente.

Arquitetura e estudo
- Pontos para estudar: ASP.NET Core, EF Core, DI, Repository pattern, DTOs, migrations, testes (xUnit), Docker, JWT.

Suporte
- Arquivo Postman: `postman/MinhaApi.postman_collection.json`
- Swagger UI: `https://localhost:{porta}/swagger` (verifique porta apÛs rodar a API)

Boa sorte ao testar ó se precisar de scripts de seed, migraÁıes EF ou docker-compose, eu gero para vocÍ.



---

## Produ√ß√£o (Docker + GitHub Actions)

A API roda em produ√ß√£o em `https://api-agendamento.jeimilimendes.com.br`, junto com o MySQL,
na mesma VPS do portf√≥lio (pasta `~/agendamento`, projeto Compose `agendamento`).

| Arquivo | Para qu√™ |
| --- | --- |
| `Dockerfile` (target `final`) | Imagem de runtime .NET 8 Alpine, usu√°rio n√£o-root, healthcheck em `/health` |
| `deploy/docker-compose.prod.yml` | MySQL + API + frontend em produ√ß√£o (HTTPS pelo Caddy do portf√≥lio, rede `edge`) |
| `deploy/mysql/init/` | Schema e cat√°logo inicial, aplicados s√≥ na primeira subida do banco |
| `.github/workflows/deploy.yml` | Build, push para o GHCR e deploy na VPS a cada push na `master` |

Vari√°veis de ambiente da API:

| Vari√°vel | Descri√ß√£o |
| --- | --- |
| `DB_HOST`, `DB_NAME`, `DB_USER`, `DB_PASS` | Conex√£o com o MySQL (ou `DEFAULT_CONNECTION`) |
| `JWT_KEY` | Chave de assinatura do JWT (m√≠nimo 32 caracteres, obrigat√≥ria fora de Development) |
| `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION_HOURS` | Opcionais |
| `ADMIN_EMAILS` | E-mails com perfil admin (separados por v√≠rgula) |
| `CORS_ORIGINS` | Origens permitidas (separadas por v√≠rgula) |
| `MYSQL_SERVER_VERSION` | Opcional: fixa a vers√£o do MySQL (evita autodetec√ß√£o no start) |

Secrets do GitHub usados pelo workflow: `VPS_HOST`, `VPS_USER`, `VPS_SSH_KEY`
(opcionais `VPS_PORT`, `VPS_FINGERPRINT`), `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`,
`JWT_KEY` e, opcionalmente, `ADMIN_EMAILS`.

> A senha do root do MySQL s√≥ √© aplicada na primeira inicializa√ß√£o do volume `db_data`.
> N√£o rode `docker compose down -v` em produ√ß√£o: isso apaga o banco.
