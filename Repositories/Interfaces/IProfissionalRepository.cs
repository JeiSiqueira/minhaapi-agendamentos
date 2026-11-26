using MinhaApi.Models;

namespace MinhaApi.Repositories.Interfaces;

public interface IProfissionalRepository
{
    IEnumerable<Profissional> Listar();
    Profissional? ObterPorId(int id);
    void Add(Profissional profissional);
    void Update(Profissional profissional);
    void RemoveSoft(int id);
}
