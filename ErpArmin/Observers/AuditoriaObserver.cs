namespace ErpArmin.Observers;

/// <summary>Registra no log tudo o que acontece com os movimentos.</summary>
public class AuditoriaObserver : IMovimentoObserver
{
    private readonly ILogger<AuditoriaObserver> _logger;

    public AuditoriaObserver(ILogger<AuditoriaObserver> logger)
    {
        _logger = logger;
    }

    public Task UpdateAsync(MovimentoEvento evento, CancellationToken ct = default)
    {
        var m = evento.Movimento;
        _logger.LogInformation(
            "Movimento {Id} ({Tipo}) {Evento}. Status anterior: {StatusAnterior}. Total: {Total}",
            m.Id, m.TipoMovimentacao?.Descricao, evento.Tipo, evento.StatusAnterior, m.CalcularTotal());

        return Task.CompletedTask;
    }
}
