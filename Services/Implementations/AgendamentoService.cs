using MinhaApi.Data;
using MinhaApi.DTOs.Agendamento;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace MinhaApi.Services.Implementations
{
    public class AgendamentoService : IAgendamentoService
    {
        private readonly IAgendamentoRepository _repository;
        private readonly AppDbContext _context;

        // Código de erro do MySQL para deadlock (ocorre quando dois agendamentos disputam o mesmo horário ao mesmo tempo)
        private const int MySqlDeadlock = 1213;

        public AgendamentoService(IAgendamentoRepository repository, AppDbContext context)
        {
            _repository = repository;
            _context = context;
        }

        public IEnumerable<AgendamentoResponseDto> Listar()
        {
            var lista = _repository.Listar();

            return lista.Select(a => new AgendamentoResponseDto
            {
                Id = a.Id,
                Data = a.Data,
                UsuarioId = a.UsuarioId,
                Cliente = a.Usuario != null ? a.Usuario.Nome : string.Empty,
                Servico = a.Servico != null ? a.Servico.Nome : string.Empty,
                Profissional = a.Profissional != null ? a.Profissional.Nome : string.Empty
            }).ToList();
        }

        public AgendamentoResponseDto Criar(AgendamentoCreateDto dto)
        {
            // Validate foreign keys exist to avoid DB FK violations
            var usuarioExists = _context.Usuarios.Any(u => u.Id == dto.UsuarioId);
            if (!usuarioExists)
                throw new KeyNotFoundException("Usuario not found");

            var servicoExists = _context.Servicos.Any(s => s.Id == dto.ServicoId);
            if (!servicoExists)
                throw new KeyNotFoundException("Servico not found");

            var profissionalExists = _context.Profissionais.Any(p => p.Id == dto.ProfissionalId);
            if (!profissionalExists)
                throw new KeyNotFoundException("Profissional not found");

            var data = NormalizarParaUtc(dto.Data);
            ValidarDataFutura(data);

            var agendamento = new Agendamento
            {
                Id = Guid.NewGuid(),
                UsuarioId = dto.UsuarioId,
                ServicoId = dto.ServicoId,
                ProfissionalId = dto.ProfissionalId,
                Data = data
            };

            ExecutarComBloqueioDeHorario(() =>
            {
                ValidarDisponibilidade(dto.ProfissionalId, dto.ServicoId, data, ignorarAgendamentoId: null);
                _repository.Add(agendamento);
            });

            var criado = _repository.ObterPorIdComIncludes(agendamento.Id);

            return new AgendamentoResponseDto
            {
                Id = agendamento.Id,
                Data = agendamento.Data,
                UsuarioId = agendamento.UsuarioId,
                Cliente = criado?.Usuario?.Nome ?? string.Empty,
                Servico = criado?.Servico?.Nome ?? string.Empty,
                Profissional = criado?.Profissional?.Nome ?? string.Empty
            };
        }

        public AgendamentoResponseDto? ObterPorId(Guid id)
        {
            var ag = _repository.ObterPorIdComIncludes(id);
            if (ag == null) return null;

            return new AgendamentoResponseDto
            {
                Id = ag.Id,
                Data = ag.Data,
                UsuarioId = ag.UsuarioId,
                Cliente = ag.Usuario?.Nome ?? string.Empty,
                Servico = ag.Servico?.Nome ?? string.Empty,
                Profissional = ag.Profissional?.Nome ?? string.Empty
            };
        }

        public bool Remover(Guid id)
        {
            var ag = _repository.ObterPorIdComIncludes(id);
            if (ag == null) return false;

            _repository.Remove(id);
            return true;
        }

        public AgendamentoResponseDto? Atualizar(AgendamentoUpdateDto dto)
        {
            var ag = _repository.ObterPorIdComIncludes(dto.Id);
            if (ag == null) return null;

            // validate fks
            if (!_context.Usuarios.Any(u => u.Id == dto.UsuarioId)) throw new KeyNotFoundException("Usuario not found");
            if (!_context.Servicos.Any(s => s.Id == dto.ServicoId)) throw new KeyNotFoundException("Servico not found");
            if (!_context.Profissionais.Any(p => p.Id == dto.ProfissionalId)) throw new KeyNotFoundException("Profissional not found");

            var data = NormalizarParaUtc(dto.Data);
            ValidarDataFutura(data);

            ExecutarComBloqueioDeHorario(() =>
            {
                ValidarDisponibilidade(dto.ProfissionalId, dto.ServicoId, data, ignorarAgendamentoId: ag.Id);

                ag.UsuarioId = dto.UsuarioId;
                ag.ServicoId = dto.ServicoId;
                ag.ProfissionalId = dto.ProfissionalId;
                ag.Data = data;

                _repository.Update(ag);
            });

            var atualizado = _repository.ObterPorIdComIncludes(ag.Id);

            return new AgendamentoResponseDto
            {
                Id = atualizado!.Id,
                Data = atualizado.Data,
                UsuarioId = atualizado.UsuarioId,
                Cliente = atualizado.Usuario?.Nome ?? string.Empty,
                Servico = atualizado.Servico?.Nome ?? string.Empty,
                Profissional = atualizado.Profissional?.Nome ?? string.Empty
            };
        }

        public IEnumerable<AgendamentoResponseDto> ObterPorUsuario(Guid usuarioId)
        {
            var lista = _repository.ObterPorUsuario(usuarioId);

            return lista.Select(a => new AgendamentoResponseDto
            {
                Id = a.Id,
                Data = a.Data,
                UsuarioId = a.UsuarioId,
                Cliente = a.Usuario != null ? a.Usuario.Nome : string.Empty,
                Servico = a.Servico != null ? a.Servico.Nome : string.Empty,
                Profissional = a.Profissional != null ? a.Profissional.Nome : string.Empty
            }).ToList();
        }

        public IEnumerable<HorarioOcupadoDto> ObterHorariosOcupados(int profissionalId, DateTime inicio, DateTime fim)
        {
            var inicioUtc = NormalizarParaUtc(inicio);
            var fimUtc = NormalizarParaUtc(fim);
            if (fimUtc <= inicioUtc) throw new ArgumentException("O fim do período deve ser maior que o início.");
            if ((fimUtc - inicioUtc).TotalDays > 31) throw new ArgumentException("Consulte no máximo 31 dias por vez.");

            // Só expõe os intervalos ocupados (sem dados do cliente)
            return BuscarIntervalos(profissionalId, inicioUtc, fimUtc, ignorarAgendamentoId: null)
                .OrderBy(i => i.Inicio)
                .Select(i => new HorarioOcupadoDto
                {
                    Inicio = DateTime.SpecifyKind(i.Inicio, DateTimeKind.Utc),
                    Fim = DateTime.SpecifyKind(i.Fim, DateTimeKind.Utc)
                })
                .ToList();
        }

        // ---------- Regras de horário ----------

        /// <summary>
        /// Impede dois agendamentos do mesmo profissional com horários sobrepostos,
        /// considerando a duração de cada serviço.
        /// </summary>
        private void ValidarDisponibilidade(int profissionalId, int servicoId, DateTime inicio, Guid? ignorarAgendamentoId)
        {
            var duracao = _context.Servicos.Where(s => s.Id == servicoId).Select(s => s.DuracaoMinutos).First();
            var fim = inicio.AddMinutes(Math.Max(duracao, 1));

            if (BuscarIntervalos(profissionalId, inicio, fim, ignorarAgendamentoId).Any())
                throw new HorarioIndisponivelException("Este horário já está ocupado para o profissional escolhido. Escolha outro horário.");
        }

        private List<(DateTime Inicio, DateTime Fim)> BuscarIntervalos(int profissionalId, DateTime inicio, DateTime fim, Guid? ignorarAgendamentoId)
        {
            // Agendamentos que começam até 24h antes podem invadir o período (serviços longos)
            var janelaInicio = inicio.AddHours(-24);

            return _context.Agendamentos
                .Where(a => a.ProfissionalId == profissionalId
                            && (ignorarAgendamentoId == null || a.Id != ignorarAgendamentoId)
                            && a.Data < fim
                            && a.Data > janelaInicio)
                .Select(a => new { a.Data, Duracao = a.Servico != null ? a.Servico.DuracaoMinutos : 0 })
                .AsEnumerable()
                .Select(a => (Inicio: a.Data, Fim: a.Data.AddMinutes(Math.Max(a.Duracao, 1))))
                .Where(i => i.Fim > inicio)
                .ToList();
        }

        /// <summary>
        /// Executa verificação + gravação numa transação serializável, para que duas
        /// requisições simultâneas não reservem o mesmo horário.
        /// </summary>
        private void ExecutarComBloqueioDeHorario(Action acao)
        {
            try
            {
                using var transacao = _context.Database.BeginTransaction(IsolationLevel.Serializable);
                acao();
                transacao.Commit();
            }
            catch (Exception ex) when (EhDeadlock(ex))
            {
                throw new HorarioIndisponivelException("Outro agendamento foi feito para este horário agora mesmo. Escolha outro horário.");
            }
        }

        private static bool EhDeadlock(Exception? ex)
        {
            while (ex != null)
            {
                if (ex is MySqlConnector.MySqlException mysql && mysql.Number == MySqlDeadlock) return true;
                ex = ex.InnerException;
            }
            return false;
        }

        private static void ValidarDataFutura(DateTime dataUtc)
        {
            if (dataUtc < DateTime.UtcNow)
                throw new ArgumentException("Não é permitido agendar para datas ou horários passados.");
        }

        private static DateTime NormalizarParaUtc(DateTime data) => data.Kind switch
        {
            DateTimeKind.Local => data.ToUniversalTime(),
            _ => DateTime.SpecifyKind(data, DateTimeKind.Utc)
        };
    }

    public class HorarioIndisponivelException : Exception
    {
        public HorarioIndisponivelException(string message) : base(message) { }
    }
}
