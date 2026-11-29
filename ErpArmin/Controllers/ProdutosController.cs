using ErpArmin.Data;
using ErpArmin.Helpers;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using ErpArmin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

public class ProdutosController : BaseController
{
    private readonly ErpContext _db;
    private readonly FotoProdutoService _fotos;

    public ProdutosController(ErpContext db, FotoProdutoService fotos)
    {
        _db = db;
        _fotos = fotos;
    }

    public async Task<IActionResult> Index(string? busca, int? categoriaId, bool inativos = false)
    {
        var query = _db.Produtos.Include(p => p.Categoria).AsQueryable();
        if (!inativos) query = query.Where(p => p.Ativo);
        if (categoriaId.HasValue) query = query.Where(p => p.CategoriaId == categoriaId);
        if (!string.IsNullOrWhiteSpace(busca))
            query = query.Where(p => p.Nome.Contains(busca) || p.Codigo.Contains(busca) || p.CodigoBarras == busca);

        ViewBag.Busca = busca;
        ViewBag.Inativos = inativos;
        ViewBag.Categorias = new SelectList(await _db.Categorias.Where(c => c.Ativo).OrderBy(c => c.Nome).ToListAsync(), "Id", "Nome", categoriaId);
        return View(await query.OrderBy(p => p.Nome).Take(300).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var produto = await _db.Produtos
            .Include(p => p.Categoria)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (produto is null) return NotFound();

        var finalizados = _db.ProdutosMovimento
            .Include(i => i.Movimento).ThenInclude(m => m!.Pessoa)
            .Where(i => i.ProdutoId == id && i.Movimento!.Status == StatusMovimento.Finalizado);

        var vm = new ProdutoDetalhesViewModel
        {
            Produto = produto,
            UltimasVendas = await finalizados
                .Where(i => i.Movimento!.TipoMovimentacao!.Natureza == Natureza.Saida)
                .OrderByDescending(i => i.Movimento!.DataMovimento).Take(8).ToListAsync(),
            UltimasCompras = await finalizados
                .Where(i => i.Movimento!.TipoMovimentacao!.Natureza == Natureza.Entrada)
                .OrderByDescending(i => i.Movimento!.DataMovimento).Take(8).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Create()
    {
        await CarregarCategoriasAsync(null);
        return View("Form", new Produto());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Produto produto, IFormFile? foto)
    {
        Normalizar(produto);
        await ValidarAsync(produto);
        if (!ModelState.IsValid)
        {
            await CarregarCategoriasAsync(produto.CategoriaId);
            return View("Form", produto);
        }

        try
        {
            if (foto is { Length: > 0 })
                produto.FotoUrl = await _fotos.SalvarAsync(foto);
        }
        catch (RegraNegocioException ex)
        {
            ModelState.AddModelError("foto", ex.Message);
            await CarregarCategoriasAsync(produto.CategoriaId);
            return View("Form", produto);
        }

        produto.Id = 0;
        produto.EstoqueAtual = 0; // estoque só entra por movimento
        produto.DataCadastro = DateTime.Now;
        _db.Produtos.Add(produto);
        await _db.SaveChangesAsync();

        Sucesso($"Produto {produto.Nome} cadastrado. Para dar entrada no estoque, lance uma Entrada.");
        return RedirectToAction(nameof(Details), new { id = produto.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var produto = await _db.Produtos.FindAsync(id);
        if (produto is null) return NotFound();
        await CarregarCategoriasAsync(produto.CategoriaId);
        return View("Form", produto);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Produto dados, IFormFile? foto, bool removerFoto = false)
    {
        var produto = await _db.Produtos.FindAsync(id);
        if (produto is null) return NotFound();

        dados.Id = id;
        dados.FotoUrl = produto.FotoUrl;
        dados.EstoqueAtual = produto.EstoqueAtual;
        Normalizar(dados);
        await ValidarAsync(dados);
        if (!ModelState.IsValid)
        {
            await CarregarCategoriasAsync(dados.CategoriaId);
            return View("Form", dados);
        }

        try
        {
            if (foto is { Length: > 0 })
            {
                var nova = await _fotos.SalvarAsync(foto);
                _fotos.Remover(produto.FotoUrl);
                produto.FotoUrl = nova;
            }
            else if (removerFoto)
            {
                _fotos.Remover(produto.FotoUrl);
                produto.FotoUrl = null;
            }
        }
        catch (RegraNegocioException ex)
        {
            ModelState.AddModelError("foto", ex.Message);
            await CarregarCategoriasAsync(dados.CategoriaId);
            return View("Form", dados);
        }

        produto.Codigo = dados.Codigo;
        produto.CodigoBarras = dados.CodigoBarras;
        produto.Nome = dados.Nome;
        produto.Descricao = dados.Descricao;
        produto.CategoriaId = dados.CategoriaId;
        produto.UnidadeMedida = dados.UnidadeMedida;
        produto.Peso = dados.Peso;
        produto.Ncm = dados.Ncm;
        produto.PrecoCusto = dados.PrecoCusto;
        produto.PrecoVenda = dados.PrecoVenda;
        produto.EstoqueMinimo = dados.EstoqueMinimo;
        produto.Ativo = dados.Ativo;

        await _db.SaveChangesAsync();
        Sucesso("Produto atualizado.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var produto = await _db.Produtos.FindAsync(id);
        if (produto is null) return NotFound();

        if (await _db.ProdutosMovimento.AnyAsync(i => i.ProdutoId == id))
        {
            produto.Ativo = false;
            Sucesso($"{produto.Nome} tem movimentações, então foi inativado em vez de excluído.");
        }
        else
        {
            _db.Produtos.Remove(produto);
            _fotos.Remover(produto.FotoUrl);
            Sucesso($"{produto.Nome} excluído.");
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task CarregarCategoriasAsync(int? selecionada) =>
        ViewBag.Categorias = new SelectList(
            await _db.Categorias.Where(c => c.Ativo || c.Id == selecionada).OrderBy(c => c.Nome).ToListAsync(),
            "Id", "Nome", selecionada);

    private static void Normalizar(Produto p)
    {
        p.Codigo = p.Codigo?.Trim() ?? string.Empty;
        p.CodigoBarras = string.IsNullOrWhiteSpace(p.CodigoBarras) ? null : Formatos.SoDigitos(p.CodigoBarras);
        p.Ncm = string.IsNullOrWhiteSpace(p.Ncm) ? null : Formatos.SoDigitos(p.Ncm);
        p.UnidadeMedida = (p.UnidadeMedida ?? "UN").Trim().ToUpperInvariant();
    }

    private async Task ValidarAsync(Produto p)
    {
        if (p.CodigoBarras is { Length: not (8 or 12 or 13 or 14) })
            ModelState.AddModelError(nameof(Produto.CodigoBarras), "EAN deve ter 8, 12, 13 ou 14 dígitos.");
        if (p.Ncm is { Length: not 8 })
            ModelState.AddModelError(nameof(Produto.Ncm), "NCM deve ter 8 dígitos.");
        if (await _db.Produtos.AnyAsync(x => x.Codigo == p.Codigo && x.Id != p.Id))
            ModelState.AddModelError(nameof(Produto.Codigo), "Já existe um produto com este código.");
        if (p.CodigoBarras is not null && await _db.Produtos.AnyAsync(x => x.CodigoBarras == p.CodigoBarras && x.Id != p.Id))
            ModelState.AddModelError(nameof(Produto.CodigoBarras), "Já existe um produto com este EAN.");
    }
}
