using ErpArmin.Data;
using ErpArmin.Models;

namespace ErpArmin.Observers;

/// <summary>
/// Gera as parcelas no financeiro:
///   entrada (compra)  -> contas a pagar
///   saída (venda)     -> recebíveis
/// Pagamento à vista (dinheiro, Pix, débito em 1x) já nasce como pago.
/// No cancelamento, cancela as parcelas em aberto.
/// </summary>
public class FinanceiroObserver : IMovimentoObserver
{
    private static readonly string[] FormasAVista = { "Dinheiro", "Pix", "Cartão de débito" };

    private readonly ErpContext _db;
    private readonly AvisosDaRequisicao _avisos;

    public FinanceiroObserver(ErpContext db, AvisosDaRequisicao avisos)
    {
        _db = db;
        _avisos = avisos;
    }

    public Task UpdateAsync(MovimentoEvento evento, CancellationToken ct = default)
    {
        var movimento = evento.Movimento;

        if (evento.Tipo == TipoEventoMovimento.Finalizado && movimento.TipoMovimentacao!.GeraFinanceiro)
            GerarParcelas(movimento);
        else if (evento.Tipo == TipoEventoMovimento.Cancelado)
            CancelarParcelas(movimento);

        return Task.CompletedTask;
    }

    private void GerarParcelas(Movimento movimento)
    {
        var total = movimento.CalcularTotal();
        if (total <= 0)
            return;

        var tipo = movimento.TipoMovimentacao!.EhEntrada ? TipoTitulo.Pagar : TipoTitulo.Receber;
        var parcelas = CalcularParcelas(movimento, total);

        var aVista = parcelas.Count == 1
                     && movimento.FormaPagamento is not null
                     && FormasAVista.Contains(movimento.FormaPagamento);

        var numero = 0;
        foreach (var parcela in parcelas)
        {
            numero++;
            var titulo = new TituloFinanceiro
            {
                Tipo = tipo,
                PessoaId = movimento.PessoaId,
                MovimentoId = movimento.Id,
                Descricao = $"Mov. {movimento.Id} - {movimento.Descricao}",
                NumeroParcela = numero,
                TotalParcelas = parcelas.Count,
                DataEmissao = DateTime.Today,
                DataVencimento = parcela.Vencimento.Date,
                Valor = parcela.Valor,
                FormaPagamento = movimento.FormaPagamento,
                Status = StatusTitulo.Aberto
            };

            if (aVista)
            {
                titulo.Status = StatusTitulo.Pago;
                titulo.ValorPago = titulo.Valor;
                titulo.DataPagamento = DateTime.Today;
            }

            _db.TitulosFinanceiros.Add(titulo);
            movimento.Titulos.Add(titulo);
        }

        var destino = TipoTitulo.Descricao(tipo).ToLowerInvariant();
        _avisos.Info(aVista
            ? $"Pagamento à vista registrado em {destino}."
            : $"{parcelas.Count} parcela(s) lançada(s) em {destino}.");
    }

    /// <summary>Divide em parcelas mensais iguais; a diferença de centavos fica na última.</summary>
    private static List<(DateTime Vencimento, decimal Valor)> CalcularParcelas(Movimento movimento, decimal total)
    {
        var quantidade = Math.Max(1, movimento.QuantidadeParcelas);
        var primeiroVencimento = (movimento.PrimeiroVencimento ?? movimento.DataMovimento).Date;
        var valorParcela = Math.Floor(total / quantidade * 100) / 100;

        var parcelas = new List<(DateTime Vencimento, decimal Valor)>();
        for (var i = 1; i <= quantidade; i++)
        {
            var valor = i < quantidade ? valorParcela : total - valorParcela * (quantidade - 1);
            parcelas.Add((primeiroVencimento.AddMonths(i - 1), valor));
        }
        return parcelas;
    }

    private void CancelarParcelas(Movimento movimento)
    {
        var abertas = movimento.Titulos.Where(t => t.Status == StatusTitulo.Aberto).ToList();
        foreach (var titulo in abertas)
            titulo.Status = StatusTitulo.Cancelado;

        if (abertas.Count > 0)
            _avisos.Info($"{abertas.Count} parcela(s) cancelada(s) no financeiro.");
    }
}
