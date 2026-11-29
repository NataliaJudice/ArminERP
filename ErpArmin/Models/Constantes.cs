namespace ErpArmin.Models;

/// <summary>Valores das colunas CHAR(1) do banco, para não espalhar "A", "F"... pelo código.</summary>
public static class StatusMovimento
{
    public const string Aberto = "A";
    public const string Finalizado = "F";
    public const string Cancelado = "C";

    public static string Descricao(string status) => status switch
    {
        Aberto => "Aberto",
        Finalizado => "Finalizado",
        Cancelado => "Cancelado",
        _ => status
    };
}

public static class Natureza
{
    public const string Entrada = "E";
    public const string Saida = "S";

    public static string Descricao(string natureza) => natureza == Entrada ? "Entrada" : "Saída";
}

public static class SituacaoNota
{
    public const string Emitida = "E";
    public const string Cancelada = "C";
}

public static class TipoTitulo
{
    public const string Pagar = "P";
    public const string Receber = "R";

    public static string Descricao(string tipo) => tipo == Pagar ? "Contas a pagar" : "Recebíveis";
}

public static class StatusTitulo
{
    public const string Aberto = "A";
    public const string Pago = "P";
    public const string Cancelado = "C";

    public static string Descricao(string status) => status switch
    {
        Aberto => "Aberto",
        Pago => "Pago",
        Cancelado => "Cancelado",
        _ => status
    };
}

public static class FormasPagamento
{
    public static readonly string[] Todas = { "Dinheiro", "Pix", "Cartão de débito", "Cartão de crédito", "Boleto", "Transferência" };
}

