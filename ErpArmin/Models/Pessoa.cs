using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ErpArmin.Models;

[Table("Pessoa")]
public class Pessoa
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(150)]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [StringLength(1)]
    [Display(Name = "Tipo")]
    public string TipoPessoa { get; set; } = "J";

    [Required(ErrorMessage = "Informe o CPF ou CNPJ.")]
    [StringLength(18)]
    [Display(Name = "CPF/CNPJ")]
    public string CpfCnpj { get; set; } = string.Empty;

    [Display(Name = "Cliente")]
    public bool EhCliente { get; set; } = true;

    [Display(Name = "Fornecedor")]
    public bool EhFornecedor { get; set; }

    [EmailAddress(ErrorMessage = "E-mail inválido.")]
    [StringLength(150)]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [StringLength(20)]
    public string? Telefone { get; set; }

    [StringLength(150)]
    [Display(Name = "Endereço")]
    public string? Logradouro { get; set; }

    [StringLength(10)]
    [Display(Name = "Número")]
    public string? Numero { get; set; }

    [StringLength(80)]
    public string? Bairro { get; set; }

    [StringLength(80)]
    public string? Cidade { get; set; }

    [StringLength(2)]
    public string? UF { get; set; }

    [StringLength(9)]
    [Display(Name = "CEP")]
    public string? Cep { get; set; }

    public bool Ativo { get; set; } = true;

    [Display(Name = "Cadastrado em")]
    public DateTime DataCadastro { get; set; } = DateTime.Now;

    [ValidateNever]
    public ICollection<Movimento> Movimentos { get; set; } = new List<Movimento>();

    [NotMapped]
    public string Papeis => (EhCliente, EhFornecedor) switch
    {
        (true, true) => "Cliente e fornecedor",
        (true, false) => "Cliente",
        (false, true) => "Fornecedor",
        _ => "-"
    };
}
