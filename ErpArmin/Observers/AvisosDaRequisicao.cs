namespace ErpArmin.Observers;

/// <summary>
/// Coleta as mensagens que os observers geram durante uma requisição,
/// para o controller mostrar na tela ("Estoque atualizado", "NF nº 12 emitida"...).
/// Registrado como Scoped: uma instância por requisição.
/// </summary>
public class AvisosDaRequisicao
{
    public List<string> Informacoes { get; } = new();
    public List<string> Alertas { get; } = new();

    public void Info(string mensagem) => Informacoes.Add(mensagem);
    public void Alerta(string mensagem) => Alertas.Add(mensagem);
}
