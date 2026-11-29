using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

[Table("TipoMovimentacao")]
public class TipoMovimentacao
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(60)]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = string.Empty;

    [Required]
    [StringLength(1)]
    public string Natureza { get; set; } = Models.Natureza.Saida;

    [Display(Name = "Gera financeiro")]
    public bool GeraFinanceiro { get; set; } = true;

    public bool Ativo { get; set; } = true;

    [ValidateNever]
    public ICollection<Movimento> Movimentos { get; set; } = new List<Movimento>();

    [NotMapped]
    public bool EhEntrada => Natureza == Models.Natureza.Entrada;
}
