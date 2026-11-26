using System.ComponentModel.DataAnnotations;

namespace MinhaApi.DTOs.Servico;

public class ServicoCreateDto
{
    [Required(ErrorMessage = "Nome é obrigatório.")]
    [StringLength(255, MinimumLength = 1)]
    public string Nome { get; set; } = string.Empty;

    [Range(0.01, 100_000, ErrorMessage = "O preço deve ser maior que zero.")]
    public decimal Preco { get; set; }

    [Range(1, 1440, ErrorMessage = "A duração deve ficar entre 1 e 1440 minutos.")]
    public int DuracaoMinutos { get; set; }
}
