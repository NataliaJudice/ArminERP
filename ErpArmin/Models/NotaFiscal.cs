using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ErpArmin.Models;

[Table("NotaFiscal")]
public class NotaFiscal
{
    public int Id { get; set; }

    [Display(Name = "Movimento")]
    public int MovimentoId { get; set; }

    // [ForeignKey] deixa claro para o EF que NotaFiscal é o lado dependente do 1:1
    [ForeignKey(nameof(MovimentoId))]
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public Movimento? Movimento { get; set; }

    [Display(Name = "Número")]
    public int Numero { get; set; }

    [Display(Name = "Série")]
    public short Serie { get; set; } = 1;

    [StringLength(2)]
    public string Modelo { get; set; } = "55";

    [StringLength(60)]
    [Display(Name = "Chave de acesso")]
    public string? ChaveAcesso { get; set; }

    [Display(Name = "Emissão")]
    public DateTime DataEmissao { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(18,2)")]
    [Range(0, 9999999999, ErrorMessage = "Valor inválido.")]
    [Display(Name = "Valor total")]
    public decimal ValorTotal { get; set; }

    [StringLength(1)]
    [Display(Name = "Situação")]
    public string Situacao { get; set; } = SituacaoNota.Emitida;

    public string? XmlNota { get; set; }
}
