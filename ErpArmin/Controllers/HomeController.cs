using ErpArmin.Data;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

public class HomeController : BaseController
{
    private readonly ErpContext _db;

    public HomeController(ErpContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var hoje = DateTime.Today;
        var abertos = await _db.TitulosFinanceiros
            .Where(t => t.Status == StatusTitulo.Aberto)
            .Select(t => new { t.Tipo, t.Valor, t.DataVencimento })
            .ToListAsync();

        var vm = new DashboardViewModel
        {
            TotalProdutos = await _db.Produtos.CountAsync(p => p.Ativo),
            TotalClientes = await _db.Pessoas.CountAsync(p => p.Ativo && p.EhCliente),
            TotalFornecedores = await _db.Pessoas.CountAsync(p => p.Ativo && p.EhFornecedor),
            MovimentosAbertos = await _db.Movimentos.CountAsync(m => m.Status == StatusMovimento.Aberto),
            ReceberEmAberto = abertos.Where(t => t.Tipo == TipoTitulo.Receber).Sum(t => t.Valor),
            ReceberEmAbertoQtd = abertos.Count(t => t.Tipo == TipoTitulo.Receber),
            PagarEmAberto = abertos.Where(t => t.Tipo == TipoTitulo.Pagar).Sum(t => t.Valor),
            PagarEmAbertoQtd = abertos.Count(t => t.Tipo == TipoTitulo.Pagar),
            ContasVencidas = abertos.Count(t => t.DataVencimento < hoje),
            ValorVencido = abertos.Where(t => t.DataVencimento < hoje).Sum(t => t.Valor),
            AbaixoDoMinimo = await _db.Produtos
                .Where(p => p.Ativo && p.EstoqueAtual < p.EstoqueMinimo)
                .OrderBy(p => p.Nome).Take(10).ToListAsync(),
            UltimosMovimentos = await _db.Movimentos
                .Include(m => m.Pessoa).Include(m => m.TipoMovimentacao)
                .OrderByDescending(m => m.DataMovimento).Take(8).ToListAsync()
        };
        await PreencherGraficoAsync(vm, hoje);
        return View(vm);
    }

    /// <summary>Soma dos movimentos finalizados por mês e natureza, nos últimos 6 meses.</summary>
    private async Task PreencherGraficoAsync(DashboardViewModel vm, DateTime hoje)
    {
        var inicio = new DateTime(hoje.Year, hoje.Month, 1).AddMonths(-5);
        var movimentos = await _db.Movimentos
            .Where(m => m.Status == StatusMovimento.Finalizado && m.DataMovimento >= inicio)
            .Select(m => new { m.DataMovimento, m.ValorTotal, m.TipoMovimentacao!.Natureza })
            .ToListAsync();

        var ptBr = new System.Globalization.CultureInfo("pt-BR");
        for (var i = 0; i < 6; i++)
        {
            var mes = inicio.AddMonths(i);
            var doMes = movimentos.Where(m => m.DataMovimento.Year == mes.Year && m.DataMovimento.Month == mes.Month).ToList();
            vm.Meses.Add(ptBr.TextInfo.ToTitleCase(mes.ToString("MMM/yy", ptBr).Replace(".", "")));
            vm.SaidasPorMes.Add(doMes.Where(m => m.Natureza == Natureza.Saida).Sum(m => m.ValorTotal));
            vm.EntradasPorMes.Add(doMes.Where(m => m.Natureza == Natureza.Entrada).Sum(m => m.ValorTotal));
        }
    }

    public IActionResult Error() => View();
}
