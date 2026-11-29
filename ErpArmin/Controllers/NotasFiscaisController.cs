using ErpArmin.Data;
using ErpArmin.Helpers;
using ErpArmin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

/// <summary>
/// Cadastro manual da nota fiscal de um movimento (1 movimento = 1 nota).
/// A emissão automática de NF-e/NFC-e fica para uma próxima etapa.
/// </summary>
public class NotasFiscaisController : BaseController
{
    private readonly ErpContext _db;

    public NotasFiscaisController(ErpContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index() =>
        View(await _db.NotasFiscais
            .Include(n => n.Movimento).ThenInclude(m => m!.Pessoa)
            .OrderByDescending(n => n.DataEmissao).Take(300).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var nota = await _db.NotasFiscais
            .Include(n => n.Movimento).ThenInclude(m => m!.Pessoa)
            .Include(n => n.Movimento).ThenInclude(m => m!.Itens).ThenInclude(i => i.Produto)
            .FirstOrDefaultAsync(n => n.Id == id);
        return nota is null ? NotFound() : View(nota);
    }

    public async Task<IActionResult> Create(int? movimentoId)
    {
        var nota = new NotaFiscal();
        if (movimentoId.HasValue)
        {
            var movimento = await _db.Movimentos.FindAsync(movimentoId.Value);
            if (movimento is not null)
            {
                nota.MovimentoId = movimento.Id;
                nota.ValorTotal = movimento.ValorTotal;
            }
        }
        await CarregarMovimentosAsync(nota.MovimentoId);
        return View("Form", nota);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("MovimentoId,Numero,Serie,Modelo,ChaveAcesso,DataEmissao,ValorTotal,Situacao")] NotaFiscal nota)
    {
        Normalizar(nota);
        await ValidarAsync(nota);
        if (!ModelState.IsValid)
        {
            await CarregarMovimentosAsync(nota.MovimentoId);
            return View("Form", nota);
        }

        _db.NotasFiscais.Add(nota);
        await _db.SaveChangesAsync();
        Sucesso($"Nota fiscal nº {nota.Numero} registrada.");
        return RedirectToAction(nameof(Details), new { id = nota.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var nota = await _db.NotasFiscais.FindAsync(id);
        if (nota is null) return NotFound();
        await CarregarMovimentosAsync(nota.MovimentoId);
        return View("Form", nota);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("MovimentoId,Numero,Serie,Modelo,ChaveAcesso,DataEmissao,ValorTotal,Situacao")] NotaFiscal dados)
    {
        var nota = await _db.NotasFiscais.FindAsync(id);
        if (nota is null) return NotFound();

        dados.Id = id;
        Normalizar(dados);
        await ValidarAsync(dados);
        if (!ModelState.IsValid)
        {
            await CarregarMovimentosAsync(dados.MovimentoId);
            return View("Form", dados);
        }

        nota.MovimentoId = dados.MovimentoId;
        nota.Numero = dados.Numero;
        nota.Serie = dados.Serie;
        nota.Modelo = dados.Modelo;
        nota.ChaveAcesso = dados.ChaveAcesso;
        nota.DataEmissao = dados.DataEmissao;
        nota.ValorTotal = dados.ValorTotal;
        nota.Situacao = dados.Situacao;
        await _db.SaveChangesAsync();

        Sucesso("Nota fiscal atualizada.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var nota = await _db.NotasFiscais.FindAsync(id);
        if (nota is null) return NotFound();
        _db.NotasFiscais.Remove(nota);
        await _db.SaveChangesAsync();
        Sucesso($"Nota fiscal nº {nota.Numero} excluída.");
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Movimentos finalizados que ainda não têm nota (mais o da própria nota, na edição).</summary>
    private async Task CarregarMovimentosAsync(int movimentoAtual)
    {
        var movimentos = await _db.Movimentos
            .Include(m => m.Pessoa)
            .Where(m => m.Id == movimentoAtual
                        || (m.Status == StatusMovimento.Finalizado && m.NotaFiscal == null))
            .OrderByDescending(m => m.DataMovimento)
            .Take(300)
            .ToListAsync();

        ViewBag.Movimentos = new SelectList(
            movimentos.Select(m => new { m.Id, Texto = $"#{m.Id} - {m.Descricao} - {m.Pessoa?.Nome} - {m.ValorTotal.ToMoeda()}" }),
            "Id", "Texto", movimentoAtual);
    }

    private static void Normalizar(NotaFiscal n)
    {
        n.ChaveAcesso = string.IsNullOrWhiteSpace(n.ChaveAcesso) ? null : Formatos.SoDigitos(n.ChaveAcesso);
    }

    private async Task ValidarAsync(NotaFiscal n)
    {
        if (n.Numero <= 0)
            ModelState.AddModelError(nameof(NotaFiscal.Numero), "Informe o número.");
        if (n.Modelo is not ("55" or "65"))
            ModelState.AddModelError(nameof(NotaFiscal.Modelo), "Modelo deve ser 55 (NF-e) ou 65 (NFC-e).");
        if (n.Situacao is not (SituacaoNota.Emitida or SituacaoNota.Cancelada))
            ModelState.AddModelError(nameof(NotaFiscal.Situacao), "Situação inválida.");
        if (n.ChaveAcesso is { Length: not 44 })
            ModelState.AddModelError(nameof(NotaFiscal.ChaveAcesso), "A chave de acesso tem 44 dígitos.");
        if (!await _db.Movimentos.AnyAsync(m => m.Id == n.MovimentoId))
            ModelState.AddModelError(nameof(NotaFiscal.MovimentoId), "Selecione o movimento.");
        if (await _db.NotasFiscais.AnyAsync(x => x.MovimentoId == n.MovimentoId && x.Id != n.Id))
            ModelState.AddModelError(nameof(NotaFiscal.MovimentoId), "Este movimento já tem nota fiscal.");
        if (await _db.NotasFiscais.AnyAsync(x => x.Numero == n.Numero && x.Serie == n.Serie && x.Modelo == n.Modelo && x.Id != n.Id))
            ModelState.AddModelError(nameof(NotaFiscal.Numero), "Já existe nota com este número, série e modelo.");
        if (n.ChaveAcesso is not null && await _db.NotasFiscais.AnyAsync(x => x.ChaveAcesso == n.ChaveAcesso && x.Id != n.Id))
            ModelState.AddModelError(nameof(NotaFiscal.ChaveAcesso), "Já existe nota com esta chave.");
    }
}
