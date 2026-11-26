# MinhaApi — Agendamentos (Back-end)

API REST para um sistema de agendamento de salão de beleza, desenvolvida em C# com .NET 8 e MySQL.

A API permite gerenciar usuários, serviços, profissionais e agendamentos, com arquitetura em camadas, soft delete e documentação via Swagger.

> **Front-end:** [minhaapp-agendamentos](https://github.com/JeiSiqueira/minhaapp-agendamentos) (React + TypeScript)

<!-- Adicione aqui uma captura de tela do Swagger:
![Swagger](docs/swagger.png)
-->

## Tecnologias

- C#
- .NET 8
- ASP.NET Core Web API
- Entity Framework Core
- MySQL
- BCrypt
- Swagger / OpenAPI
- Postman
- Git / GitHub

## Funcionalidades

- Cadastro e login de usuários, com senhas armazenadas como hash (BCrypt)
- CRUD de **Usuários**, **Serviços**, **Profissionais** e **Agendamentos**
- Soft delete (`IsDeleted`) para Usuários, Serviços e Profissionais
- Validação das chaves estrangeiras antes de criar um agendamento (usuário, serviço e profissional precisam existir)
- Mapeamento no EF Core (`OnModelCreating`) com nomes de tabelas e colunas em minúsculas, compatível com o schema MySQL
- Carregamento automático de variáveis de ambiente a partir de um arquivo `.env`
- Documentação interativa com Swagger (ambiente de desenvolvimento)
- Coleção do Postman incluída no repositório

## Arquitetura

O projeto é organizado em camadas, separando as responsabilidades da aplicação:

```
Controllers → Services → Repositories → DbContext (AppDbContext)
```

- **Controllers:** recebem as requisições HTTP e retornam as respostas
- **Services:** concentram as regras de negócio e validações
- **Repositories:** acesso aos dados
- **AppDbContext:** configuração do EF Core e mapeamento com o MySQL

## Endpoints

### Usuários

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/usuarios` | Lista usuários (não deletados) |
| GET | `/api/usuarios/{id}` | Busca usuário por id |
| POST | `/api/usuarios` | Cria usuário (a senha é salva como hash) |
| POST | `/api/usuarios/login` | Valida as credenciais e retorna os dados do usuário |
| PUT | `/api/usuarios` | Atualiza usuário |
| DELETE | `/api/usuarios/{id}` | Soft delete (`IsDeleted = true`) |

### Serviços

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/servicos` | Lista serviços (não deletados) |
| GET | `/api/servicos/{id}` | Busca serviço por id |
| POST | `/api/servicos` | Cria serviço |
| PUT | `/api/servicos` | Atualiza serviço |
| DELETE | `/api/servicos/{id}` | Soft delete |

### Profissionais

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/profissionais` | Lista profissionais (não deletados) |
| GET | `/api/profissionais/{id}` | Busca profissional por id |
| POST | `/api/profissionais` | Cria profissional |
| PUT | `/api/profissionais` | Atualiza profissional |
| DELETE | `/api/profissionais/{id}` | Soft delete |

### Agendamentos

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/Agendamentos` | Lista agendamentos |
| GET | `/api/Agendamentos/{id}` | Busca agendamento por id |
| POST | `/api/Agendamentos` | Cria agendamento |
| PUT | `/api/Agendamentos` | Atualiza agendamento |
| DELETE | `/api/Agendamentos/{id}` | Remove agendamento |

## Banco de dados

- MySQL com Entity Framework Core
- O script `sql/schema_mysql.sql` contém o DDL usado para criar o banco
- `Usuario.Id` é do tipo `Guid` (armazenado como `binary(16)`); `Servico.Id` e `Profissional.Id` são `int`

## Como executar

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- MySQL
- Git

### Passo a passo

1. Clone o repositório:

```bash
git clone https://github.com/JeiSiqueira/minhaapi-agendamentos.git
cd minhaapi-agendamentos
```

2. Crie o banco de dados executando o script `sql/schema_mysql.sql` no MySQL.

3. Configure a conexão com o banco. A forma recomendada é criar um arquivo `.env` na raiz do projeto (já incluído no `.gitignore`):

```env
DB_HOST=localhost
DB_NAME=minhaapidb
DB_USER=root
DB_PASS=sua_senha
```

O `Program.cs` carrega o `.env` automaticamente, sem sobrescrever variáveis de ambiente já existentes.

Como alternativa, ajuste a connection string no `appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=minhaapidb;User=root;Password=sua_senha;"
}
```

> Nunca faça commit de senhas reais. Use apenas o `.env` ou variáveis de ambiente.

4. Execute a API:

```bash
dotnet run
```

No PowerShell, para rodar em ambiente de desenvolvimento:

```powershell
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run
```

## Documentação e testes

- **Swagger:** em ambiente de desenvolvimento, acesse `https://localhost:{porta}/swagger`. A porta aparece na saída do `dotnet run`.
- **Postman:** importe a coleção `postman/MinhaApi.postman_collection.json` e altere a variável `baseUrl`, se necessário.

### Fluxo para testar um agendamento

1. Crie um usuário, um serviço e um profissional
2. Use os IDs retornados para criar o agendamento (a API valida as chaves estrangeiras antes de inserir)

## Melhorias futuras

- Testes automatizados (xUnit)
- EF Core Migrations

## Autora

**Jeimili Siqueira Mendes**
[GitHub](https://github.com/JeiSiqueira) | [LinkedIn](https://www.linkedin.com/in/jeimili-siqueira)

Projeto desenvolvido para estudo, prática e construção de portfólio profissional, com foco em APIs REST com C# e .NET e integração com banco de dados relacional.

---

## Produção (Docker + GitHub Actions)

A API roda em produção em `https://api-agendamento.jeimilimendes.com.br`, junto com o MySQL,
na mesma VPS do portfólio (pasta `~/agendamento`, projeto Compose `agendamento`).

| Arquivo | Para quê |
| --- | --- |
| `Dockerfile` (target `final`) | Imagem de runtime .NET 8 Alpine, usuário não-root, healthcheck em `/health` |
| `deploy/docker-compose.prod.yml` | MySQL + API + frontend em produção (HTTPS pelo Caddy do portfólio, rede `edge`) |
| `deploy/mysql/init/` | Schema e catálogo inicial, aplicados só na primeira subida do banco |
| `.github/workflows/deploy.yml` | Build, push para o GHCR e deploy na VPS a cada push na `master` |

Variáveis de ambiente da API:

| Variável | Descrição |
| --- | --- |
| `DB_HOST`, `DB_NAME`, `DB_USER`, `DB_PASS` | Conexão com o MySQL (ou `DEFAULT_CONNECTION`) |
| `JWT_KEY` | Chave de assinatura do JWT (mínimo 32 caracteres, obrigatória fora de Development) |
| `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION_HOURS` | Opcionais |
| `ADMIN_EMAILS` | E-mails com perfil admin (separados por vírgula) |
| `CORS_ORIGINS` | Origens permitidas (separadas por vírgula) |
| `MYSQL_SERVER_VERSION` | Opcional: fixa a versão do MySQL (evita autodetecção no start) |

Secrets do GitHub usados pelo workflow: `VPS_HOST`, `VPS_USER`, `VPS_SSH_KEY`
(opcionais `VPS_PORT`, `VPS_FINGERPRINT`), `MYSQL_PASSWORD`, `MYSQL_ROOT_PASSWORD`,
`JWT_KEY` e, opcionalmente, `ADMIN_EMAILS`.

> A senha do root do MySQL só é aplicada na primeira inicialização do volume `db_data`.
> Não rode `docker compose down -v` em produção: isso apaga o banco.
