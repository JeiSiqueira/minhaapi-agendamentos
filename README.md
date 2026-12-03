# MinhaApi — Agendamentos

API REST para agendamento em salão de beleza: clientes se cadastram, escolhem serviço, profissional e horário; administradores mantêm o catálogo.

Construída em **C# / .NET 8** com **MySQL**, autenticação **JWT** e pronta para rodar em **Docker**.

> **Front-end:** [minhaapp-agendamentos](https://github.com/JeiSiqueira/minhaapp-agendamentos) (React + TypeScript)

## Destaques

- **Sem horários duplicados:** antes de gravar, a API verifica se o profissional já tem atendimento no intervalo, considerando a duração de cada serviço. A verificação e a gravação acontecem numa transação `Serializable`, para que dois pedidos simultâneos não reservem o mesmo horário.
- **Autenticação JWT com perfis:** o cliente só vê e altera os próprios agendamentos; o administrador gerencia serviços, profissionais e usuários.
- **Senhas com BCrypt:** contas antigas em texto puro são migradas para hash no primeiro login.
- **"Esqueci a senha"** com link por e-mail (mesmo padrão do Controle Financeiro): o link vale 30 minutos e é de uso único. O token é assinado (HMAC), não precisa de tabela no banco e continua valendo se a API reiniciar; deixa de valer assim que a senha é trocada. A resposta é a mesma para e-mails cadastrados ou não.
- **Proteção contra força bruta:** limite de 10 tentativas por minuto, por IP, em login, cadastro e senha.
- **Datas em UTC** no banco e na API; o front-end converte para o fuso de quem está usando.
- **Exclusão lógica** (`IsDeleted`) de usuários, serviços e profissionais, preservando o histórico de agendamentos.
- **Deploy automatizado:** GitHub Actions gera a imagem Docker, publica no GHCR e atualiza a VPS, conferindo o `/health` no final.

## Tecnologias

| Camada | Tecnologia |
| --- | --- |
| API | ASP.NET Core 8 (Web API), Swagger / OpenAPI |
| Dados | Entity Framework Core 9 + Pomelo (MySQL 8) |
| Segurança | JWT Bearer, BCrypt, rate limiting nativo do ASP.NET Core |
| Infra | Docker (multi-stage, imagem Alpine, usuário não-root), Docker Compose, GitHub Actions |

## Arquitetura

Organizada em camadas, cada uma com uma responsabilidade:

```
Controllers  →  Services  →  Repositories  →  AppDbContext (EF Core)  →  MySQL
  (HTTP)       (regras)      (acesso a dados)
```

```
├── Configuration/      registro de serviços (banco, JWT, CORS, Swagger, rate limit) e leitura do .env
├── Controllers/        endpoints HTTP e regras de acesso por perfil
├── Services/
│   ├── Implementations/  regras de negócio (ex.: conflito de horários)
│   ├── Interfaces/
│   ├── Auth/             token JWT, hash de senha, redefinição de senha e envio de e-mail
│   └── Exceptions/
├── Repositories/       consultas e gravações com EF Core
├── Models/             entidades
├── DTOs/               contratos de entrada e saída da API
├── Data/               AppDbContext e mapeamento das tabelas
├── deploy/             compose de produção e scripts SQL do banco
└── postman/            coleção pronta para testar a API
```

## Como executar

### Com Docker (recomendado)

Só é preciso ter o [Docker](https://www.docker.com/) instalado:

```bash
git clone https://github.com/JeiSiqueira/minhaapi-agendamentos.git
cd minhaapi-agendamentos
docker compose up --build
```

- **Swagger:** http://localhost:5138/swagger
- O banco sobe com as tabelas e um catálogo de exemplo (serviços e profissionais).
- Quem se cadastrar com `admin@exemplo.com` recebe o perfil de administrador.
- Para recomeçar do zero: `docker compose down -v`

### Sem Docker

Pré-requisitos: [.NET 8 SDK](https://dotnet.microsoft.com/download) e MySQL 8.

1. Crie o banco `minhaapidb` e rode os scripts de `deploy/mysql/init/` (tabelas e catálogo).
2. Crie um arquivo `.env` na raiz (ele já está no `.gitignore`):

   ```env
   DB_HOST=localhost
   DB_NAME=minhaapidb
   DB_USER=root
   DB_PASS=sua_senha
   ADMIN_EMAILS=seu@email.com
   ```

3. Rode a API:

   ```bash
   dotnet run --launch-profile http
   ```

   O Swagger abre em http://localhost:5138/swagger.

## Autenticação

1. Cadastre-se em `POST /api/usuarios` ou entre em `POST /api/usuarios/login`. As duas rotas devolvem um `token`.
2. Envie o token nas demais requisições: `Authorization: Bearer <token>`.
   No Swagger, use o botão **Authorize**.

Os e-mails listados em `ADMIN_EMAILS` recebem o perfil **admin**.

## Endpoints

| Método | Rota | Acesso | Descrição |
| --- | --- | --- | --- |
| POST | `/api/usuarios` | público | Cadastro (já devolve o token) |
| POST | `/api/usuarios/login` | público | Login |
| POST | `/api/usuarios/esqueci-senha` | público | Envia o link de redefinição por e-mail |
| POST | `/api/usuarios/redefinir-senha` | público | Troca a senha com o token do link (`{ token, novaSenha }`) |
| GET / PUT / DELETE | `/api/usuarios/{id}` | próprio usuário ou admin | Dados da conta |
| GET | `/api/usuarios` | admin | Lista usuários |
| GET | `/api/servicos`, `/api/servicos/{id}` | público | Catálogo de serviços |
| POST / PUT / DELETE | `/api/servicos` | admin | Mantém o catálogo |
| GET | `/api/profissionais`, `/api/profissionais/{id}` | público | Equipe |
| POST / PUT / DELETE | `/api/profissionais` | admin | Mantém a equipe |
| GET | `/api/agendamentos` | logado | Meus agendamentos (admin: todos) |
| GET | `/api/agendamentos/ocupados` | logado | Horários ocupados de um profissional |
| POST / PUT / DELETE | `/api/agendamentos` | dono ou admin | Agenda, remarca e cancela |
| GET | `/health` | público | Situação da API e do banco |

Respostas de erro seguem os códigos HTTP: `400` dados inválidos ou data passada, `401` sem login, `403` sem permissão, `404` não encontrado, `409` horário ocupado ou e-mail já cadastrado, `429` muitas tentativas.

## Testando com Postman

Importe `postman/MinhaApi.postman_collection.json`. Ao rodar **Cadastrar** ou **Login**, o token é salvo automaticamente e usado nas outras requisições.

## Configuração

| Variável | Descrição |
| --- | --- |
| `DB_HOST`, `DB_NAME`, `DB_USER`, `DB_PASS` | Conexão com o MySQL (ou `DEFAULT_CONNECTION` com a connection string completa) |
| `JWT_KEY` | Chave de assinatura do JWT, com no mínimo 32 caracteres. Obrigatória fora de Development |
| `JWT_ISSUER`, `JWT_AUDIENCE`, `JWT_EXPIRATION_HOURS` | Opcionais (padrão: 8 horas de validade) |
| `ADMIN_EMAILS` | E-mails com perfil admin, separados por vírgula |
| `CORS_ORIGINS` | Origens do front-end permitidas, separadas por vírgula |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASS`, `SMTP_FROM` | Envio do link de "esqueci a senha" (produção: Brevo, `smtp-relay.brevo.com`, porta 587). Sem SMTP, em Development o e-mail com o link aparece no log da API |
| `FRONTEND_URL` | Endereço do site usado no link do e-mail. Padrão: a primeira origem de `CORS_ORIGINS` |
| `MYSQL_SERVER_VERSION` | Opcional: fixa a versão do MySQL e evita a detecção automática no start |

## Deploy

A cada push na `master`, o workflow [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml):

1. gera a imagem de produção (`Dockerfile`, target `final`) e publica no GitHub Container Registry;
2. copia `deploy/docker-compose.prod.yml` para a VPS e grava as credenciais a partir dos *secrets* do GitHub;
3. atualiza o container da API e espera o healthcheck (`/health`, que também testa o banco).

Em pull requests o workflow só compila a imagem, sem publicar. Para voltar a uma versão anterior, rode o workflow manualmente informando a tag (SHA do commit).

Em produção, a API e o MySQL ficam numa rede Docker interna e o HTTPS é feito por um proxy reverso (Caddy).

## Próximos passos

- Testes automatizados (xUnit) para as regras de agendamento
- EF Core Migrations no lugar dos scripts SQL

## Autora

**Jeimili Siqueira Mendes**
[GitHub](https://github.com/JeiSiqueira) · [LinkedIn](https://www.linkedin.com/in/jeimili-siqueira)
