using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

[Table("Categoria")]
public class Categoria
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(80)]
    public string Nome { get; set; } = string.Empty;

    public bool Ativo { get; set; } = true;

    [ValidateNever]
    public ICollection<Produto> Produtos { get; set; } = new List<Produto>();
}
