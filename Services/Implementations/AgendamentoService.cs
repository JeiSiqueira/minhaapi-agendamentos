using System.Data;
using Microsoft.EntityFrameworkCore;
using MinhaApi.Data;
using MinhaApi.DTOs.Agendamento;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Exceptions;
using MinhaApi.Services.Interfaces;
using MySqlConnector;

namespace MinhaApi.Services.Implementations;

public class AgendamentoService : IAgendamentoService
{
    // Código do MySQL para deadlock: acontece quando dois pedidos disputam o mesmo horário ao mesmo tempo
    private const int MySqlDeadlock = 1213;

    private readonly IAgendamentoRepository _repository;
    private readonly AppDbContext _context;

    public AgendamentoService(IAgendamentoRepository repository, AppDbContext context)
    {
        _repository = repository;
        _context = context;
    }

    private static AgendamentoResponseDto ParaDto(Agendamento a) => new()
    {
        Id = a.Id,
        Data = a.Data,
        UsuarioId = a.UsuarioId,
        Cliente = a.Usuario?.Nome ?? string.Empty,
        Servico = a.Servico?.Nome ?? string.Empty,
        Profissional = a.Profissional?.Nome ?? string.Empty
    };

    public IEnumerable<AgendamentoResponseDto> Listar() =>
        _repository.Listar().Select(ParaDto).ToList();

    public IEnumerable<AgendamentoResponseDto> ObterPorUsuario(Guid usuarioId) =>
        _repository.ObterPorUsuario(usuarioId).Select(ParaDto).ToList();

    public AgendamentoResponseDto? ObterPorId(Guid id)
    {
        var agendamento = _repository.ObterPorIdComIncludes(id);
        return agendamento == null ? null : ParaDto(agendamento);
    }

    public AgendamentoResponseDto Criar(AgendamentoCreateDto dto)
    {
        ValidarRelacionamentos(dto.UsuarioId, dto.ServicoId, dto.ProfissionalId);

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

        return ParaDto(_repository.ObterPorIdComIncludes(agendamento.Id)!);
    }

    public AgendamentoResponseDto? Atualizar(AgendamentoUpdateDto dto)
    {
        var agendamento = _repository.ObterPorIdComIncludes(dto.Id);
        if (agendamento == null) return null;

        ValidarRelacionamentos(dto.UsuarioId, dto.ServicoId, dto.ProfissionalId);

        var data = NormalizarParaUtc(dto.Data);
        ValidarDataFutura(data);

        ExecutarComBloqueioDeHorario(() =>
        {
            ValidarDisponibilidade(dto.ProfissionalId, dto.ServicoId, data, ignorarAgendamentoId: agendamento.Id);

            agendamento.UsuarioId = dto.UsuarioId;
            agendamento.ServicoId = dto.ServicoId;
            agendamento.ProfissionalId = dto.ProfissionalId;
            agendamento.Data = data;
            _repository.Update(agendamento);
        });

        return ParaDto(_repository.ObterPorIdComIncludes(agendamento.Id)!);
    }

    public bool Remover(Guid id)
    {
        if (_repository.ObterPorIdComIncludes(id) == null) return false;

        _repository.Remove(id);
        return true;
    }

    public IEnumerable<HorarioOcupadoDto> ObterHorariosOcupados(int profissionalId, DateTime inicio, DateTime fim)
    {
        var inicioUtc = NormalizarParaUtc(inicio);
        var fimUtc = NormalizarParaUtc(fim);
        if (fimUtc <= inicioUtc) throw new ArgumentException("O fim do período deve ser maior que o início.");
        if ((fimUtc - inicioUtc).TotalDays > 31) throw new ArgumentException("Consulte no máximo 31 dias por vez.");

        return BuscarIntervalos(profissionalId, inicioUtc, fimUtc, ignorarAgendamentoId: null)
            .OrderBy(i => i.Inicio)
            .Select(i => new HorarioOcupadoDto
            {
                Inicio = DateTime.SpecifyKind(i.Inicio, DateTimeKind.Utc),
                Fim = DateTime.SpecifyKind(i.Fim, DateTimeKind.Utc)
            })
            .ToList();
    }

    // ---------- Regras de negócio ----------

    /// <summary>Confere se usuário, serviço e profissional existem antes de gravar (evita erro de chave estrangeira).</summary>
    private void ValidarRelacionamentos(Guid usuarioId, int servicoId, int profissionalId)
    {
        if (!_context.Usuarios.Any(u => u.Id == usuarioId))
            throw new KeyNotFoundException("Usuário não encontrado.");
        if (!_context.Servicos.Any(s => s.Id == servicoId && !s.IsDeleted))
            throw new KeyNotFoundException("Serviço não encontrado.");
        if (!_context.Profissionais.Any(p => p.Id == profissionalId && !p.IsDeleted))
            throw new KeyNotFoundException("Profissional não encontrado.");
    }

    private static void ValidarDataFutura(DateTime dataUtc)
    {
        if (dataUtc < DateTime.UtcNow)
            throw new ArgumentException("Não é permitido agendar para datas ou horários passados.");
    }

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

    /// <summary>Intervalos (início/fim) de agendamentos do profissional que cruzam o período pedido.</summary>
    private List<(DateTime Inicio, DateTime Fim)> BuscarIntervalos(int profissionalId, DateTime inicio, DateTime fim, Guid? ignorarAgendamentoId)
    {
        // Agendamentos que começam até 24 h antes ainda podem invadir o período (serviços longos)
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
    /// Verificação + gravação numa transação serializável, para que dois pedidos
    /// simultâneos não reservem o mesmo horário.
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
        for (; ex != null; ex = ex.InnerException)
            if (ex is MySqlException { Number: MySqlDeadlock }) return true;
        return false;
    }

    /// <summary>Datas sem fuso são tratadas como UTC (o padrão da API).</summary>
    private static DateTime NormalizarParaUtc(DateTime data) => data.Kind == DateTimeKind.Local
        ? data.ToUniversalTime()
        : DateTime.SpecifyKind(data, DateTimeKind.Utc);
}
