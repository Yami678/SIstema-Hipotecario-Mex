using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>Paso 5 — Evaluación del expediente y transiciones HITL.</summary>
public class EvaluacionViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly WizardViewModel _wizard;

    private EvaluacionResultado? _evaluacion;
    private string _responsable = "";
    private string _comentario = "";
    private string? _mensajeError;
    private string? _mensajeOk;
    private bool _evaluando;

    public EvaluacionViewModel(MainViewModel main, WizardViewModel wizard)
    {
        _main = main;
        _wizard = wizard;

        EvaluarCommand = new AsyncRelayCommand(EvaluarAsync, () => !Evaluando);
        AvanzarCommand = new AsyncRelayCommand(() => TransicionAsync("AVANZAR"));
        RechazarCommand = new AsyncRelayCommand(() => TransicionAsync("RECHAZAR"));
        AprobarHitlCommand = new AsyncRelayCommand(() => TransicionAsync("APROBAR_HITL"));
    }

    public AsyncRelayCommand EvaluarCommand { get; }
    public AsyncRelayCommand AvanzarCommand { get; }
    public AsyncRelayCommand RechazarCommand { get; }
    public AsyncRelayCommand AprobarHitlCommand { get; }

    public bool Evaluando
    {
        get => _evaluando;
        private set => SetProperty(ref _evaluando, value);
    }

    public bool HayExpediente => _wizard.Expediente != null;
    public string ExpedienteIdTexto => _wizard.ExpedienteIdTexto;
    public string EstadoTexto => _wizard.EstadoChipTexto;

    // ---------------------------------------------------------- evaluación

    public EvaluacionResultado? Evaluacion
    {
        get => _evaluacion;
        private set
        {
            if (SetProperty(ref _evaluacion, value))
            {
                Raise(nameof(HayEvaluacion));
                Raise(nameof(DictamenTexto));
                Raise(nameof(EsPrecalificado));
                Raise(nameof(EsObservado));
                Raise(nameof(EsRechazado));
                Raise(nameof(Motivos));
                Raise(nameof(Kyc));
                Raise(nameof(HayKyc));
                Raise(nameof(KycOk));
                Raise(nameof(KycHayErrores));
                Raise(nameof(KycHayAdvertencias));
                Raise(nameof(Documentacion));
                Raise(nameof(HayDocumentacion));
                Raise(nameof(DocumentacionCompleto));
                Raise(nameof(Solvencia));
                Raise(nameof(HaySolvencia));
                Raise(nameof(Faltantes));
                Raise(nameof(HayFaltantes));
                Raise(nameof(DocumentacionResumen));
            }
        }
    }

    public bool HayEvaluacion => Evaluacion != null;

    public string DictamenTexto => Evaluacion?.Dictamen ?? "";

    public bool EsPrecalificado => Evaluacion?.Dictamen == "PRECALIFICADO";
    public bool EsObservado => Evaluacion?.Dictamen == "OBSERVADO";
    public bool EsRechazado => Evaluacion?.Dictamen == "RECHAZADO";

    public IReadOnlyList<string> Motivos =>
        Evaluacion?.Motivos ?? (IReadOnlyList<string>)Array.Empty<string>();

    public bool HayMotivos => Motivos.Count > 0;

    public KycResultado? Kyc => Evaluacion?.Kyc;
    public bool HayKyc => Kyc != null;
    public bool KycOk => Kyc != null && Kyc.Errores.Count == 0;
    public bool KycHayErrores => Kyc != null && Kyc.Errores.Count > 0;
    public bool KycHayAdvertencias => Kyc != null && Kyc.Advertencias.Count > 0;

    public DocumentacionInfo? Documentacion => Evaluacion?.Documentacion;
    public bool HayDocumentacion => Documentacion != null;
    public bool DocumentacionCompleto => Documentacion?.Completo == true;

    public SolvenciaInfo? Solvencia => Evaluacion?.Solvencia;
    public bool HaySolvencia => Solvencia != null;

    /// <summary>Claves faltantes traducidas a nombre de documento cuando es posible.</summary>
    public IReadOnlyList<string> Faltantes
    {
        get
        {
            var faltantes = Documentacion?.Faltantes;
            if (faltantes == null || faltantes.Count == 0)
                return Array.Empty<string>();

            var catalogo = _wizard.Expediente?.Documentos
                .ToDictionary(d => d.Clave, d => d.Nombre, StringComparer.OrdinalIgnoreCase);

            return faltantes
                .Select(c => catalogo != null && catalogo.TryGetValue(c, out var nombre)
                    ? nombre
                    : c.Replace('_', ' '))
                .ToList();
        }
    }

    public bool HayFaltantes => Faltantes.Count > 0;

    public string DocumentacionResumen
    {
        get
        {
            if (Documentacion == null) return "";
            return Documentacion.Completo
                ? $"Documentación completa ({Documentacion.Entregados}/{Documentacion.Obligatorios} obligatorios)"
                : $"Faltan {Documentacion.Obligatorios - Documentacion.Entregados} de {Documentacion.Obligatorios} obligatorios";
        }
    }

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

    // --------------------------------------------------------------- acciones

    /// <summary>Se ejecuta al entrar al paso 5.</summary>
    public async Task AlEntrarAsync()
    {
        SincronizarExpediente();
        if (Evaluacion == null && _wizard.Expediente != null)
            await RefrescarExpedienteAsync();
    }

    /// <summary>Adopta la evaluación del expediente si existe y aún no se tiene local.</summary>
    public void SincronizarExpediente()
    {
        var exp = _wizard.Expediente;
        if (exp?.Evaluacion != null && Evaluacion == null)
            Evaluacion = exp.Evaluacion;

        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
        Raise(nameof(EstadoTexto));
    }

    private async Task RefrescarExpedienteAsync()
    {
        var id = _wizard.Expediente?.Id;
        if (id == null) return;

        try
        {
            var exp = await _main.Api.GetAsync<ExpedienteDto>($"/expedientes/{id}");
            _wizard.CargarExpediente(exp);
            if (exp.Evaluacion != null)
                Evaluacion = exp.Evaluacion;
            _main.RegistrarExito();
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            if (!ex.SinConexion)
                MensajeError = ex.Message;
        }
    }

    private async Task EvaluarAsync()
    {
        MensajeError = null;
        MensajeOk = null;

        var id = _wizard.Expediente?.Id;
        if (id == null)
        {
            MensajeError = "No hay expediente para evaluar.";
            return;
        }

        Evaluando = true;
        try
        {
            var resultado = await _main.Api.PostAsync<EvaluacionResultado>(
                $"/expedientes/{id}/evaluar", null);

            Evaluacion = resultado;
            MensajeOk = $"Dictamen: {resultado.Dictamen}.";
            _main.RegistrarExito();

            // El backend movió el expediente a EVALUACION: refresca el chip de estado.
            await RefrescarExpedienteAsync();
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo evaluar: {ex.Message}";
        }
        finally
        {
            Evaluando = false;
        }
    }

    private async Task TransicionAsync(string accion)
    {
        MensajeError = null;
        MensajeOk = null;

        var id = _wizard.Expediente?.Id;
        if (id == null)
        {
            MensajeError = "No hay expediente para transicionar.";
            return;
        }

        // Principio HITL: firma humana obligatoria.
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

            _wizard.CargarExpediente(expediente);
            _main.RegistrarExito();
            MensajeOk = $"Transición {accion} aplicada por {Responsable.Trim()}. Estado actual: {expediente.Estado}.";
            Raise(nameof(EstadoTexto));
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            MensajeError = ex.SinConexion
                ? ApiClient.MensajeConexion()
                : $"No se pudo aplicar la transición: {ex.Message}";
        }
    }

    public void Reiniciar()
    {
        Evaluacion = null;
        Responsable = "";
        Comentario = "";
        MensajeError = null;
        MensajeOk = null;
        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
        Raise(nameof(EstadoTexto));
    }
}
