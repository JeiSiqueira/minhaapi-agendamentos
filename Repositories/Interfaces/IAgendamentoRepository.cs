using MinhaApi.Models;

namespace MinhaApi.Repositories.Interfaces;

public interface IAgendamentoRepository
{
    IEnumerable<Agendamento> Listar();
    IEnumerable<Agendamento> ObterPorUsuario(Guid usuarioId);
    Agendamento? ObterPorIdComIncludes(Guid id);
    void Add(Agendamento agendamento);
    void Update(Agendamento agendamento);
    void Remove(Guid id);
}
