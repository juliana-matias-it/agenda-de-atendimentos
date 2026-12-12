using System.ComponentModel.DataAnnotations;

namespace Agenda.Api.DTOs.Servicos;

public class ServicoRequest : IValidatableObject
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(
        100,
        MinimumLength = 2,
        ErrorMessage = "O nome deve conter entre 2 e 100 caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "A duração é obrigatória.")]
    public int? DuracaoMinutos { get; set; }

    [Required(ErrorMessage = "O preço é obrigatório.")]
    public decimal? Preco { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        var nomeSemEspacos = Nome?.Trim();

        if (!string.IsNullOrWhiteSpace(nomeSemEspacos)
            && nomeSemEspacos.Length < 2)
        {
            yield return new ValidationResult(
                "O nome deve conter entre 2 e 100 caracteres.",
                new[] { nameof(Nome) });
        }

        if (DuracaoMinutos.HasValue
            && (DuracaoMinutos.Value < 5
                || DuracaoMinutos.Value % 5 != 0))
        {
            yield return new ValidationResult(
                "A duração deve ser de pelo menos 5 minutos e múltipla de 5.",
                new[] { nameof(DuracaoMinutos) });
        }

        if (Preco.HasValue && Preco.Value < 0)
        {
            yield return new ValidationResult(
                "O preço deve ser maior ou igual a zero.",
                new[] { nameof(Preco) });
        }
    }
}