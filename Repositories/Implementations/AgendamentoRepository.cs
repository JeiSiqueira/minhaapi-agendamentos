using Microsoft.EntityFrameworkCore;
using MinhaApi.Data;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;

namespace MinhaApi.Repositories.Implementations;

public class AgendamentoRepository : IAgendamentoRepository
{
    private readonly AppDbContext _context;

    public AgendamentoRepository(AppDbContext context)
    {
        _context = context;
    }

    private IQueryable<Agendamento> ComRelacionamentos() =>
        _context.Agendamentos
            .Include(a => a.Usuario)
            .Include(a => a.Servico)
            .Include(a => a.Profissional);

    public IEnumerable<Agendamento> Listar() =>
        ComRelacionamentos().AsNoTracking().ToList();

    public IEnumerable<Agendamento> ObterPorUsuario(Guid usuarioId) =>
        ComRelacionamentos().Where(a => a.UsuarioId == usuarioId).AsNoTracking().ToList();

    public Agendamento? ObterPorIdComIncludes(Guid id) =>
        ComRelacionamentos().FirstOrDefault(a => a.Id == id);

    public void Add(Agendamento agendamento)
    {
        _context.Agendamentos.Add(agendamento);
        _context.SaveChanges();
    }

    public void Update(Agendamento agendamento)
    {
        _context.Agendamentos.Update(agendamento);
        _context.SaveChanges();
    }

    public void Remove(Guid id)
    {
        var agendamento = _context.Agendamentos.Find(id);
        if (agendamento == null) return;

        _context.Agendamentos.Remove(agendamento);
        _context.SaveChanges();
    }
}
