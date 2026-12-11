using System.Text.RegularExpressions;

namespace SistemaHipotecario.Infrastructure;

/// <summary>
/// Validación sintáctica local de identificadores (espejo exacto de
/// <c>sistema.kyc.Identidad</c> en el backend). Permite dar retroalimentación
/// inmediata mientras el usuario escribe, sin depender de la API.
/// </summary>
public static partial class Sintaxis
{
    // 4 letras + 6 de fecha + sexo H/M + entidad (2) + 3 consonantes internas + homoclave + dígito
    [GeneratedRegex(@"^[A-Z]{4}\d{6}[HM][A-Z]{2}[BCDFGHJKLMNPQRSTVWXYZ]{3}[0-9A-Z]\d$")]
    private static partial Regex PatronCurp();

    // 4 letras/Ñ/& + 6 de fecha + 3 de homoclave (persona física)
    [GeneratedRegex(@"^[A-ZÑ&]{4}\d{6}[A-Z\d]{3}$")]
    private static partial Regex PatronRfc();

    [GeneratedRegex(@"^\d{11}$")]
    private static partial Regex PatronNss();

    private static readonly HashSet<string> Entidades =
    [
        "AS", "BC", "BS", "CC", "CL", "CM", "CS", "CH", "DF", "DG", "GT", "GR",
        "HG", "JC", "MC", "MN", "MS", "NT", "NL", "OC", "PL", "QT", "QR", "SP",
        "SL", "SR", "TC", "TS", "TL", "VC", "YN", "ZS", "NE"
    ];

    /// <summary>CURP válida según la normativa mexicana (formato + fecha + entidad).</summary>
    public static bool Curp(string? valor, out string error)
    {
        error = "";
        string c = (valor ?? "").Trim().ToUpperInvariant();
        if (c.Length == 0) return true;                 // vacío: pendiente, no error
        if (!PatronCurp().IsMatch(c))
        {
            error = "CURP inválida: se esperan 18 caracteres (4 letras, 6 de fecha, H/M, entidad, 3 consonantes, homoclave y dígito).";
            return false;
        }
        if (!FechaValida(c[4..10], "ddMMyy"))
        {
            error = "CURP inválida: la fecha de nacimiento no es una fecha válida.";
            return false;
        }
        if (!Entidades.Contains(c[11..13]))
        {
            error = $"CURP inválida: clave de entidad desconocida ({c[11..13]}).";
            return false;
        }
        return true;
    }

    /// <summary>RFC de persona física (13 caracteres con fecha de nacimiento).</summary>
    public static bool Rfc(string? valor, out string error)
    {
        error = "";
        string f = (valor ?? "").Trim().ToUpperInvariant();
        if (f.Length == 0) return true;
        if (!PatronRfc().IsMatch(f))
        {
            error = "RFC inválido: se esperan 13 caracteres (4 letras, 6 de fecha y 3 de homoclave).";
            return false;
        }
        if (!FechaValidaRfc(f[4..10]))
        {
            error = "RFC inválido: la fecha de nacimiento no es una fecha válida.";
            return false;
        }
        return true;
    }

    /// <summary>NSS del IMSS: exactamente 11 dígitos.</summary>
    public static bool Nss(string? valor, out string error)
    {
        error = "";
        string n = (valor ?? "").Trim();
        if (n.Length == 0) return true;
        if (!PatronNss().IsMatch(n))
        {
            error = "NSS inválido: se esperan exactamente 11 dígitos.";
            return false;
        }
        return true;
    }

    /// <summary>Consistencia de fecha de nacimiento entre CURP (ddMMyy) y RFC (yyMMdd).</summary>
    public static bool FechasConsistentes(string? curp, string? rfc)
    {
        string c = (curp ?? "").Trim().ToUpperInvariant();
        string f = (rfc ?? "").Trim().ToUpperInvariant();
        if (c.Length < 10 || f.Length < 10) return true;
        string enCurp = c[8..10] + c[6..8] + c[4..6];   // yyMMdd
        return enCurp == f[4..10];
    }

    private static bool FechaValida(string texto, string formato)
    {
        return DateTime.TryParseExact(texto, formato,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out _);
    }

    /// <summary>El backend interpreta yy ≤ 25 como 20xx y el resto como 19xx.</summary>
    private static bool FechaValidaRfc(string yyMMdd)
    {
        if (yyMMdd.Length != 6) return false;
        if (!int.TryParse(yyMMdd[..2], out int yy)) return false;
        if (!int.TryParse(yyMMdd[2..4], out int mm)) return false;
        if (!int.TryParse(yyMMdd[4..6], out int dd)) return false;
        int anio = yy <= 25 ? 2000 + yy : 1900 + yy;
        try
        {
            new DateTime(anio, mm, dd);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
