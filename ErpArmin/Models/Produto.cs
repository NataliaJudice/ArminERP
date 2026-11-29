using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

[Table("Produto")]
public class Produto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o código.")]
    [StringLength(30)]
    [Display(Name = "Código (SKU)")]
    public string Codigo { get; set; } = string.Empty;

    [StringLength(14)]
    [Display(Name = "Código EAN")]
    public string? CodigoBarras { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(120)]
    public string Nome { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Descrição")]
    public string? Descricao { get; set; }

    [Display(Name = "Categoria")]
    public int? CategoriaId { get; set; }

    [ValidateNever]
    public Categoria? Categoria { get; set; }

    [Required]
    [StringLength(6)]
    [Display(Name = "Unidade de medida")]
    public string UnidadeMedida { get; set; } = "UN";

    [Column(TypeName = "decimal(18,3)")]
    [Range(0, 999999, ErrorMessage = "Peso inválido.")]
    [Display(Name = "Peso (kg)")]
    public decimal? Peso { get; set; }

    [StringLength(8)]
    [Display(Name = "NCM")]
    public string? Ncm { get; set; }

    [StringLength(300)]
    public string? FotoUrl { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 9999999999, ErrorMessage = "Preço inválido.")]
    [Display(Name = "Preço de custo")]
    public decimal PrecoCusto { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 9999999999, ErrorMessage = "Preço inválido.")]
    [Display(Name = "Preço de venda")]
    public decimal PrecoVenda { get; set; }

    /// <summary>Só muda por movimentos (EstoqueObserver). Não aparece no formulário.</summary>
    [Column(TypeName = "decimal(18,3)")]
    [Display(Name = "Estoque atual")]
    public decimal EstoqueAtual { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    [Range(0, 999999999, ErrorMessage = "Estoque mínimo inválido.")]
    [Display(Name = "Estoque mínimo")]
    public decimal EstoqueMinimo { get; set; }

    public bool Ativo { get; set; } = true;

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    [ValidateNever]
    public ICollection<ProdutoMovimento> Movimentacoes { get; set; } = new List<ProdutoMovimento>();

    [NotMapped]
    public decimal Lucro => PrecoVenda - PrecoCusto;

    /// <summary>Margem sobre o preço de venda, em %.</summary>
    [NotMapped]
    public decimal MargemPercentual => PrecoVenda == 0 ? 0 : Math.Round(Lucro / PrecoVenda * 100, 2);

    [NotMapped]
    public bool AbaixoDoMinimo => EstoqueAtual < EstoqueMinimo;
}
