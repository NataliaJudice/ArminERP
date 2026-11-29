using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

/// <summary>Conta a pagar (Tipo = P) ou a receber (Tipo = R).</summary>
[Table("TituloFinanceiro")]
public class TituloFinanceiro
{
    public int Id { get; set; }

    [Required]
    [StringLength(1)]
    public string Tipo { get; set; } = TipoTitulo.Receber;

    [Range(1, int.MaxValue, ErrorMessage = "Selecione a pessoa.")]
    [Display(Name = "Cliente/Fornecedor")]
    public int PessoaId { get; set; }

    [ValidateNever]
    public Pessoa? Pessoa { get; set; }

    public int? MovimentoId { get; set; }

    [ValidateNever]
    public Movimento? Movimento { get; set; }

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(200)]
    [Display(Name = "Descrição")]
    public string Descricao { get; set; } = string.Empty;

    [Display(Name = "Parcela")]
    public int NumeroParcela { get; set; } = 1;

    public int TotalParcelas { get; set; } = 1;

    [Column(TypeName = "date")]
    [Display(Name = "Emissão")]
    public DateTime DataEmissao { get; set; } = DateTime.Today;

    [Column(TypeName = "date")]
    [Display(Name = "Vencimento")]
    public DateTime DataVencimento { get; set; } = DateTime.Today.AddDays(30);

    [Column(TypeName = "decimal(18,2)")]
    [Range(0.01, 9999999999, ErrorMessage = "Informe um valor maior que zero.")]
    public decimal Valor { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Valor pago")]
    public decimal? ValorPago { get; set; }

    [Column(TypeName = "date")]
    [Display(Name = "Pagamento")]
    public DateTime? DataPagamento { get; set; }

    [StringLength(30)]
    [Display(Name = "Forma de pagamento")]
    public string? FormaPagamento { get; set; }

    [StringLength(1)]
    public string Status { get; set; } = StatusTitulo.Aberto;

    [StringLength(500)]
    [Display(Name = "Observação")]
    public string? Observacao { get; set; }

    [NotMapped]
    public bool Vencido => Status == StatusTitulo.Aberto && DataVencimento.Date < DateTime.Today;

    [NotMapped]
    public string ParcelaDescricao => $"{NumeroParcela}/{TotalParcelas}";
}
