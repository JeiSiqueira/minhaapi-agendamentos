using MinhaApi.Models;

namespace MinhaApi.Repositories.Interfaces;

public interface IServicoRepository
{
    IEnumerable<Servico> Listar();
    Servico? ObterPorId(int id);
    void Add(Servico servico);
    void Update(Servico servico);
    void RemoveSoft(int id);
}
