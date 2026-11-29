using System.Globalization;

namespace ErpArmin.Helpers;

/// <summary>Formatação brasileira para exibição nas views.</summary>
public static class Formatos
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    public static string ToMoeda(this decimal valor) => valor.ToString("C2", PtBr);
    public static string ToMoeda(this decimal? valor) => valor.HasValue ? valor.Value.ToMoeda() : "-";
    public static string ToQtd(this decimal valor) => valor.ToString("#,##0.###", PtBr);
    public static string ToPercentual(this decimal valor) => (valor / 100).ToString("P2", PtBr);
    public static string ToData(this DateTime data) => data.ToString("dd/MM/yyyy", PtBr);
    public static string ToData(this DateTime? data) => data.HasValue ? data.Value.ToData() : "-";
    public static string ToDataHora(this DateTime data) => data.ToString("dd/MM/yyyy HH:mm", PtBr);

    public static string SoDigitos(string? texto) =>
        new((texto ?? string.Empty).Where(char.IsDigit).ToArray());

    public static string CpfCnpj(string? valor)
    {
        var d = SoDigitos(valor);
        return d.Length switch
        {
            11 => Convert.ToUInt64(d).ToString(@"000\.000\.000\-00"),
            14 => Convert.ToUInt64(d).ToString(@"00\.000\.000\/0000\-00"),
            _ => valor ?? string.Empty
        };
    }
}
