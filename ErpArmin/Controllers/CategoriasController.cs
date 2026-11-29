using ErpArmin.Data;
using ErpArmin.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

public class CategoriasController : BaseController
{
    private readonly ErpContext _db;

    public CategoriasController(ErpContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Contagem = await _db.Produtos.Where(p => p.CategoriaId != null)
            .GroupBy(p => p.CategoriaId!.Value).Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);
        return View(await _db.Categorias.OrderBy(c => c.Nome).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string nome)
    {
        nome = (nome ?? string.Empty).Trim();
        if (nome.Length is 0 or > 80)
            Erro("Informe um nome de até 80 caracteres.");
        else if (await _db.Categorias.AnyAsync(c => c.Nome == nome))
            Erro("Já existe uma categoria com este nome.");
        else
        {
            _db.Categorias.Add(new Categoria { Nome = nome });
            await _db.SaveChangesAsync();
            Sucesso($"Categoria {nome} criada.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string nome)
    {
        var categoria = await _db.Categorias.FindAsync(id);
        if (categoria is null) return NotFound();

        nome = (nome ?? string.Empty).Trim();
        if (nome.Length is 0 or > 80)
            Erro("Informe um nome de até 80 caracteres.");
        else if (await _db.Categorias.AnyAsync(c => c.Nome == nome && c.Id != id))
            Erro("Já existe uma categoria com este nome.");
        else
        {
            categoria.Nome = nome;
            await _db.SaveChangesAsync();
            Sucesso("Categoria renomeada.");
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternarAtivo(int id)
    {
        var categoria = await _db.Categorias.FindAsync(id);
        if (categoria is null) return NotFound();
        categoria.Ativo = !categoria.Ativo;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var categoria = await _db.Categorias.FindAsync(id);
        if (categoria is null) return NotFound();
        if (await _db.Produtos.AnyAsync(p => p.CategoriaId == id))
            Erro("Há produtos nesta categoria. Inative-a em vez de excluir.");
        else
        {
            _db.Categorias.Remove(categoria);
            await _db.SaveChangesAsync();
            Sucesso("Categoria excluída.");
        }
        return RedirectToAction(nameof(Index));
    }
}
