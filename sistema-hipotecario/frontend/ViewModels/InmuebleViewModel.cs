using System.Collections.ObjectModel;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>Agrupación de documentos por bloque (1_SOLICITANTE, 2_INMUEBLE, ...).</summary>
public class GrupoDocumentos
{
    public string Bloque { get; init; } = "";
    public string Titulo { get; init; } = "";
    public ObservableCollection<DocumentoItem> Documentos { get; } = new();
}

/// <summary>Paso 2 — Inmueble, creación del expediente y checklist documental.</summary>
public class InmuebleViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly WizardViewModel _wizard;

    private string _domicilio = "";
    private string _valorTexto = "";
    private string _tipo = "NUEVO";
    private string _tipoCredito = "BANCARIO";
    private string _responsable = "Capturista";
    private string? _mensajeError;
    private string? _mensajeOk;
    private string? _mensajeInfo;
    private bool _creando;

    public InmuebleViewModel(MainViewModel main, WizardViewModel wizard)
    {
        _main = main;
        _wizard = wizard;
        CrearExpedienteCommand = new AsyncRelayCommand(CrearExpedienteAsync);
        GuardarYAvanzarCommand = new AsyncRelayCommand(GuardarYAvanzarAsync);
    }

    public AsyncRelayCommand CrearExpedienteCommand { get; }
    public AsyncRelayCommand GuardarYAvanzarCommand { get; }

    public string[] TiposInmueble { get; } = { "NUEVO", "USADO", "CONSTRUCCION" };

    public string[] TiposCredito { get; } =
        { "BANCARIO", "INFONAVIT", "FOVISSSTE", "ISSFAM", "COMBINADO" };

    // ------------------------------------------------------------- campos

    public string Domicilio
    {
        get => _domicilio;
        set => SetProperty(ref _domicilio, value);
    }

    public string ValorTexto
    {
        get => _valorTexto;
        set
        {
            if (SetProperty(ref _valorTexto, value))
            {
                Raise(nameof(ValorFormateado));
                Raise(nameof(ValorValido));
            }
        }
    }

    public string ValorFormateado =>
        string.IsNullOrWhiteSpace(ValorTexto)
            ? ""
            : $"{Fmt.Dinero(Fmt.ParseDinero(ValorTexto))} MXN";

    public bool ValorValido => Fmt.ParseDinero(ValorTexto) > 0;

    public string Tipo
    {
        get => _tipo;
        set => SetProperty(ref _tipo, value);
    }

    public string TipoCredito
    {
        get => _tipoCredito;
        set => SetProperty(ref _tipoCredito, value);
    }

    public string Responsable
    {
        get => _responsable;
        set => SetProperty(ref _responsable, value);
    }

    public bool Creando
    {
        get => _creando;
        private set => SetProperty(ref _creando, value);
    }

    // ------------------------------------------------------------- mensajes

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

    public string? MensajeInfo
    {
        get => _mensajeInfo;
        private set
        {
            if (SetProperty(ref _mensajeInfo, value))
                Raise(nameof(HayMensajeInfo));
        }
    }

    public bool HayMensajeError => !string.IsNullOrEmpty(MensajeError);
    public bool HayMensajeOk => !string.IsNullOrEmpty(MensajeOk);
    public bool HayMensajeInfo => !string.IsNullOrEmpty(MensajeInfo);

    // ---------------------------------------------------------- documentos

    public ObservableCollection<GrupoDocumentos> Grupos { get; } = new();

    public bool HayDocumentos => Grupos.Sum(g => g.Documentos.Count) > 0;

    public string DocumentosResumen
    {
        get
        {
            var todos = Grupos.SelectMany(g => g.Documentos).ToList();
            if (todos.Count == 0) return "Sin documentos";
            var entregados = todos.Count(d => d.Entregado);
            var obligatorios = todos.Where(d => d.Obligatorio).ToList();
            var obligEntregados = obligatorios.Count(d => d.Entregado);
            return $"{entregados}/{todos.Count} entregados · obligatorios {obligEntregados}/{obligatorios.Count}";
        }
    }

    private void NotificarDocumentos()
    {
        Raise(nameof(HayDocumentos));
        Raise(nameof(DocumentosResumen));
    }

    /// <summary>Construye el checklist agrupado a partir del expediente.</summary>
    public void CargarDocumentos(ExpedienteDto expediente)
    {
        Grupos.Clear();

        foreach (var grupo in expediente.Documentos.GroupBy(d => d.Bloque))
        {
            var item = new GrupoDocumentos
            {
                Bloque = grupo.Key,
                Titulo = TituloBloque(grupo.Key)
            };

            foreach (var doc in grupo)
            {
                var detalle = DocumentoItem.De(doc);
                // refresca el contador «X/19 entregados» en cada cambio de checkbox
                detalle.Cambio += NotificarDocumentos;
                item.Documentos.Add(detalle);
            }

            Grupos.Add(item);
        }

        NotificarDocumentos();
    }

    private static string TituloBloque(string bloque) => bloque switch
    {
        "1_SOLICITANTE" => "1 · Solicitante",
        "2_INMUEBLE" => "2 · Inmueble",
        "3_LEGAL" => "3 · Legal",
        "4_ORGANISMOS" => "4 · Organismos (opcional)",
        _ => bloque
    };

    // ------------------------------------------------------- ciclo del paso

    /// <summary>Se ejecuta al entrar al paso 2.</summary>
    public async Task AlEntrarAsync()
    {
        if (_wizard.Expediente == null)
        {
            await IntentarCrearAsync(silencioso: true);
            return;
        }

        await RefrescarAsync();
    }

    /// <summary>El wizard avisa cuando cambia el expediente compartido.</summary>
    public void SincronizarExpediente()
    {
        if (_wizard.Expediente != null && Grupos.Count == 0)
            CargarDocumentos(_wizard.Expediente);

        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
    }

    public bool HayExpediente => _wizard.Expediente != null;
    public string ExpedienteIdTexto => _wizard.ExpedienteIdTexto;

    private async Task RefrescarAsync()
    {
        var id = _wizard.Expediente?.Id;
        if (id == null) return;

        try
        {
            var exp = await _main.Api.GetAsync<ExpedienteDto>($"/expedientes/{id}");
            _wizard.CargarExpediente(exp);
            CargarDocumentos(exp);
            _main.RegistrarExito();
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            if (!ex.SinConexion)
                MensajeError = ex.Message;
        }
    }

    // ------------------------------------------------------------ creación

    private async Task CrearExpedienteAsync()
    {
        MensajeError = null;
        MensajeOk = null;
        await IntentarCrearAsync(silencioso: false);
    }

    /// <summary>POST /expedientes si aún no existe. Devuelve true si ya hay expediente.</summary>
    private async Task<bool> IntentarCrearAsync(bool silencioso)
    {
        if (_wizard.Expediente != null)
            return true;

        if (!ValorValido || string.IsNullOrWhiteSpace(Domicilio))
        {
            MensajeInfo = "Capture el domicilio y el valor del inmueble (mayor a 0) y pulse «Crear expediente».";
            if (!silencioso)
            {
                MensajeError = "El valor del inmueble debe ser mayor a 0 y se requiere el domicilio.";
                MensajeInfo = null;
            }
            return false;
        }

        Creando = true;
        try
        {
            var solicitud = new CrearExpedienteRequest
            {
                Solicitante = _wizard.Solicitante.AConstruir(),
                Inmueble = AConstruirInmueble()
            };

            var expediente = await _main.Api.PostAsync<ExpedienteDto>("/expedientes", solicitud);
            _wizard.CargarExpediente(expediente);
            CargarDocumentos(expediente);
            _main.RegistrarExito();

            MensajeOk = $"Expediente {expediente.Id} creado en estado {expediente.Estado}.";
            MensajeInfo = null;
            return true;
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo crear el expediente: {ex.Message}";
            return false;
        }
        finally
        {
            Creando = false;
        }
    }

    // ------------------------------------------------------ guardar/avanzar

    private async Task GuardarYAvanzarAsync()
    {
        MensajeError = null;
        MensajeOk = null;

        if (!await IntentarCrearAsync(silencioso: false))
            return;

        var expediente = _wizard.Expediente;
        if (expediente == null) return;

        // 1) PATCH de cada documento modificado.
        var cambiados = Grupos.SelectMany(g => g.Documentos)
            .Where(d => d.Modificado)
            .ToList();

        foreach (var doc in cambiados)
        {
            try
            {
                var actualizado = await _main.Api.PatchAsync<ExpedienteDto>(
                    $"/expedientes/{expediente.Id}/documentos/{doc.Clave}",
                    doc.AParchear());

                doc.Modificado = false;
                _wizard.CargarExpediente(actualizado);
                _main.RegistrarExito();
            }
            catch (ApiException ex)
            {
                _main.RegistrarError(ex);
                MensajeError = $"No se pudo guardar el documento «{doc.Nombre}»: {ex.Message}";
                return;
            }
        }

        // 2) Transición AVANZAR con responsable.
        try
        {
            var responsable = string.IsNullOrWhiteSpace(Responsable) ? "Capturista" : Responsable.Trim();
            var resultante = await _main.Api.PostAsync<ExpedienteDto>(
                $"/expedientes/{expediente.Id}/transiciones",
                new TransicionRequest { Accion = "AVANZAR", Responsable = responsable, Comentario = "" });

            _wizard.CargarExpediente(resultante);
            _main.RegistrarExito();
            MensajeOk = cambiados.Count > 0
                ? $"{cambiados.Count} documento(s) guardado(s). Estado actual: {resultante.Estado}."
                : $"Avance registrado. Estado actual: {resultante.Estado}.";

            _wizard.AlcanzarPaso(3);
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo avanzar de etapa: {ex.Message}";
        }
    }

    // --------------------------------------------------------------- datos

    public InmuebleDto AConstruirInmueble() => new()
    {
        Domicilio = Domicilio.Trim(),
        Valor = Fmt.ParseDinero(ValorTexto),
        Tipo = Tipo,
        TipoCredito = TipoCredito
    };

    public void Reiniciar()
    {
        Domicilio = "";
        ValorTexto = "";
        Tipo = "NUEVO";
        TipoCredito = "BANCARIO";
        Responsable = "Capturista";
        MensajeError = null;
        MensajeOk = null;
        MensajeInfo = null;
        Grupos.Clear();
        NotificarDocumentos();
        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
    }
}
