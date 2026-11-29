using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

[Table("Movimento")]
public class Movimento
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200)]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = string.Empty;

    [Display(Name = "Data")]
    public DateTime DataMovimento { get; set; } = DateTime.Now;

    [Range(1, int.MaxValue, ErrorMessage = "Selecione a pessoa.")]
    [Display(Name = "Cliente/Fornecedor")]
    public int PessoaId { get; set; }

    [ValidateNever]
    public Pessoa? Pessoa { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecione o tipo.")]
    [Display(Name = "Tipo")]
    public int TipoMovimentacaoId { get; set; }

    [ValidateNever]
    public TipoMovimentacao? TipoMovimentacao { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Valor dos produtos")]
    public decimal ValorBruto { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Desconto")]
    public decimal ValorDesconto { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Juros")]
    public decimal ValorJuros { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Frete")]
    public decimal ValorFrete { get; set; }

    /// <summary>Coluna calculada no SQL Server. O EF lê o valor depois de salvar.</summary>
    [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Valor total")]
    public decimal ValorTotal { get; set; }

    [StringLength(30)]
    [Display(Name = "Forma de pagamento")]
    public string? FormaPagamento { get; set; }

    [Range(1, 48)]
    [Display(Name = "Parcelas")]
    public int QuantidadeParcelas { get; set; } = 1;

    [Column(TypeName = "date")]
    [Display(Name = "1º vencimento")]
    public DateTime? PrimeiroVencimento { get; set; }

    [StringLength(1)]
    public string Status { get; set; } = StatusMovimento.Aberto;

    [StringLength(500)]
    [Display(Name = "Observação")]
    public string? Observacao { get; set; }

    public DateTime DataCadastro { get; set; } = DateTime.Now;

    [ValidateNever]
    public ICollection<ProdutoMovimento> Itens { get; set; } = new List<ProdutoMovimento>();

    [ValidateNever]
    public NotaFiscal? NotaFiscal { get; set; }

    [ValidateNever]
    public ICollection<TituloFinanceiro> Titulos { get; set; } = new List<TituloFinanceiro>();

    /// <summary>Mesmo cálculo da coluna ValorTotal, mas feito em memória (antes de salvar).</summary>
    public decimal CalcularTotal() => ValorBruto - ValorDesconto + ValorJuros + ValorFrete;

    [NotMapped]
    public bool EstaAberto => Status == StatusMovimento.Aberto;
}
