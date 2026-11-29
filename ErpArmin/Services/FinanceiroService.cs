using ErpArmin.Data;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Services;

/// <summary>Contas a pagar e recebíveis: consulta, lançamento manual, baixa e estorno.</summary>
public class FinanceiroService
{
    private readonly ErpContext _db;

    public FinanceiroService(ErpContext db)
    {
        _db = db;
    }

    public Task<List<TituloFinanceiro>> ListarAsync(FinanceiroFiltroViewModel filtro, CancellationToken ct = default)
    {
        var query = _db.TitulosFinanceiros
            .Include(t => t.Pessoa)
            .Where(t => t.Tipo == filtro.Tipo);

        if (filtro.PessoaId is > 0)
            query = query.Where(t => t.PessoaId == filtro.PessoaId);
        if (filtro.VencimentoDe.HasValue)
            query = query.Where(t => t.DataVencimento >= filtro.VencimentoDe.Value.Date);
        if (filtro.VencimentoAte.HasValue)
            query = query.Where(t => t.DataVencimento <= filtro.VencimentoAte.Value.Date);
        if (!string.IsNullOrEmpty(filtro.Status))
            query = query.Where(t => t.Status == filtro.Status);

        return query.OrderBy(t => t.DataVencimento).ThenBy(t => t.Id).ToListAsync(ct);
    }

    public async Task CriarAsync(TituloFinanceiro titulo, CancellationToken ct = default)
    {
        if (titulo.Tipo is not (TipoTitulo.Pagar or TipoTitulo.Receber))
            throw new RegraNegocioException("Tipo de título inválido.");
        if (!await _db.Pessoas.AnyAsync(p => p.Id == titulo.PessoaId && p.Ativo, ct))
            throw new RegraNegocioException("Cliente/fornecedor inválido ou inativo.");

        titulo.Id = 0;
        titulo.MovimentoId = null;
        titulo.Status = StatusTitulo.Aberto;
        titulo.ValorPago = null;
        titulo.DataPagamento = null;
        titulo.NumeroParcela = 1;
        titulo.TotalParcelas = 1;

        _db.TitulosFinanceiros.Add(titulo);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Baixa (marca como pago) os títulos selecionados com os checkboxes da tela.</summary>
    public async Task<int> BaixarAsync(BaixaViewModel baixa, CancellationToken ct = default)
    {
        if (baixa.Ids.Count == 0)
            throw new RegraNegocioException("Selecione pelo menos um título.");

        var titulos = await _db.TitulosFinanceiros
            .Where(t => baixa.Ids.Contains(t.Id) && t.Tipo == baixa.Tipo && t.Status == StatusTitulo.Aberto)
            .ToListAsync(ct);

        foreach (var titulo in titulos)
        {
            titulo.Status = StatusTitulo.Pago;
            titulo.ValorPago = titulo.Valor;
            titulo.DataPagamento = baixa.DataPagamento.Date;
            if (!string.IsNullOrWhiteSpace(baixa.FormaPagamento))
                titulo.FormaPagamento = baixa.FormaPagamento;
        }

        await _db.SaveChangesAsync(ct);
        return titulos.Count;
    }

    public async Task EstornarAsync(int id, CancellationToken ct = default)
    {
        var titulo = await _db.TitulosFinanceiros.FindAsync(new object[] { id }, ct)
                     ?? throw new RegraNegocioException("Título não encontrado.");
        if (titulo.Status != StatusTitulo.Pago)
            throw new RegraNegocioException("Só é possível estornar títulos pagos.");

        titulo.Status = StatusTitulo.Aberto;
        titulo.ValorPago = null;
        titulo.DataPagamento = null;
        await _db.SaveChangesAsync(ct);
    }

    public Task<TituloFinanceiro?> ObterAsync(int id, CancellationToken ct = default) =>
        _db.TitulosFinanceiros.Include(t => t.Pessoa).FirstOrDefaultAsync(t => t.Id == id, ct);

    /// <summary>Só títulos lançados à mão e em aberto podem ser editados ou excluídos.</summary>
    private async Task<TituloFinanceiro> ObterEditavelAsync(int id, CancellationToken ct)
    {
        var titulo = await _db.TitulosFinanceiros.FindAsync(new object[] { id }, ct)
                     ?? throw new RegraNegocioException("Título não encontrado.");
        if (titulo.MovimentoId.HasValue)
            throw new RegraNegocioException("Este título veio de um movimento: altere ou cancele o movimento.");
        if (titulo.Status != StatusTitulo.Aberto)
            throw new RegraNegocioException("Só títulos em aberto podem ser alterados. Estorne o pagamento antes.");
        return titulo;
    }

    public async Task AtualizarAsync(int id, TituloFinanceiro dados, CancellationToken ct = default)
    {
        var titulo = await ObterEditavelAsync(id, ct);
        if (!await _db.Pessoas.AnyAsync(p => p.Id == dados.PessoaId && p.Ativo, ct))
            throw new RegraNegocioException("Cliente/fornecedor inválido ou inativo.");

        titulo.PessoaId = dados.PessoaId;
        titulo.Descricao = dados.Descricao;
        titulo.DataEmissao = dados.DataEmissao;
        titulo.DataVencimento = dados.DataVencimento;
        titulo.Valor = dados.Valor;
        titulo.FormaPagamento = dados.FormaPagamento;
        titulo.Observacao = dados.Observacao;
        await _db.SaveChangesAsync(ct);
    }

    public async Task ExcluirAsync(int id, CancellationToken ct = default)
    {
        var titulo = await ObterEditavelAsync(id, ct);
        _db.TitulosFinanceiros.Remove(titulo);
        await _db.SaveChangesAsync(ct);
    }
}
