using ErpArmin.Models;

namespace ErpArmin.Observers;

/*
 * PADRÃO OBSERVER (https://refactoring.guru/design-patterns/observer)
 *
 *  - Publisher / Subject  -> IMovimentoSubject (implementado por MovimentoService)
 *  - Subscriber / Observer -> IMovimentoObserver (EstoqueObserver, NotaFiscalObserver, ...)
 *  - Contexto do evento    -> MovimentoEvento
 *
 * O publicador mantém uma lista de assinantes e, quando algo importante
 * acontece (movimento finalizado ou cancelado), chama UpdateAsync em cada um.
 * O publicador não sabe O QUE cada assinante faz: só conhece a interface.
 */

public enum TipoEventoMovimento
{
    Finalizado,
    Cancelado
}

/// <summary>Dados que o publicador envia aos assinantes.</summary>
/// <param name="Movimento">Movimento com Pessoa, TipoMovimentacao, Itens.Produto, NotaFiscal e Titulos carregados.</param>
/// <param name="Tipo">O que aconteceu.</param>
/// <param name="StatusAnterior">Status antes do evento (para saber se um cancelamento precisa desfazer algo).</param>
public sealed record MovimentoEvento(Movimento Movimento, TipoEventoMovimento Tipo, string StatusAnterior)
{
    public bool EraFinalizado => StatusAnterior == StatusMovimento.Finalizado;
}

/// <summary>Assinante (Subscriber).</summary>
public interface IMovimentoObserver
{
    Task UpdateAsync(MovimentoEvento evento, CancellationToken ct = default);
}

/// <summary>Publicador (Subject).</summary>
public interface IMovimentoSubject
{
    void Attach(IMovimentoObserver observer);
    void Detach(IMovimentoObserver observer);
    Task NotifyAsync(MovimentoEvento evento, CancellationToken ct = default);
}
