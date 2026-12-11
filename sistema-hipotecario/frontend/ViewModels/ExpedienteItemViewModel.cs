using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;

namespace SistemaHipotecario.ViewModels;

/// <summary>Fila de la lista de expedientes (GET /expedientes).</summary>
public class ExpedienteItemViewModel
{
    public ExpedienteItemViewModel(ExpedienteResumen resumen)
    {
        Id = resumen.Id;
        Nombre = string.IsNullOrWhiteSpace(resumen.SolicitanteNombre) ? "(sin nombre)" : resumen.SolicitanteNombre;
        Estado = resumen.Estado;
        Curp = resumen.Curp;
        ValorTexto = resumen.ValorInmueble > 0 ? Fmt.Dinero(resumen.ValorInmueble) : "—";
        FechaTexto = Fmt.FechaHora(resumen.FechaCreacion);
        DocumentosTexto = resumen.DocumentosCompletos ? "Documentación completa" : "Documentación incompleta";
        DictamenTexto = resumen.Dictamen ?? "";
        EsPrecalificado = resumen.Dictamen == "PRECALIFICADO";
        EsObservado = resumen.Dictamen == "OBSERVADO";
        EsRechazado = resumen.Dictamen == "RECHAZADO";
    }

    public string Id { get; }
    public string Nombre { get; }
    public string Estado { get; }
    public string Curp { get; }
    public string ValorTexto { get; }
    public string FechaTexto { get; }
    public string DocumentosTexto { get; }
    public string DictamenTexto { get; }
    public bool EsPrecalificado { get; }
    public bool EsObservado { get; }
    public bool EsRechazado { get; }
}

/// <summary>Renglón del historial HITL con la fecha ya formateada.</summary>
public class HistorialItemViewModel
{
    public HistorialItemViewModel(HistorialItem item)
    {
        FechaTexto = Fmt.FechaHora(item.Fecha);
        Estado = item.Estado;
        Accion = item.Accion;
        Responsable = string.IsNullOrWhiteSpace(item.Responsable) ? "—" : item.Responsable;
        Comentario = string.IsNullOrWhiteSpace(item.Comentario) ? "—" : item.Comentario;
    }

    public string FechaTexto { get; }
    public string Estado { get; }
    public string Accion { get; }
    public string Responsable { get; }
    public string Comentario { get; }
}
