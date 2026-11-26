using Microsoft.EntityFrameworkCore;
using MinhaApi.Data;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Repositories.Implementations;

public class ServicoRepository : IServicoRepository
{
    private readonly AppDbContext _context;

    public ServicoRepository(AppDbContext context)
    {
        _context = context;
    }

    public IEnumerable<Servico> Listar() =>
        _context.Servicos.Where(s => !s.IsDeleted).AsNoTracking().ToList();

    public Servico? ObterPorId(int id)
    {
        var servico = _context.Servicos.Find(id);
        return servico is { IsDeleted: false } ? servico : null;
    }

    public void Add(Servico servico)
    {
        _context.Servicos.Add(servico);
        _context.SaveChanges();
    }

    public void Update(Servico servico)
    {
        _context.Servicos.Update(servico);
        _context.SaveChanges();
    }

    public void RemoveSoft(int id)
    {
        var servico = _context.Servicos.Find(id);
        if (servico == null) return;

        servico.IsDeleted = true;
        _context.SaveChanges();
    }
}
