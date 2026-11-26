using MinhaApi.Data;
using MinhaApi.DTOs.Usuario;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace MinhaApi.Services.Implementations;

public class UsuarioService : IUsuarioService
{
    private readonly AppDbContext _context;
    private readonly IUsuarioRepository _repository;

    private const int WorkFactor = 11;

    private static bool SenhaEstaComHash(string senha) =>
        senha.StartsWith("$2a$") || senha.StartsWith("$2b$") || senha.StartsWith("$2y$");

    public UsuarioService(AppDbContext context, IUsuarioRepository repository)
    {
        _context = context;
        _repository = repository;
    }

    public UsuarioResponseDto Criar(UsuarioCreateDto dto)
    {
        var email = dto.Email.Trim();
        if (_context.Usuarios.Any(u => u.Email == email && !u.IsDeleted))
            throw new InvalidOperationException("Já existe um usuário cadastrado com este e-mail.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = dto.Nome.Trim(),
            Email = email,
            // A senha nunca é armazenada em texto: guardamos apenas o hash BCrypt.
            // O "salt" é gerado automaticamente e fica embutido no próprio hash,
            // por isso dois usuários com a mesma senha têm hashes diferentes.
            Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha, WorkFactor),
            IsDeleted = false
        };

        _repository.AddAsync(usuario).GetAwaiter().GetResult();

        return new UsuarioResponseDto
        {
            Id = usuario.Id,
            Nome = usuario.Nome,
            Email = usuario.Email
        };
    }

    public async Task<UsuarioResponseDto?> ObterPorIdAsync(Guid id)
    {
        var u = await _repository.ObterPorIdAsync(id);
        if (u == null) return null;

        return new UsuarioResponseDto
        {
            Id = u.Id,
            Nome = u.Nome,
            Email = u.Email
        };
    }

    public UsuarioResponseDto? Atualizar(UsuarioUpdateDto dto)
    {
        var u = _context.Usuarios.Find(dto.Id);
        if (u == null || u.IsDeleted) return null;

        u.Nome = dto.Nome;
        u.Email = dto.Email;

        _context.Usuarios.Update(u);
        _context.SaveChanges();

        return new UsuarioResponseDto
        {
            Id = u.Id,
            Nome = u.Nome,
            Email = u.Email
        };
    }

    public bool Remover(Guid id)
    {
        var u = _context.Usuarios.Find(id);
        if (u == null || u.IsDeleted) return false;

        _repository.RemoveSoft(id);
        return true;
    }

    public IEnumerable<UsuarioResponseDto> Listar()
    {
        return _repository.Listar().Select(u => new UsuarioResponseDto
        {
            Id = u.Id,
            Nome = u.Nome,
            Email = u.Email
        }).ToList();
    }

    public async Task<UsuarioResponseDto?> AutenticarAsync(UsuarioLoginDto dto)
    {
        var u = await _repository.ObterPorEmailAsync(dto.Email.Trim());
        if (u == null) return null;

        if (SenhaEstaComHash(u.Senha))
        {
            if (!BCrypt.Net.BCrypt.Verify(dto.Senha, u.Senha)) return null;
        }
        else
        {
            // Compatibilidade com usuários antigos (senha em texto puro):
            // valida uma última vez e já regrava a senha com hash BCrypt
            if (u.Senha != dto.Senha) return null;
            u.Senha = BCrypt.Net.BCrypt.HashPassword(dto.Senha, WorkFactor);
            await _context.SaveChangesAsync();
        }

        return new UsuarioResponseDto
        {
            Id = u.Id,
            Nome = u.Nome,
            Email = u.Email
        };
    }
}
