using System.ComponentModel.DataAnnotations.Schema;

namespace ErpArmin.Models;

/// <summary>Item do movimento: tabela da relação N:N entre Produto e Movimento.</summary>
[Table("ProdutoMovimento")]
public class ProdutoMovimento
{
    public int Id { get; set; }

    public int MovimentoId { get; set; }
    public Movimento? Movimento { get; set; }

    public int ProdutoId { get; set; }
    public Produto? Produto { get; set; }

    [Column(TypeName = "decimal(18,3)")]
    public decimal Quantidade { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ValorUnitario { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal ValorDesconto { get; set; }

    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [Column(TypeName = "decimal(18,2)")]
    public decimal ValorTotal { get; set; }

    public decimal CalcularTotal() =>
        Math.Round(Quantidade * ValorUnitario - ValorDesconto, 2, MidpointRounding.AwayFromZero);
}
