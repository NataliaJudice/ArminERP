using ErpArmin.Data;
using ErpArmin.Helpers;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Controllers;

/// <summary>Fornecedores/Clientes (mesma tabela Pessoa).</summary>
public class PessoasController : BaseController
{
    private readonly ErpContext _db;

    public PessoasController(ErpContext db)
    {
        _db = db;
    }

    /// <param name="papel">C = clientes, F = fornecedores, vazio = todos.</param>
    public async Task<IActionResult> Index(string? papel, string? busca, bool inativos = false)
    {
        var query = _db.Pessoas.AsQueryable();
        if (!inativos) query = query.Where(p => p.Ativo);
        if (papel == "C") query = query.Where(p => p.EhCliente);
        if (papel == "F") query = query.Where(p => p.EhFornecedor);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var digitos = Formatos.SoDigitos(busca);
            query = query.Where(p => p.Nome.Contains(busca) || (digitos != "" && p.CpfCnpj.Contains(digitos)));
        }

        ViewBag.Papel = papel;
        ViewBag.Busca = busca;
        ViewBag.Inativos = inativos;
        return View(await query.OrderBy(p => p.Nome).Take(300).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var pessoa = await _db.Pessoas.FindAsync(id);
        if (pessoa is null) return NotFound();

        var vm = new PessoaDetalhesViewModel
        {
            Pessoa = pessoa,
            UltimasCompras = await _db.Movimentos
                .Include(m => m.TipoMovimentacao)
                .Where(m => m.PessoaId == id && m.Status == StatusMovimento.Finalizado)
                .OrderByDescending(m => m.DataMovimento).Take(10).ToListAsync(),
            TitulosEmAberto = await _db.TitulosFinanceiros
                .Where(t => t.PessoaId == id && t.Status == StatusTitulo.Aberto)
                .OrderBy(t => t.DataVencimento).ToListAsync()
        };
        return View(vm);
    }

    public IActionResult Create(string? papel) =>
        View("Form", new Pessoa { EhCliente = papel != "F", EhFornecedor = papel == "F" });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pessoa pessoa)
    {
        Normalizar(pessoa);
        await ValidarAsync(pessoa);
        if (!ModelState.IsValid) return View("Form", pessoa);

        pessoa.Id = 0;
        pessoa.DataCadastro = DateTime.Now;
        _db.Pessoas.Add(pessoa);
        await _db.SaveChangesAsync();
        Sucesso($"{pessoa.Nome} cadastrado(a).");
        return RedirectToAction(nameof(Details), new { id = pessoa.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pessoa = await _db.Pessoas.FindAsync(id);
        return pessoa is null ? NotFound() : View("Form", pessoa);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pessoa dados)
    {
        var pessoa = await _db.Pessoas.FindAsync(id);
        if (pessoa is null) return NotFound();

        dados.Id = id;
        Normalizar(dados);
        await ValidarAsync(dados);
        if (!ModelState.IsValid) return View("Form", dados);

        // copia só os campos do formulário (DataCadastro e Id ficam como estão)
        pessoa.Nome = dados.Nome;
        pessoa.TipoPessoa = dados.TipoPessoa;
        pessoa.CpfCnpj = dados.CpfCnpj;
        pessoa.EhCliente = dados.EhCliente;
        pessoa.EhFornecedor = dados.EhFornecedor;
        pessoa.Email = dados.Email;
        pessoa.Telefone = dados.Telefone;
        pessoa.Logradouro = dados.Logradouro;
        pessoa.Numero = dados.Numero;
        pessoa.Bairro = dados.Bairro;
        pessoa.Cidade = dados.Cidade;
        pessoa.UF = dados.UF;
        pessoa.Cep = dados.Cep;
        pessoa.Ativo = dados.Ativo;

        await _db.SaveChangesAsync();
        Sucesso("Cadastro atualizado.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var pessoa = await _db.Pessoas.FindAsync(id);
        if (pessoa is null) return NotFound();

        var emUso = await _db.Movimentos.AnyAsync(m => m.PessoaId == id)
                    || await _db.TitulosFinanceiros.AnyAsync(t => t.PessoaId == id);
        if (emUso)
        {
            pessoa.Ativo = false;
            Sucesso($"{pessoa.Nome} tem histórico, então foi inativado(a) em vez de excluído(a).");
        }
        else
        {
            _db.Pessoas.Remove(pessoa);
            Sucesso($"{pessoa.Nome} excluído(a).");
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private static void Normalizar(Pessoa p)
    {
        p.CpfCnpj = Formatos.SoDigitos(p.CpfCnpj);
        p.Cep = string.IsNullOrWhiteSpace(p.Cep) ? null : Formatos.SoDigitos(p.Cep);
        p.UF = string.IsNullOrWhiteSpace(p.UF) ? null : p.UF.Trim().ToUpperInvariant();
        p.Nome = p.Nome?.Trim() ?? string.Empty;
    }

    private async Task ValidarAsync(Pessoa p)
    {
        var tamanho = p.TipoPessoa == "F" ? 11 : 14;
        if (p.CpfCnpj.Length != tamanho)
            ModelState.AddModelError(nameof(Pessoa.CpfCnpj), p.TipoPessoa == "F" ? "CPF deve ter 11 dígitos." : "CNPJ deve ter 14 dígitos.");
        if (!p.EhCliente && !p.EhFornecedor)
            ModelState.AddModelError(nameof(Pessoa.EhCliente), "Marque cliente, fornecedor ou os dois.");
        if (p.Cep is { Length: > 0 and not 8 })
            ModelState.AddModelError(nameof(Pessoa.Cep), "CEP deve ter 8 dígitos.");
        if (await _db.Pessoas.AnyAsync(x => x.CpfCnpj == p.CpfCnpj && x.Id != p.Id))
            ModelState.AddModelError(nameof(Pessoa.CpfCnpj), "Já existe um cadastro com este documento.");
    }
}
