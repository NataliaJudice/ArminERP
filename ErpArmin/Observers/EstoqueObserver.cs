using ErpArmin.Models;

namespace ErpArmin.Observers;

/// <summary>
/// Atualiza Produto.EstoqueAtual.
/// Finalizado: entrada soma, saída subtrai.
/// Cancelado (de um movimento já finalizado): faz o contrário.
/// </summary>
public class EstoqueObserver : IMovimentoObserver
{
    private readonly AvisosDaRequisicao _avisos;

    public EstoqueObserver(AvisosDaRequisicao avisos)
    {
        _avisos = avisos;
    }

    public Task UpdateAsync(MovimentoEvento evento, CancellationToken ct = default)
    {
        int sinal;
        if (evento.Tipo == TipoEventoMovimento.Finalizado)
            sinal = 1;
        else if (evento.Tipo == TipoEventoMovimento.Cancelado && evento.EraFinalizado)
            sinal = -1;
        else
            return Task.CompletedTask; // cancelar um movimento em aberto não mexe no estoque

        var movimento = evento.Movimento;
        if (!movimento.TipoMovimentacao!.EhEntrada)
            sinal = -sinal;

        foreach (var item in movimento.Itens)
            item.Produto!.EstoqueAtual += sinal * item.Quantidade;

        _avisos.Info($"Estoque atualizado ({movimento.Itens.Count} produto(s)).");
        return Task.CompletedTask;
    }
}
