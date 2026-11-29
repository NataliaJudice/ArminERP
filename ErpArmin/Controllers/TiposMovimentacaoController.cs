using ErpArmin.Data;
using ErpArmin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

public class TiposMovimentacaoController : BaseController
{
    private readonly ErpContext _db;

    public TiposMovimentacaoController(ErpContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index() =>
        View(await _db.TiposMovimentacao.OrderBy(t => t.Natureza).ThenBy(t => t.Descricao).ToListAsync());

    public IActionResult Create() => View("Form", new TipoMovimentacao());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TipoMovimentacao tipo)
    {
        await ValidarAsync(tipo);
        if (!ModelState.IsValid) return View("Form", tipo);

        tipo.Id = 0;
        _db.TiposMovimentacao.Add(tipo);
        await _db.SaveChangesAsync();
        Sucesso("Tipo de movimentação criado.");
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var tipo = await _db.TiposMovimentacao.FindAsync(id);
        return tipo is null ? NotFound() : View("Form", tipo);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TipoMovimentacao dados)
    {
        var tipo = await _db.TiposMovimentacao.FindAsync(id);
        if (tipo is null) return NotFound();

        dados.Id = id;
        await ValidarAsync(dados);
        if (!ModelState.IsValid) return View("Form", dados);

        if (tipo.Natureza != dados.Natureza && await _db.Movimentos.AnyAsync(m => m.TipoMovimentacaoId == id))
        {
            ModelState.AddModelError(nameof(TipoMovimentacao.Natureza), "Já existem movimentos com este tipo: a natureza não pode mudar.");
            return View("Form", dados);
        }

        tipo.Descricao = dados.Descricao;
        tipo.Natureza = dados.Natureza;
        tipo.GeraFinanceiro = dados.GeraFinanceiro;
        tipo.Ativo = dados.Ativo;
        await _db.SaveChangesAsync();

        Sucesso("Tipo de movimentação atualizado.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var tipo = await _db.TiposMovimentacao.FindAsync(id);
        if (tipo is null) return NotFound();

        if (await _db.Movimentos.AnyAsync(m => m.TipoMovimentacaoId == id))
        {
            tipo.Ativo = false;
            Sucesso($"{tipo.Descricao} já foi usado em movimentos, então foi inativado em vez de excluído.");
        }
        else
        {
            _db.TiposMovimentacao.Remove(tipo);
            Sucesso($"{tipo.Descricao} excluído.");
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidarAsync(TipoMovimentacao t)
    {
        if (t.Natureza is not (Natureza.Entrada or Natureza.Saida))
            ModelState.AddModelError(nameof(TipoMovimentacao.Natureza), "Escolha entrada ou saída.");
        if (await _db.TiposMovimentacao.AnyAsync(x => x.Descricao == t.Descricao && x.Id != t.Id))
            ModelState.AddModelError(nameof(TipoMovimentacao.Descricao), "Já existe um tipo com esta descrição.");
    }
}
