using ErpArmin.Data;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using ErpArmin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

/// <summary>Contas a pagar (tipo P) e Recebíveis (tipo R).</summary>
public class FinanceiroController : BaseController
{
    private readonly FinanceiroService _service;
    private readonly ErpContext _db;

    public FinanceiroController(FinanceiroService service, ErpContext db)
    {
        _service = service;
        _db = db;
    }

    public async Task<IActionResult> Index(FinanceiroFiltroViewModel filtro)
    {
        if (filtro.Tipo is not (TipoTitulo.Pagar or TipoTitulo.Receber))
            filtro.Tipo = TipoTitulo.Receber;

        filtro.Titulos = await _service.ListarAsync(filtro);
        filtro.Pessoas = await PessoasAsync(filtro.Tipo, filtro.PessoaId);
        return View(filtro);
    }

    public async Task<IActionResult> Create(string tipo = TipoTitulo.Receber)
    {
        ViewBag.Pessoas = await PessoasAsync(tipo, null);
        return View(new TituloFinanceiro { Tipo = tipo });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Tipo,PessoaId,Descricao,DataEmissao,DataVencimento,Valor,FormaPagamento,Observacao")] TituloFinanceiro titulo)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _service.CriarAsync(titulo);
                Sucesso("Título lançado.");
                return RedirectToAction(nameof(Index), new { tipo = titulo.Tipo });
            }
            catch (RegraNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        ViewBag.Pessoas = await PessoasAsync(titulo.Tipo, titulo.PessoaId);
        return View(titulo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Baixar(BaixaViewModel baixa)
    {
        try
        {
            var total = await _service.BaixarAsync(baixa);
            Sucesso($"{total} título(s) baixado(s).");
        }
        catch (RegraNegocioException ex)
        {
            Erro(ex.Message);
        }
        return RedirectToAction(nameof(Index), new { tipo = baixa.Tipo });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Estornar(int id, string tipo) =>
        Executar(() => _service.EstornarAsync(id), "Pagamento estornado.", tipo);

    public async Task<IActionResult> Edit(int id)
    {
        var titulo = await _service.ObterAsync(id);
        if (titulo is null) return NotFound();
        if (titulo.MovimentoId.HasValue || titulo.Status != StatusTitulo.Aberto)
        {
            Erro("Só títulos lançados à mão e em aberto podem ser editados.");
            return RedirectToAction(nameof(Index), new { tipo = titulo.Tipo });
        }
        ViewBag.Pessoas = await PessoasAsync(titulo.Tipo, titulo.PessoaId);
        return View("Create", titulo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("Tipo,PessoaId,Descricao,DataEmissao,DataVencimento,Valor,FormaPagamento,Observacao")] TituloFinanceiro dados)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _service.AtualizarAsync(id, dados);
                Sucesso("Título atualizado.");
                return RedirectToAction(nameof(Index), new { tipo = dados.Tipo });
            }
            catch (RegraNegocioException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        dados.Id = id;
        ViewBag.Pessoas = await PessoasAsync(dados.Tipo, dados.PessoaId);
        return View("Create", dados);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Delete(int id, string tipo) =>
        Executar(() => _service.ExcluirAsync(id), "Título excluído.", tipo);

    private async Task<IActionResult> Executar(Func<Task> acao, string mensagem, string tipo)
    {
        try
        {
            await acao();
            Sucesso(mensagem);
        }
        catch (RegraNegocioException ex)
        {
            Erro(ex.Message);
        }
        return RedirectToAction(nameof(Index), new { tipo });
    }

    private async Task<SelectList> PessoasAsync(string tipo, int? selecionada)
    {
        var query = _db.Pessoas.Where(p => p.Ativo);
        query = tipo == TipoTitulo.Pagar ? query.Where(p => p.EhFornecedor) : query.Where(p => p.EhCliente);
        return new SelectList(await query.OrderBy(p => p.Nome).ToListAsync(), "Id", "Nome", selecionada);
    }
}
