using Microsoft.EntityFrameworkCore;
using MinhaApi.Data;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Repositories.Implementations;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _context;

    public UsuarioRepository(AppDbContext context)
    {
        _context = context;
    }

    public IEnumerable<Usuario> Listar() =>
        _context.Usuarios.Where(u => !u.IsDeleted).AsNoTracking().ToList();

    public Usuario? ObterPorId(Guid id)
    {
        var usuario = _context.Usuarios.Find(id);
        return usuario is { IsDeleted: false } ? usuario : null;
    }

    public async Task<Usuario?> ObterPorIdAsync(Guid id)
    {
        var usuario = await _context.Usuarios.FindAsync(id);
        return usuario is { IsDeleted: false } ? usuario : null;
    }

    public Task<Usuario?> ObterPorEmailAsync(string email) =>
        _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted);

    public bool EmailEmUso(string email) =>
        _context.Usuarios.Any(u => u.Email == email && !u.IsDeleted);

    public void Add(Usuario usuario)
    {
        _context.Usuarios.Add(usuario);
        _context.SaveChanges();
    }

    public void Update(Usuario usuario)
    {
        _context.Usuarios.Update(usuario);
        _context.SaveChanges();
    }

    public async Task UpdateAsync(Usuario usuario)
    {
        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync();
    }

    public void RemoveSoft(Guid id)
    {
        var usuario = _context.Usuarios.Find(id);
        if (usuario == null) return;

        usuario.IsDeleted = true;
        _context.SaveChanges();
    }
}
