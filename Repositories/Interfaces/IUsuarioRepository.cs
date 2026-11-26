using MinhaApi.Models;

namespace MinhaApi.Repositories.Interfaces;

public interface IUsuarioRepository
{
    IEnumerable<Usuario> Listar();
    Usuario? ObterPorId(Guid id);
    Task<Usuario?> ObterPorIdAsync(Guid id);
    Task<Usuario?> ObterPorEmailAsync(string email);
    bool EmailEmUso(string email);
    void Add(Usuario usuario);
    void Update(Usuario usuario);
    Task UpdateAsync(Usuario usuario);
    void RemoveSoft(Guid id);
}
