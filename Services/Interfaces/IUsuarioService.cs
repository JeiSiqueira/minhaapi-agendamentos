using MinhaApi.DTOs.Usuario;

namespace MinhaApi.Services.Interfaces;

public interface IUsuarioService
{
    IEnumerable<UsuarioResponseDto> Listar();
    Task<UsuarioResponseDto?> ObterPorIdAsync(Guid id);

    /// <exception cref="InvalidOperationException">O e-mail já está cadastrado.</exception>
    UsuarioResponseDto Criar(UsuarioCreateDto dto);

    UsuarioResponseDto? Atualizar(UsuarioUpdateDto dto);
    bool Remover(Guid id);

    /// <summary>Retorna o usuário quando e-mail e senha conferem; caso contrário, null.</summary>
    Task<UsuarioResponseDto?> AutenticarAsync(UsuarioLoginDto dto);
}
