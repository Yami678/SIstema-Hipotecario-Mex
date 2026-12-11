using System.Globalization;

namespace SistemaHipotecario.Infrastructure;

/// <summary>Formato monetario y numérico mexicano (es-MX) y utilidades de parseo.</summary>
public static class Fmt
{
    public static readonly CultureInfo Es = new("es-MX");

    /// <summary>$13,602.44</summary>
    public static string Dinero(double valor) => valor.ToString("C2", Es);

    /// <summary>13,602.44</summary>
    public static string Num(double valor, int decimales = 2) =>
        valor.ToString("N" + decimales, Es);

    /// <summary>30.20%</summary>
    public static string Pct(double valor, int decimales = 2) =>
        valor.ToString("N" + decimales, Es) + "%";

    /// <summary>1,800,000 (sin símbolo de moneda).</summary>
    public static string Monto(double valor) => valor.ToString("N0", Es);

    public static string Fecha(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        valor = valor.Replace('T', ' ');
        return valor.Length >= 10 ? valor[..10] : valor;
    }

    public static string FechaHora(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return "—";
        var s = valor.Replace('T', ' ');
        return s.Length >= 16 ? s[..16] : s;
    }

    /// <summary>Interpreta montos capturados por el usuario ("45,000", "$1,800,000.50"...).</summary>
    public static double ParseDinero(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return 0;

        var limpio = texto.Trim()
            .Replace("$", "")
            .Replace("MXN", "")
            .Replace("USD", "")
            .Trim();

        if (double.TryParse(limpio, NumberStyles.Float | NumberStyles.AllowThousands, Es, out var v))
            return v;
        if (double.TryParse(limpio, NumberStyles.Float | NumberStyles.AllowThousands,
                CultureInfo.InvariantCulture, out v))
            return v;

        return 0;
    }

    public static int ParseEntero(string? texto)
    {
        var d = ParseDinero(texto);
        return (int)Math.Round(d);
    }
}
