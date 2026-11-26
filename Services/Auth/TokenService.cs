using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using MinhaApi.DTOs.Usuario;

namespace MinhaApi.Services.Auth;

public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationHours { get; set; } = 8;
    public string[] AdminEmails { get; set; } = Array.Empty<string>();
}

public interface ITokenService
{
    string GerarToken(UsuarioResponseDto usuario);
}

public class TokenService : ITokenService
{
    private readonly JwtOptions _options;

    public TokenService(JwtOptions options)
    {
        _options = options;
    }

    public string GerarToken(UsuarioResponseDto usuario)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new("name", usuario.Nome),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (_options.AdminEmails.Contains(usuario.Email, StringComparer.OrdinalIgnoreCase))
            claims.Add(new Claim("role", "admin"));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(_options.ExpirationHours),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class ClaimsPrincipalExtensions
{
    /// <summary>Id do usuário autenticado (claim "sub" do JWT).</summary>
    public static Guid? ObterUsuarioId(this ClaimsPrincipal user)
    {
        var sub = user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    /// <summary>Usuário com perfil "admin" (e-mail listado em ADMIN_EMAILS).</summary>
    public static bool EhAdmin(this ClaimsPrincipal user) => user.IsInRole("admin");
}
