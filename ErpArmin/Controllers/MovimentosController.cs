using ErpArmin.Data;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using ErpArmin.Observers;
using ErpArmin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

/// <summary>Entradas e saídas. Toda regra fica no MovimentoService.</summary>
public class MovimentosController : BaseController
{
    private readonly MovimentoService _service;
    private readonly ErpContext _db;
    private readonly AvisosDaRequisicao _avisos;

    public MovimentosController(MovimentoService service, ErpContext db, AvisosDaRequisicao avisos)
    {
        _service = service;
        _db = db;
        _avisos = avisos;
    }

    /// <param name="natureza">E = entradas, S = saídas, vazio = todas.</param>
    public async Task<IActionResult> Index(string? natureza, string? status)
    {
        ViewBag.Natureza = natureza;
        ViewBag.Status = status;
        return View(await _service.ListarAsync(natureza, status));
    }

    public async Task<IActionResult> Create(string natureza = Natureza.Saida)
    {
        await CarregarListasAsync(natureza);
        return View(new Movimento());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Descricao,DataMovimento,PessoaId,TipoMovimentacaoId,Observacao")] Movimento movimento, string natureza)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await _service.CriarAsync(movimento);
                Sucesso("Movimento criado. Agora lance os produtos.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (RegraNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await CarregarListasAsync(natureza);
        return View(movimento);
    }

    public async Task<IActionResult> Details(int id)
    {
        var movimento = await _service.ObterAsync(id);
        if (movimento is null) return NotFound();

        var vm = new MovimentoDetalhesViewModel
        {
            Movimento = movimento,
            Pagamento = new PagamentoViewModel
            {
                ValorDesconto = movimento.ValorDesconto,
                ValorJuros = movimento.ValorJuros,
                ValorFrete = movimento.ValorFrete,
                FormaPagamento = movimento.FormaPagamento,
                QuantidadeParcelas = movimento.QuantidadeParcelas,
                PrimeiroVencimento = movimento.PrimeiroVencimento ?? DateTime.Today
            },
            Produtos = movimento.EstaAberto
                ? await _db.Produtos.Where(p => p.Ativo).OrderBy(p => p.Nome).ToListAsync()
                : new List<Produto>()
        };
        return View(vm);
    }

    public async Task<IActionResult> Edit(int id)
    {
        // usa a mesma view do Create
        var movimento = await _service.ObterAsync(id);
        if (movimento is null) return NotFound();
        if (!movimento.EstaAberto)
        {
            Erro("Só movimentos em aberto podem ser editados.");
            return RedirectToAction(nameof(Details), new { id });
        }
        await CarregarListasAsync(movimento.TipoMovimentacao!.Natureza);
        return View("Create", movimento);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Descricao,DataMovimento,PessoaId,TipoMovimentacaoId,Observacao")] Movimento dados, string natureza)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _service.AtualizarAsync(id, dados);
                Sucesso("Movimento atualizado.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (RegraNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        dados.Id = id;
        await CarregarListasAsync(natureza);
        return View("Create", dados);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, string? natureza)
    {
        try
        {
            await _service.ExcluirAsync(id);
            Sucesso($"Movimento {id} excluído.");
            return RedirectToAction(nameof(Index), new { natureza });
        }
        catch (RegraNegocioException ex)
        {
            Erro(ex.Message);
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> AdicionarItem(int id, [Bind(Prefix = "NovoItem")] AdicionarItemViewModel item) =>
        Executar(id, () => _service.AdicionarItemAsync(id, item), "Produto lançado.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> RemoverItem(int id, int itemId) =>
        Executar(id, () => _service.RemoverItemAsync(id, itemId), "Produto removido.");

    /// <summary>Botão "Pagamento": confirma as condições e finaliza (dispara os observers).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Finalizar(int id, [Bind(Prefix = "Pagamento")] PagamentoViewModel pagamento) =>
        Executar(id, () => _service.FinalizarAsync(id, pagamento), "Movimento finalizado.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Cancelar(int id) =>
        Executar(id, () => _service.CancelarAsync(id), "Movimento cancelado.");

    private async Task<IActionResult> Executar(int id, Func<Task> acao, string mensagemSucesso)
    {
        try
        {
            await acao();
            Sucesso(mensagemSucesso);
            MostrarAvisos(_avisos);
        }
        catch (RegraNegocioException ex)
        {
            Erro(ex.Message);
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task CarregarListasAsync(string natureza)
    {
        ViewBag.Natureza = natureza;
        ViewBag.Tipos = new SelectList(
            await _db.TiposMovimentacao.Where(t => t.Ativo && t.Natureza == natureza).OrderBy(t => t.Descricao).ToListAsync(),
            "Id", "Descricao");

        // saída: clientes primeiro; entrada: fornecedores primeiro (devoluções usam o outro papel)
        var pessoas = await _db.Pessoas.Where(p => p.Ativo).ToListAsync();
        var ordenadas = natureza == Natureza.Saida
            ? pessoas.OrderByDescending(p => p.EhCliente).ThenBy(p => p.Nome)
            : pessoas.OrderByDescending(p => p.EhFornecedor).ThenBy(p => p.Nome);
        ViewBag.Pessoas = new SelectList(ordenadas.Select(p => new { p.Id, Texto = $"{p.Nome} ({p.Papeis})" }), "Id", "Texto");
    }
}
