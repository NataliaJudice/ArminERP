using ErpArmin.Data;
using ErpArmin.Models;
using ErpArmin.Models.ViewModels;
using ErpArmin.Observers;
using Microsoft.EntityFrameworkCore;

namespace ErpArmin.Services;

/// <summary>
/// Regras de entrada e saída. É o PUBLICADOR (Subject) do padrão Observer:
/// quando um movimento é finalizado ou cancelado, avisa todos os observers
/// registrados e só depois salva tudo de uma vez (um único SaveChanges = uma transação).
/// </summary>
public class MovimentoService : IMovimentoSubject
{
    private readonly ErpContext _db;
    private readonly List<IMovimentoObserver> _observers = new();

    public MovimentoService(ErpContext db, IEnumerable<IMovimentoObserver> observers)
    {
        _db = db;
        foreach (var observer in observers)
            Attach(observer);
    }

    // ------------------------------------------------------------------
    // Observer: gerenciamento de assinantes
    // ------------------------------------------------------------------

    public IReadOnlyList<IMovimentoObserver> Observers => _observers;

    public void Attach(IMovimentoObserver observer)
    {
        if (!_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Detach(IMovimentoObserver observer) => _observers.Remove(observer);

    public async Task NotifyAsync(MovimentoEvento evento, CancellationToken ct = default)
    {
        // ToList(): um observer pode se desinscrever durante a notificação
        foreach (var observer in _observers.ToList())
            await observer.UpdateAsync(evento, ct);
    }

    // ------------------------------------------------------------------
    // Consultas
    // ------------------------------------------------------------------

    public Task<List<Movimento>> ListarAsync(string? natureza, string? status, CancellationToken ct = default)
    {
        var query = _db.Movimentos
            .Include(m => m.Pessoa)
            .Include(m => m.TipoMovimentacao)
            .AsQueryable();

        if (!string.IsNullOrEmpty(natureza))
            query = query.Where(m => m.TipoMovimentacao!.Natureza == natureza);
        if (!string.IsNullOrEmpty(status))
            query = query.Where(m => m.Status == status);

        return query.OrderByDescending(m => m.DataMovimento).ThenByDescending(m => m.Id).Take(200).ToListAsync(ct);
    }

    public Task<Movimento?> ObterAsync(int id, CancellationToken ct = default) =>
        _db.Movimentos
            .Include(m => m.Pessoa)
            .Include(m => m.TipoMovimentacao)
            .Include(m => m.Itens).ThenInclude(i => i.Produto)
            .Include(m => m.NotaFiscal)
            .Include(m => m.Titulos)
            .FirstOrDefaultAsync(m => m.Id == id, ct);

    private async Task<Movimento> ObterObrigatorioAsync(int id, CancellationToken ct) =>
        await ObterAsync(id, ct) ?? throw new RegraNegocioException($"Movimento {id} não encontrado.");

    // ------------------------------------------------------------------
    // Comandos
    // ------------------------------------------------------------------

    public async Task<int> CriarAsync(Movimento movimento, CancellationToken ct = default)
    {
        if (!await _db.Pessoas.AnyAsync(p => p.Id == movimento.PessoaId && p.Ativo, ct))
            throw new RegraNegocioException("Cliente/fornecedor inválido ou inativo.");
        if (!await _db.TiposMovimentacao.AnyAsync(t => t.Id == movimento.TipoMovimentacaoId && t.Ativo, ct))
            throw new RegraNegocioException("Tipo de movimentação inválido ou inativo.");

        movimento.Id = 0;
        movimento.Status = StatusMovimento.Aberto;
        movimento.ValorBruto = 0;
        movimento.DataCadastro = DateTime.Now;

        _db.Movimentos.Add(movimento);
        await _db.SaveChangesAsync(ct);
        return movimento.Id;
    }

    /// <summary>Altera os dados do cabeçalho (só movimentos em aberto).</summary>
    public async Task AtualizarAsync(int id, Movimento dados, CancellationToken ct = default)
    {
        var movimento = await ObterObrigatorioAsync(id, ct);
        GarantirAberto(movimento);

        if (!await _db.Pessoas.AnyAsync(p => p.Id == dados.PessoaId && p.Ativo, ct))
            throw new RegraNegocioException("Cliente/fornecedor inválido ou inativo.");
        var tipo = await _db.TiposMovimentacao.FirstOrDefaultAsync(t => t.Id == dados.TipoMovimentacaoId && t.Ativo, ct)
                   ?? throw new RegraNegocioException("Tipo de movimentação inválido ou inativo.");
        if (tipo.Natureza != movimento.TipoMovimentacao!.Natureza)
            throw new RegraNegocioException("Não é possível trocar uma entrada por uma saída (ou o contrário).");

        movimento.Descricao = dados.Descricao;
        movimento.DataMovimento = dados.DataMovimento;
        movimento.PessoaId = dados.PessoaId;
        movimento.TipoMovimentacaoId = dados.TipoMovimentacaoId;
        movimento.Observacao = dados.Observacao;
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Exclui um movimento em aberto (finalizados só podem ser cancelados).</summary>
    public async Task ExcluirAsync(int id, CancellationToken ct = default)
    {
        var movimento = await ObterObrigatorioAsync(id, ct);
        if (!movimento.EstaAberto)
            throw new RegraNegocioException("Só movimentos em aberto podem ser excluídos. Use Cancelar.");

        _db.Movimentos.Remove(movimento); // os itens vão junto (ON DELETE CASCADE)
        await _db.SaveChangesAsync(ct);
    }

    public async Task AdicionarItemAsync(int movimentoId, AdicionarItemViewModel dados, CancellationToken ct = default)
    {
        if (dados.Quantidade <= 0)
            throw new RegraNegocioException("A quantidade deve ser maior que zero.");
        if (dados.ValorDesconto < 0 || dados.ValorUnitario < 0)
            throw new RegraNegocioException("Valores não podem ser negativos.");

        var movimento = await ObterObrigatorioAsync(movimentoId, ct);
        GarantirAberto(movimento);

        var produto = await _db.Produtos.FirstOrDefaultAsync(p => p.Id == dados.ProdutoId && p.Ativo, ct)
                      ?? throw new RegraNegocioException("Produto inválido ou inativo.");

        var preco = dados.ValorUnitario
                    ?? (movimento.TipoMovimentacao!.EhEntrada ? produto.PrecoCusto : produto.PrecoVenda);

        // A tabela tem UNIQUE (MovimentoId, ProdutoId): se o produto já está lançado, soma.
        var item = movimento.Itens.FirstOrDefault(i => i.ProdutoId == produto.Id);
        if (item is null)
        {
            item = new ProdutoMovimento { ProdutoId = produto.Id, Produto = produto };
            movimento.Itens.Add(item);
        }

        item.Quantidade += dados.Quantidade;
        item.ValorUnitario = preco;
        item.ValorDesconto += dados.ValorDesconto;

        if (item.CalcularTotal() < 0)
            throw new RegraNegocioException("O desconto do item é maior que o valor do item.");

        RecalcularTotais(movimento);
        await _db.SaveChangesAsync(ct);
    }

    public async Task RemoverItemAsync(int movimentoId, int itemId, CancellationToken ct = default)
    {
        var movimento = await ObterObrigatorioAsync(movimentoId, ct);
        GarantirAberto(movimento);

        var item = movimento.Itens.FirstOrDefault(i => i.Id == itemId)
                   ?? throw new RegraNegocioException("Item não encontrado.");

        movimento.Itens.Remove(item);
        _db.ProdutosMovimento.Remove(item);

        RecalcularTotais(movimento);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Botão "Pagamento": grava as condições e finaliza. Dispara os observers.</summary>
    public async Task FinalizarAsync(int id, PagamentoViewModel pagamento, CancellationToken ct = default)
    {
        var movimento = await ObterObrigatorioAsync(id, ct);
        GarantirAberto(movimento);

        if (movimento.Itens.Count == 0)
            throw new RegraNegocioException("Lance pelo menos um produto antes de finalizar.");

        AplicarPagamento(movimento, pagamento);

        if (!movimento.TipoMovimentacao!.EhEntrada)
        {
            foreach (var item in movimento.Itens.Where(i => i.Produto!.EstoqueAtual < i.Quantidade))
                throw new RegraNegocioException(
                    $"Estoque insuficiente de {item.Produto!.Nome}: disponível {item.Produto.EstoqueAtual:0.###}, " +
                    $"pedido {item.Quantidade:0.###}.");
        }

        var statusAnterior = movimento.Status;
        movimento.Status = StatusMovimento.Finalizado;

        await NotifyAsync(new MovimentoEvento(movimento, TipoEventoMovimento.Finalizado, statusAnterior), ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task CancelarAsync(int id, CancellationToken ct = default)
    {
        var movimento = await ObterObrigatorioAsync(id, ct);

        if (movimento.Status == StatusMovimento.Cancelado)
            throw new RegraNegocioException("Este movimento já está cancelado.");

        if (movimento.Titulos.Any(t => t.Status == StatusTitulo.Pago))
            throw new RegraNegocioException(
                "Há parcelas já pagas deste movimento. Estorne os pagamentos no Financeiro antes de cancelar.");

        // Cancelar uma ENTRADA finalizada tira produtos do estoque: não pode deixar negativo.
        if (movimento.Status == StatusMovimento.Finalizado && movimento.TipoMovimentacao!.EhEntrada)
        {
            foreach (var item in movimento.Itens.Where(i => i.Produto!.EstoqueAtual < i.Quantidade))
                throw new RegraNegocioException(
                    $"Não dá para cancelar: o estoque de {item.Produto!.Nome} ficaria negativo.");
        }

        var statusAnterior = movimento.Status;
        movimento.Status = StatusMovimento.Cancelado;

        await NotifyAsync(new MovimentoEvento(movimento, TipoEventoMovimento.Cancelado, statusAnterior), ct);
        await _db.SaveChangesAsync(ct);
    }

    // ------------------------------------------------------------------
    // Auxiliares
    // ------------------------------------------------------------------

    private static void GarantirAberto(Movimento movimento)
    {
        if (!movimento.EstaAberto)
            throw new RegraNegocioException(
                $"O movimento está {StatusMovimento.Descricao(movimento.Status).ToLowerInvariant()} e não pode ser alterado.");
    }

    private static void AplicarPagamento(Movimento movimento, PagamentoViewModel pagamento)
    {
        if (pagamento.ValorDesconto < 0 || pagamento.ValorJuros < 0 || pagamento.ValorFrete < 0)
            throw new RegraNegocioException("Desconto, juros e frete não podem ser negativos.");
        if (pagamento.QuantidadeParcelas is < 1 or > 48)
            throw new RegraNegocioException("Informe de 1 a 48 parcelas.");
        if (string.IsNullOrWhiteSpace(pagamento.FormaPagamento))
            throw new RegraNegocioException("Escolha a forma de pagamento.");

        movimento.ValorDesconto = pagamento.ValorDesconto;
        movimento.ValorJuros = pagamento.ValorJuros;
        movimento.ValorFrete = pagamento.ValorFrete;
        movimento.FormaPagamento = pagamento.FormaPagamento;
        movimento.QuantidadeParcelas = pagamento.QuantidadeParcelas;
        movimento.PrimeiroVencimento = pagamento.PrimeiroVencimento?.Date;

        if (movimento.CalcularTotal() < 0)
            throw new RegraNegocioException("O desconto é maior que o valor do movimento.");
    }

    private static void RecalcularTotais(Movimento movimento) =>
        movimento.ValorBruto = movimento.Itens.Sum(i => i.CalcularTotal());
}
