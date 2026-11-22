-- =========================================================
-- Catálogo inicial do salão (serviços e profissionais).
-- Roda só na PRIMEIRA inicialização do banco de produção.
-- Não cria usuários nem agendamentos: os clientes se cadastram pela aplicação.
-- =========================================================
INSERT INTO servicos (nome, preco, duracaominutos) VALUES
  ('Corte de cabelo', 50.00, 30),
  ('Manicure',        35.00, 45),
  ('Escova',          60.00, 40);

INSERT INTO profissionais (nome) VALUES
  ('Ana Souza'),
  ('Carlos Lima');
