namespace ErpArmin.Observers;

/// <summary>
/// Avisa quando algum produto do movimento ficou abaixo do estoque mínimo.
/// Precisa rodar DEPOIS do EstoqueObserver (veja a ordem em Program.cs).
/// </summary>
public class EstoqueMinimoObserver : IMovimentoObserver
{
    private readonly AvisosDaRequisicao _avisos;
    private readonly ILogger<EstoqueMinimoObserver> _logger;

    public EstoqueMinimoObserver(AvisosDaRequisicao avisos, ILogger<EstoqueMinimoObserver> logger)
    {
        _avisos = avisos;
        _logger = logger;
    }

    public Task UpdateAsync(MovimentoEvento evento, CancellationToken ct = default)
    {
        foreach (var produto in evento.Movimento.Itens.Select(i => i.Produto!).Where(p => p.AbaixoDoMinimo))
        {
            _avisos.Alerta($"{produto.Nome} está abaixo do estoque mínimo " +
                           $"(atual {produto.EstoqueAtual:0.###}, mínimo {produto.EstoqueMinimo:0.###}).");
            _logger.LogWarning("Produto {ProdutoId} abaixo do estoque mínimo: {Atual} < {Minimo}",
                produto.Id, produto.EstoqueAtual, produto.EstoqueMinimo);
        }

        return Task.CompletedTask;
    }
}
