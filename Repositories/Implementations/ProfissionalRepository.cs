using Microsoft.EntityFrameworkCore;
using MinhaApi.Data;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Repositories.Implementations;

public class ProfissionalRepository : IProfissionalRepository
{
    private readonly AppDbContext _context;

    public ProfissionalRepository(AppDbContext context)
    {
        _context = context;
    }

    public IEnumerable<Profissional> Listar() =>
        _context.Profissionais.Where(p => !p.IsDeleted).AsNoTracking().ToList();

    public Profissional? ObterPorId(int id)
    {
        var profissional = _context.Profissionais.Find(id);
        return profissional is { IsDeleted: false } ? profissional : null;
    }

    public void Add(Profissional profissional)
    {
        _context.Profissionais.Add(profissional);
        _context.SaveChanges();
    }

    public void Update(Profissional profissional)
    {
        _context.Profissionais.Update(profissional);
        _context.SaveChanges();
    }

    public void RemoveSoft(int id)
    {
        var profissional = _context.Profissionais.Find(id);
        if (profissional == null) return;

        profissional.IsDeleted = true;
        _context.SaveChanges();
    }
}
