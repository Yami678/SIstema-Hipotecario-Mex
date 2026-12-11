namespace SistemaHipotecario.Models;

// ---------------------------------------------------------------------------
// Contrato API — Sistema Hipotecario (docs/API.md)
// Todas las clases son POCO y se deserializan con PropertyNameCaseInsensitive.
// ---------------------------------------------------------------------------

/// <summary>Error estándar de la API: { "error": "...", "status": 400 }</summary>
public class ApiError
{
    public string? Error { get; set; }
    public int Status { get; set; }
}

public class SaludoDto
{
    public string? Mensaje { get; set; }
    public string? Version { get; set; }
}

// --------------------------------------------------------------------- KYC

public class KycRequest
{
    public string Curp { get; set; } = "";
    public string Rfc { get; set; } = "";
    public string Nss { get; set; } = "";
}

public class KycResultado
{
    public bool CurpValida { get; set; }
    public bool RfcValido { get; set; }
    public bool NssValido { get; set; }

    private List<string> _errores = new();
    private List<string> _advertencias = new();

    public List<string> Errores
    {
        get => _errores;
        set => _errores = value ?? new();
    }

    public List<string> Advertencias
    {
        get => _advertencias;
        set => _advertencias = value ?? new();
    }
}

// --------------------------------------------------------------- Simulación

public class SimulacionRequest
{
    public double ValorInmueble { get; set; }
    public double Enganche { get; set; }
    public int PlazoMeses { get; set; }
    public double TasaAnual { get; set; }
    public string TipoTasa { get; set; } = "FIJA";
    public double IngresoMensual { get; set; }
    public List<string> Bonificaciones { get; set; } = new();
}

public class BonificacionAplicada
{
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public double DescuentoTasa { get; set; }
}

public class RenglonAmortizacion
{
    public int Numero { get; set; }
    public string Fecha { get; set; } = "";
    public double SaldoInicial { get; set; }
    public double Pago { get; set; }
    public double Interes { get; set; }
    public double AbonoCapital { get; set; }
    public double SaldoFinal { get; set; }
}

public class SimulacionResultado
{
    public double MontoCredito { get; set; }
    public double EnganchePct { get; set; }
    public double TasaBase { get; set; }
    public double TasaBonificada { get; set; }
    public double DescuentoTasa { get; set; }
    public double Mensualidad { get; set; }
    public double MensualidadSinBonificacion { get; set; }
    public double AhorroMensual { get; set; }
    public double AhorroTotal { get; set; }
    public double TotalIntereses { get; set; }
    public double Cat { get; set; }
    public double CapacidadPagoPct { get; set; }
    public bool CumpleCapacidad40 { get; set; }

    private List<BonificacionAplicada> _bonificaciones = new();
    private List<RenglonAmortizacion> _tabla = new();
    private List<string> _errores = new();

    public List<BonificacionAplicada> BonificacionesAplicadas
    {
        get => _bonificaciones;
        set => _bonificaciones = value ?? new();
    }

    public List<RenglonAmortizacion> TablaAmortizacion
    {
        get => _tabla;
        set => _tabla = value ?? new();
    }

    public List<string> Errores
    {
        get => _errores;
        set => _errores = value ?? new();
    }
}

// ------------------------------------------------------------- Expedientes

public class SolicitanteDto
{
    public string Nombre { get; set; } = "";
    public string Curp { get; set; } = "";
    public string Rfc { get; set; } = "";
    public string Nss { get; set; } = "";
    public string TipoIngreso { get; set; } = "ASALARIADO";
    public double IngresoMensual { get; set; }
    public string Empresa { get; set; } = "";
    public string Puesto { get; set; } = "";
    public string FechaIngreso { get; set; } = "";
    public int AntiguedadAnios { get; set; }
    public string Domicilio { get; set; } = "";
    public bool Mancomunado { get; set; }
    public bool AutorizacionBuro { get; set; }
    public string ComprobanteDomicilioFecha { get; set; } = "";
    // Campos que solo devuelve el backend:
    public string? RiesgoBuro { get; set; }
    public int? ScoreBuro { get; set; }
}

public class InmuebleDto
{
    public string Domicilio { get; set; } = "";
    public double Valor { get; set; }
    public string Tipo { get; set; } = "NUEVO";
    public string TipoCredito { get; set; } = "BANCARIO";
}

public class DocumentoDto
{
    public string Bloque { get; set; } = "";
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public bool Obligatorio { get; set; }
    public bool Entregado { get; set; }
    public bool Vigente { get; set; }
    public string? FechaEntrega { get; set; }
    public string? Observaciones { get; set; }
}

/// <summary>Body de PATCH /expedientes/{id}/documentos/{clave} (todos opcionales).</summary>
public class DocumentoPatch
{
    public bool? Entregado { get; set; }
    public bool? Vigente { get; set; }
    public string? FechaEntrega { get; set; }
    public string? Observaciones { get; set; }
}

public class CrearExpedienteRequest
{
    public SolicitanteDto Solicitante { get; set; } = new();
    public InmuebleDto Inmueble { get; set; } = new();
}

public class HistorialItem
{
    public string Fecha { get; set; } = "";
    public string Estado { get; set; } = "";
    public string Accion { get; set; } = "";
    public string Responsable { get; set; } = "";
    public string Comentario { get; set; } = "";
}

public class ExpedienteResumen
{
    public string Id { get; set; } = "";
    public string Estado { get; set; } = "";
    public string SolicitanteNombre { get; set; } = "";
    public string Curp { get; set; } = "";
    public double ValorInmueble { get; set; }
    public string FechaCreacion { get; set; } = "";
    public bool DocumentosCompletos { get; set; }
    public string? Dictamen { get; set; }
}

public class ExpedienteDto
{
    public string Id { get; set; } = "";
    public string Estado { get; set; } = "";
    public string FechaCreacion { get; set; } = "";
    public SolicitanteDto? Solicitante { get; set; }
    public InmuebleDto? Inmueble { get; set; }
    public SimulacionResultado? Credito { get; set; }
    public EvaluacionResultado? Evaluacion { get; set; }

    private List<DocumentoDto> _documentos = new();
    private List<HistorialItem> _historial = new();

    public List<DocumentoDto> Documentos
    {
        get => _documentos;
        set => _documentos = value ?? new();
    }

    public List<HistorialItem> Historial
    {
        get => _historial;
        set => _historial = value ?? new();
    }
}

// ------------------------------------------------------------- Evaluación

public class DocumentacionInfo
{
    public int Obligatorios { get; set; }
    public int Entregados { get; set; }
    public bool Completo { get; set; }

    private List<string> _faltantes = new();

    public List<string> Faltantes
    {
        get => _faltantes;
        set => _faltantes = value ?? new();
    }
}

public class SolvenciaInfo
{
    public double CapacidadPagoPct { get; set; }
    public bool CumpleCapacidad40 { get; set; }
    public double EnganchePct { get; set; }
    public bool CumpleEnganche { get; set; }
    public int ScoreBuro { get; set; }
    public string RiesgoBuro { get; set; } = "";
    public bool CumpleAntiguedad { get; set; }
    public int MinAntiguedadAnios { get; set; }
}

public class EvaluacionResultado
{
    public KycResultado? Kyc { get; set; }
    public DocumentacionInfo? Documentacion { get; set; }
    public SolvenciaInfo? Solvencia { get; set; }
    public string Dictamen { get; set; } = "";

    private List<string> _motivos = new();

    public List<string> Motivos
    {
        get => _motivos;
        set => _motivos = value ?? new();
    }
}

// ------------------------------------------------------------ Transiciones

public class TransicionRequest
{
    public string Accion { get; set; } = "AVANZAR";
    public string Responsable { get; set; } = "";
    public string Comentario { get; set; } = "";
}
