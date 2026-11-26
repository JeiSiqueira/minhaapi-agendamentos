using MinhaApi.DTOs.Usuario;
using MinhaApi.Models;
using MinhaApi.Repositories.Interfaces;
using MinhaApi.Services.Auth;
using MinhaApi.Services.Interfaces;

namespace MinhaApi.Services.Implementations;

public class UsuarioService : IUsuarioService
{
    private readonly IUsuarioRepository _repository;

    public UsuarioService(IUsuarioRepository repository)
    {
        _repository = repository;
    }

    private static UsuarioResponseDto ParaDto(Usuario u) => new() { Id = u.Id, Nome = u.Nome, Email = u.Email };

    public IEnumerable<UsuarioResponseDto> Listar() =>
        _repository.Listar().Select(ParaDto).ToList();

    public async Task<UsuarioResponseDto?> ObterPorIdAsync(Guid id)
    {
        var usuario = await _repository.ObterPorIdAsync(id);
        return usuario == null ? null : ParaDto(usuario);
    }

    public UsuarioResponseDto Criar(UsuarioCreateDto dto)
    {
        var email = dto.Email.Trim();
        if (_repository.EmailEmUso(email))
            throw new InvalidOperationException("Já existe um usuário cadastrado com este e-mail.");

        var usuario = new Usuario
        {
            Id = Guid.NewGuid(),
            Nome = dto.Nome.Trim(),
            Email = email,
            Senha = SenhaHasher.Gerar(dto.Senha)
        };

        _repository.Add(usuario);
        return ParaDto(usuario);
    }

    public UsuarioResponseDto? Atualizar(UsuarioUpdateDto dto)
    {
        var usuario = _repository.ObterPorId(dto.Id);
        if (usuario == null) return null;

        usuario.Nome = dto.Nome.Trim();
        usuario.Email = dto.Email.Trim();

        _repository.Update(usuario);
        return ParaDto(usuario);
    }

    public bool Remover(Guid id)
    {
        if (_repository.ObterPorId(id) == null) return false;

        _repository.RemoveSoft(id);
        return true;
    }

    public async Task<UsuarioResponseDto?> AutenticarAsync(UsuarioLoginDto dto)
    {
        var usuario = await _repository.ObterPorEmailAsync(dto.Email.Trim());
        if (usuario == null) return null;

        if (SenhaHasher.EstaComHash(usuario.Senha))
            return SenhaHasher.Verificar(dto.Senha, usuario.Senha) ? ParaDto(usuario) : null;

        // Usuários criados antes do BCrypt têm a senha em texto puro:
        // confere uma última vez e já grava o hash no lugar.
        if (usuario.Senha != dto.Senha) return null;

        usuario.Senha = SenhaHasher.Gerar(dto.Senha);
        await _repository.UpdateAsync(usuario);
        return ParaDto(usuario);
    }
}
