-- =========================================================
-- Schema do MinhaApi (.NET) para MySQL 8 - PRODUÇÃO
-- Executado automaticamente pelo container MySQL apenas na
-- PRIMEIRA inicialização (volume vazio), dentro do banco
-- MYSQL_DATABASE. Depois disso não roda de novo (dados preservados).
-- Compatível com o mapeamento do AppDbContext:
--   Guid -> BINARY(16) | int -> AUTO_INCREMENT
-- =========================================================

CREATE TABLE IF NOT EXISTS usuarios (
  id        BINARY(16)   NOT NULL,
  nome      VARCHAR(255) NOT NULL,
  email     VARCHAR(255) NOT NULL,
  senha     VARCHAR(255) NOT NULL, -- hash BCrypt
  IsDeleted TINYINT(1)   NOT NULL DEFAULT 0,
  PRIMARY KEY (id),
  KEY ix_usuarios_email (email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS servicos (
  id             INT           NOT NULL AUTO_INCREMENT,
  nome           VARCHAR(255)  NOT NULL,
  preco          DECIMAL(18,2) NOT NULL,
  duracaominutos INT           NOT NULL,
  IsDeleted      TINYINT(1)    NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS profissionais (
  id        INT          NOT NULL AUTO_INCREMENT,
  nome      VARCHAR(255) NOT NULL,
  IsDeleted TINYINT(1)   NOT NULL DEFAULT 0,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS agendamentos (
  id             BINARY(16)  NOT NULL,
  data           DATETIME(6) NOT NULL, -- horário em UTC
  usuarioid      BINARY(16)  NOT NULL,
  servicoid      INT         NOT NULL,
  profissionalid INT         NOT NULL,
  PRIMARY KEY (id),
  KEY ix_agendamentos_usuarioid (usuarioid),
  KEY ix_agendamentos_servicoid (servicoid),
  -- consulta de horários ocupados por profissional
  KEY ix_agendamentos_profissional_data (profissionalid, data),
  CONSTRAINT fk_agendamentos_usuarios      FOREIGN KEY (usuarioid)      REFERENCES usuarios(id),
  CONSTRAINT fk_agendamentos_servicos      FOREIGN KEY (servicoid)      REFERENCES servicos(id),
  CONSTRAINT fk_agendamentos_profissionais FOREIGN KEY (profissionalid) REFERENCES profissionais(id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
