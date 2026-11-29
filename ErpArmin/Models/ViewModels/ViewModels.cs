using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ErpArmin.Models.ViewModels;

public class DashboardViewModel
{
    public int TotalProdutos { get; set; }
    public int TotalClientes { get; set; }
    public int TotalFornecedores { get; set; }
    public int MovimentosAbertos { get; set; }
    public decimal ReceberEmAberto { get; set; }
    public decimal PagarEmAberto { get; set; }
    public int ContasVencidas { get; set; }
    public decimal ValorVencido { get; set; }
    public int ReceberEmAbertoQtd { get; set; }
    public int PagarEmAbertoQtd { get; set; }

    /// <summary>Gráfico de linha: totais finalizados por mês (últimos 6 meses).</summary>
    public List<string> Meses { get; set; } = new();
    public List<decimal> SaidasPorMes { get; set; } = new();
    public List<decimal> EntradasPorMes { get; set; } = new();
    public List<Produto> AbaixoDoMinimo { get; set; } = new();
    public List<Movimento> UltimosMovimentos { get; set; } = new();
}

public class AdicionarItemViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecione o produto.")]
    [Display(Name = "Produto")]
    public int ProdutoId { get; set; }

    [Range(0.001, 999999999, ErrorMessage = "Quantidade inválida.")]
    public decimal Quantidade { get; set; } = 1;

    /// <summary>Se vazio, usa o preço de venda (saída) ou de custo (entrada).</summary>
    [Range(0, 9999999999)]
    [Display(Name = "Preço unitário")]
    public decimal? ValorUnitario { get; set; }

    [Range(0, 9999999999)]
    [Display(Name = "Desconto")]
    public decimal ValorDesconto { get; set; }
}

/// <summary>Dados do botão "Pagamento" das telas de entrada/saída.</summary>
public class PagamentoViewModel
{
    [Range(0, 9999999999)] public decimal ValorDesconto { get; set; }
    [Range(0, 9999999999)] public decimal ValorJuros { get; set; }
    [Range(0, 9999999999)] public decimal ValorFrete { get; set; }

    [Display(Name = "Forma de pagamento")]
    public string? FormaPagamento { get; set; }

    [Range(1, 48, ErrorMessage = "De 1 a 48 parcelas.")]
    public int QuantidadeParcelas { get; set; } = 1;

    [Display(Name = "1º vencimento")]
    public DateTime? PrimeiroVencimento { get; set; }
}

public class MovimentoDetalhesViewModel
{
    public Movimento Movimento { get; set; } = null!;
    public AdicionarItemViewModel NovoItem { get; set; } = new();
    public PagamentoViewModel Pagamento { get; set; } = new();
    public List<Produto> Produtos { get; set; } = new();
}

public class ProdutoDetalhesViewModel
{
    public Produto Produto { get; set; } = null!;
    public List<ProdutoMovimento> UltimasVendas { get; set; } = new();
    public List<ProdutoMovimento> UltimasCompras { get; set; } = new();
}

public class PessoaDetalhesViewModel
{
    public Pessoa Pessoa { get; set; } = null!;
    public List<Movimento> UltimasCompras { get; set; } = new();
    public List<TituloFinanceiro> TitulosEmAberto { get; set; } = new();
}

public class FinanceiroFiltroViewModel
{
    public string Tipo { get; set; } = TipoTitulo.Receber;
    public int? PessoaId { get; set; }
    public DateTime? VencimentoDe { get; set; }
    public DateTime? VencimentoAte { get; set; }
    public string? Status { get; set; } = StatusTitulo.Aberto;

    public List<TituloFinanceiro> Titulos { get; set; } = new();
    public SelectList? Pessoas { get; set; }

    public decimal TotalAberto => Titulos.Where(t => t.Status == StatusTitulo.Aberto).Sum(t => t.Valor);
    public decimal TotalVencido => Titulos.Where(t => t.Vencido).Sum(t => t.Valor);
}

public class BaixaViewModel
{
    public List<int> Ids { get; set; } = new();
    public string Tipo { get; set; } = TipoTitulo.Receber;
    public DateTime DataPagamento { get; set; } = DateTime.Today;
    public string? FormaPagamento { get; set; }
}
