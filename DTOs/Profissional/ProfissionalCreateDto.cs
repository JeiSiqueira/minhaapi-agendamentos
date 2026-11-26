using System.ComponentModel.DataAnnotations;

namespace MinhaApi.DTOs.Profissional;

public class ProfissionalCreateDto
{
    [Required(ErrorMessage = "Nome é obrigatório.")]
    [StringLength(255, MinimumLength = 1)]
    public string Nome { get; set; } = string.Empty;
}
