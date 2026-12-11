using System.Collections.ObjectModel;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>
/// Vista secundaria: listado de expedientes, detalle (datos, documentos,
/// evaluación, historial HITL) y botones de transición.
/// </summary>
public class ExpedientesViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    private ExpedienteItemViewModel? _seleccionado;
    private ExpedienteDto? _detalle;
    private bool _cargando;
    private bool _cargandoDetalle;
    private string? _mensajeError;
    private string? _mensajeOk;
    private string _responsable = "";
    private string _comentario = "";

    public ExpedientesViewModel(MainViewModel main)
    {
        _main = main;
        CargarCommand = new AsyncRelayCommand(CargarAsync);
        SembrarCommand = new AsyncRelayCommand(SembrarAsync);
        EvaluarCommand = new AsyncRelayCommand(EvaluarAsync);
        AvanzarCommand = new AsyncRelayCommand(() => TransicionAsync("AVANZAR"));
        RechazarCommand = new AsyncRelayCommand(() => TransicionAsync("RECHAZAR"));
        AprobarHitlCommand = new AsyncRelayCommand(() => TransicionAsync("APROBAR_HITL"));
    }

    public AsyncRelayCommand CargarCommand { get; }
    public AsyncRelayCommand SembrarCommand { get; }
    public AsyncRelayCommand EvaluarCommand { get; }
    public AsyncRelayCommand AvanzarCommand { get; }
    public AsyncRelayCommand RechazarCommand { get; }
    public AsyncRelayCommand AprobarHitlCommand { get; }

    public ObservableCollection<ExpedienteItemViewModel> Items { get; } = new();

    public ObservableCollection<GrupoDocumentos> DetalleGrupos { get; } = new();

    public ObservableCollection<HistorialItemViewModel> Historial { get; } = new();

    public bool HayHistorial => Historial.Count > 0;

    // ------------------------------------------------------------ selección

    public ExpedienteItemViewModel? Seleccionado
    {
        get => _seleccionado;
        set
        {
            if (SetProperty(ref _seleccionado, value))
            {
                Raise(nameof(HaySeleccion));
                if (value != null)
                    _ = CargarDetalleAsync(value.Id);
            }
        }
    }

    public bool HaySeleccion => _seleccionado != null;

    // -------------------------------------------------------------- detalle

    public ExpedienteDto? Detalle
    {
        get => _detalle;
        private set
        {
            if (SetProperty(ref _detalle, value))
            {
                Raise(nameof(HayDetalle));
                Raise(nameof(DetalleId));
                Raise(nameof(DetalleEstado));
                Raise(nameof(DetalleFecha));
                Raise(nameof(Solicitante));
            }
        }
    }

    public bool HayDetalle => Detalle != null;
    public string DetalleId => Detalle?.Id ?? "";
    public string DetalleEstado => Detalle?.Estado ?? "";
    public string DetalleFecha => Fmt.FechaHora(Detalle?.FechaCreacion);

    public SolicitanteDto? Solicitante => Detalle?.Solicitante;
    public InmuebleDto? Inmueble => Detalle?.Inmueble;
    public bool HaySolicitante => Solicitante != null;

    public string SolicitanteResumen
    {
        get
        {
            var s = Solicitante;
            if (s == null) return "";
            return $"{s.Nombre} · CURP {s.Curp} · RFC {s.Rfc} · NSS {s.Nss}";
        }
    }

    public string IngresosResumen
    {
        get
        {
            var s = Solicitante;
            if (s == null) return "";
            return $"{s.TipoIngreso} · {Fmt.Dinero(s.IngresoMensual)} al mes · " +
                   $"{s.Empresa} · antigüedad {s.AntiguedadAnios} años";
        }
    }

    public string DomiciliosResumen
    {
        get
        {
            var s = Solicitante;
            var i = Inmueble;
            var partes = new List<string>();
            if (s != null && !string.IsNullOrWhiteSpace(s.Domicilio))
                partes.Add("Solicitante: " + s.Domicilio);
            if (i != null && !string.IsNullOrWhiteSpace(i.Domicilio))
                partes.Add("Inmueble: " + i.Domicilio);
            return string.Join("  |  ", partes);
        }
    }

    public string InmuebleResumen
    {
        get
        {
            var i = Inmueble;
            if (i == null) return "";
            return $"{Fmt.Dinero(i.Valor)} · {i.Tipo} · crédito {i.TipoCredito}";
        }
    }

    // ---------------------------------------------------------- evaluación

    public bool HayEvaluacion => Detalle?.Evaluacion != null;
    public bool SinEvaluacion => Detalle != null && Detalle.Evaluacion == null;

    public string DictamenTexto => Detalle?.Evaluacion?.Dictamen ?? "";
    public bool EsPrecalificado => DictamenTexto == "PRECALIFICADO";
    public bool EsObservado => DictamenTexto == "OBSERVADO";
    public bool EsRechazado => DictamenTexto == "RECHAZADO";

    public IReadOnlyList<string> Motivos =>
        Detalle?.Evaluacion?.Motivos ?? (IReadOnlyList<string>)Array.Empty<string>();

    public bool HayMotivos => Motivos.Count > 0;

    public bool HayKyc => Detalle?.Evaluacion?.Kyc != null;
    public KycResultado? Kyc => Detalle?.Evaluacion?.Kyc;

    public bool HayDocumentacion => Detalle?.Evaluacion?.Documentacion != null;
    public DocumentacionInfo? Documentacion => Detalle?.Evaluacion?.Documentacion;

    public bool HaySolvencia => Detalle?.Evaluacion?.Solvencia != null;
    public SolvenciaInfo? Solvencia => Detalle?.Evaluacion?.Solvencia;

    public IReadOnlyList<string> Faltantes
    {
        get
        {
            var faltantes = Documentacion?.Faltantes;
            if (faltantes == null || faltantes.Count == 0)
                return Array.Empty<string>();

            var catalogo = Detalle?.Documentos
                .ToDictionary(d => d.Clave, d => d.Nombre, StringComparer.OrdinalIgnoreCase);

            return faltantes
                .Select(c => catalogo != null && catalogo.TryGetValue(c, out var nombre)
                    ? nombre
                    : c.Replace('_', ' '))
                .ToList();
        }
    }

    public bool HayFaltantes => Faltantes.Count > 0;

    // --------------------------------------------------------- transiciones

    public string Responsable
    {
        get => _responsable;
        set => SetProperty(ref _responsable, value);
    }

    public string Comentario
    {
        get => _comentario;
        set => SetProperty(ref _comentario, value);
    }

    // ------------------------------------------------------------- mensajes

    public bool Cargando
    {
        get => _cargando;
        private set => SetProperty(ref _cargando, value);
    }

    public bool CargandoDetalle
    {
        get => _cargandoDetalle;
        private set => SetProperty(ref _cargandoDetalle, value);
    }

    public string? MensajeError
    {
        get => _mensajeError;
        private set
        {
            if (SetProperty(ref _mensajeError, value))
                Raise(nameof(HayMensajeError));
        }
    }

    public string? MensajeOk
    {
        get => _mensajeOk;
        private set
        {
            if (SetProperty(ref _mensajeOk, value))
                Raise(nameof(HayMensajeOk));
        }
    }

    public bool HayMensajeError => !string.IsNullOrEmpty(MensajeError);
    public bool HayMensajeOk => !string.IsNullOrEmpty(MensajeOk);

    private void NotificarDetalle()
    {
        Raise(nameof(HayDetalle));
        Raise(nameof(DetalleId));
        Raise(nameof(DetalleEstado));
        Raise(nameof(DetalleFecha));
        Raise(nameof(Solicitante));
        Raise(nameof(Inmueble));
        Raise(nameof(HaySolicitante));
        Raise(nameof(SolicitanteResumen));
        Raise(nameof(IngresosResumen));
        Raise(nameof(DomiciliosResumen));
        Raise(nameof(InmuebleResumen));
        Raise(nameof(HayEvaluacion));
        Raise(nameof(SinEvaluacion));
        Raise(nameof(DictamenTexto));
        Raise(nameof(EsPrecalificado));
        Raise(nameof(EsObservado));
        Raise(nameof(EsRechazado));
        Raise(nameof(Motivos));
        Raise(nameof(HayMotivos));
        Raise(nameof(HayKyc));
        Raise(nameof(Kyc));
        Raise(nameof(HayDocumentacion));
        Raise(nameof(Documentacion));
        Raise(nameof(HaySolvencia));
        Raise(nameof(Solvencia));
        Raise(nameof(Faltantes));
        Raise(nameof(HayFaltantes));
    }

    // --------------------------------------------------------------- carga

    public async Task CargarAsync()
    {
        Cargando = true;
        MensajeError = null;
        try
        {
            var lista = await _main.Api.GetAsync<List<ExpedienteResumen>>("/expedientes");
            _main.RegistrarExito();

            Items.Clear();
            foreach (var item in lista)
                Items.Add(new ExpedienteItemViewModel(item));

            if (_seleccionado != null && Items.All(i => i.Id != _seleccionado.Id))
                Seleccionado = null;
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo cargar la lista: {ex.Message}";
        }
        finally
        {
            Cargando = false;
        }
    }

    private async Task CargarDetalleAsync(string id)
    {
        CargandoDetalle = true;
        MensajeError = null;
        try
        {
            var expediente = await _main.Api.GetAsync<ExpedienteDto>($"/expedientes/{id}");
            _main.RegistrarExito();
            AsignarDetalle(expediente);
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo cargar el expediente: {ex.Message}";
        }
        finally
        {
            CargandoDetalle = false;
        }
    }

    private void AsignarDetalle(ExpedienteDto expediente)
    {
        Detalle = expediente;
        CargarGruposDocumento(expediente);

        Historial.Clear();
        foreach (var item in expediente.Historial)
            Historial.Add(new HistorialItemViewModel(item));
        Raise(nameof(HayHistorial));

        NotificarDetalle();
    }

    private void CargarGruposDocumento(ExpedienteDto expediente)
    {
        foreach (var grupo in DetalleGrupos)
            foreach (var doc in grupo.Documentos)
                doc.Modificado = false;   // descarta cambios no guardados previos

        DetalleGrupos.Clear();

        foreach (var grupo in expediente.Documentos.GroupBy(d => d.Bloque))
        {
            var item = new GrupoDocumentos
            {
                Bloque = grupo.Key,
                Titulo = TituloBloque(grupo.Key)
            };

            foreach (var doc in grupo)
            {
                var wrapper = DocumentoItem.De(doc);
                var captura = wrapper;
                wrapper.Cambio += () => _ = OnDocumentoCambio(captura);
                item.Documentos.Add(wrapper);
            }

            DetalleGrupos.Add(item);
        }
    }

    private static string TituloBloque(string bloque) => bloque switch
    {
        "1_SOLICITANTE" => "1 · Solicitante",
        "2_INMUEBLE" => "2 · Inmueble",
        "3_LEGAL" => "3 · Legal",
        "4_ORGANISMOS" => "4 · Organismos (opcional)",
        _ => bloque
    };

    /// <summary>Guarda el cambio de checkbox del detalle (PATCH inmediato).</summary>
    private async Task OnDocumentoCambio(DocumentoItem doc)
    {
        var id = Detalle?.Id;
        if (id == null) return;

        try
        {
            var actualizado = await _main.Api.PatchAsync<ExpedienteDto>(
                $"/expedientes/{id}/documentos/{doc.Clave}",
                doc.AParchear());

            doc.Modificado = false;
            _main.RegistrarExito();

            // Actualiza estado y faltantes sin pisar los checks visibles.
            Detalle!.Documentos = actualizado.Documentos;
            Detalle.Estado = actualizado.Estado;
            Raise(nameof(DetalleEstado));
            Raise(nameof(Faltantes));
            Raise(nameof(HayFaltantes));
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo guardar el documento: {ex.Message}";
        }
    }

    // -------------------------------------------------------------- acciones

    private async Task SembrarAsync()
    {
        MensajeError = null;
        MensajeOk = null;
        try
        {
            var resultado = await _main.Api.PostAsync<Dictionary<string, int>>("/sembrar", null);
            _main.RegistrarExito();
            var n = resultado.TryGetValue("expedientes", out var total) ? total : 0;
            MensajeOk = $"Datos de demo sembrados: {n} expediente(s).";
            await CargarAsync();
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo sembrar: {ex.Message}";
        }
    }

    private async Task EvaluarAsync()
    {
        MensajeError = null;
        MensajeOk = null;

        var id = Detalle?.Id;
        if (id == null)
        {
            MensajeError = "Selecciona un expediente para evaluar.";
            return;
        }

        try
        {
            var evaluacion = await _main.Api.PostAsync<EvaluacionResultado>(
                $"/expedientes/{id}/evaluar", null);

            _main.RegistrarExito();
            Detalle!.Evaluacion = evaluacion;
            NotificarDetalle();
            MensajeOk = $"Dictamen: {evaluacion.Dictamen}.";

            await RefrescarTrasCambioAsync(id);
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo evaluar: {ex.Message}";
        }
    }

    private async Task TransicionAsync(string accion)
    {
        MensajeError = null;
        MensajeOk = null;

        var id = Detalle?.Id;
        if (id == null)
        {
            MensajeError = "Selecciona un expediente.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Responsable))
        {
            MensajeError = "Principio HITL: se requiere firma de un responsable";
            return;
        }

        try
        {
            var expediente = await _main.Api.PostAsync<ExpedienteDto>(
                $"/expedientes/{id}/transiciones",
                new TransicionRequest
                {
                    Accion = accion,
                    Responsable = Responsable.Trim(),
                    Comentario = Comentario.Trim()
                });

            _main.RegistrarExito();
            AsignarDetalle(expediente);
            MensajeOk = $"Transición {accion} aplicada por {Responsable.Trim()}. Estado actual: {expediente.Estado}.";
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo aplicar la transición: {ex.Message}";
        }
    }

    private async Task RefrescarTrasCambioAsync(string id)
    {
        try
        {
            var expediente = await _main.Api.GetAsync<ExpedienteDto>($"/expedientes/{id}");
            _main.RegistrarExito();
            AsignarDetalle(expediente);
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
        }
    }
}
