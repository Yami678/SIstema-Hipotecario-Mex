using System.Collections.ObjectModel;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>Bonificación del catálogo con su descuento en puntos porcentuales.</summary>
public class BonificacionItem : ObservableObject
{
    private bool _activa;

    public BonificacionItem(string clave, string nombre, double descuento)
    {
        Clave = clave;
        Nombre = nombre;
        Descuento = descuento;
    }

    public string Clave { get; }
    public string Nombre { get; }
    public double Descuento { get; }

    public string DescuentoTexto => $"−{Fmt.Num(Descuento, 2)} pts";

    public bool Activa
    {
        get => _activa;
        set => SetProperty(ref _activa, value);
    }
}

/// <summary>Paso 3 — Simulación de crédito.</summary>
public class SimulacionViewModel : ObservableObject
{
    private static readonly (string Clave, string Nombre, double Descuento)[] Catalogo =
    {
        ("NOMINA", "Nómina en la entidad", 0.25),
        ("SEGURO_VIDA", "Contrata seguro de vida", 0.20),
        ("ENGANCHE_20", "Enganche ≥ 20%", 0.30),
        ("PLAZO_CORTO", "Plazo ≤ 15 años", 0.15),
        ("CLIENTE_EXISTENTE", "Cliente con antigüedad ≥ 2 años", 0.10)
    };

    private static readonly int[] PlazosMeses = { 120, 180, 240, 300, 360 };

    private readonly MainViewModel _main;
    private readonly WizardViewModel _wizard;

    private string _valorTexto = "";
    private string _engancheTexto = "";
    private int _plazoIndex = 2;               // 20 años
    private string _tasaTexto = "10.5";
    private string _tipoTasa = "FIJA";
    private string _ingresoTexto = "";
    private string? _mensajeError;
    private string? _avisoCredito;
    private readonly ObservableCollection<string> _errores = new();

    public SimulacionViewModel(MainViewModel main, WizardViewModel wizard)
    {
        _main = main;
        _wizard = wizard;

        Bonificaciones = new ObservableCollection<BonificacionItem>(
            Catalogo.Select(b => new BonificacionItem(b.Clave, b.Nombre, b.Descuento)));

        SimularCommand = new AsyncRelayCommand(SimularAsync);
    }

    public AsyncRelayCommand SimularCommand { get; }

    public string[] EtiquetasPlazo { get; } =
        { "10 años · 120 meses", "15 años · 180 meses", "20 años · 240 meses",
          "25 años · 300 meses", "30 años · 360 meses" };

    public string[] TiposTasa { get; } = { "FIJA", "VARIABLE" };

    public ObservableCollection<BonificacionItem> Bonificaciones { get; }

    // ------------------------------------------------------------- campos

    public string ValorTexto
    {
        get => _valorTexto;
        set
        {
            if (SetProperty(ref _valorTexto, value))
                ActualizarCalculos();
        }
    }

    public string EngancheTexto
    {
        get => _engancheTexto;
        set
        {
            if (SetProperty(ref _engancheTexto, value))
                ActualizarCalculos();
        }
    }

    public int PlazoIndex
    {
        get => _plazoIndex;
        set
        {
            if (SetProperty(ref _plazoIndex, value))
            {
                Raise(nameof(PlazoMeses));
                Raise(nameof(PlazoTexto));
            }
        }
    }

    public string TasaTexto
    {
        get => _tasaTexto;
        set => SetProperty(ref _tasaTexto, value);
    }

    public string TipoTasa
    {
        get => _tipoTasa;
        set
        {
            if (SetProperty(ref _tipoTasa, value))
            {
                Raise(nameof(EsTasaFija));
                Raise(nameof(EsTasaVariable));
            }
        }
    }

    public bool EsTasaFija
    {
        get => TipoTasa == "FIJA";
        set { if (value) TipoTasa = "FIJA"; }
    }

    public bool EsTasaVariable
    {
        get => TipoTasa == "VARIABLE";
        set { if (value) TipoTasa = "VARIABLE"; }
    }

    public string IngresoTexto
    {
        get => _ingresoTexto;
        set => SetProperty(ref _ingresoTexto, value);
    }

    // -------------------------------------------------------- cálculos vivos

    public int PlazoMeses
    {
        get
        {
            var i = Math.Clamp(PlazoIndex, 0, PlazosMeses.Length - 1);
            return PlazosMeses[i];
        }
    }

    public string PlazoTexto => $"{PlazoMeses} meses";

    public double Valor => Fmt.ParseDinero(ValorTexto);
    public double Enganche => Fmt.ParseDinero(EngancheTexto);

    public double EnganchePct => Valor > 0 ? Enganche / Valor * 100.0 : 0;

    public string EnganchePctTexto => Fmt.Pct(EnganchePct);

    public string ValorFormateado => Valor > 0 ? Fmt.Dinero(Valor) : "";
    public string IngresoFormateado =>
        string.IsNullOrWhiteSpace(IngresoTexto) ? "" : Fmt.Dinero(Fmt.ParseDinero(IngresoTexto));

    public string TasaBaseTexto => Fmt.Pct(Fmt.ParseDinero(TasaTexto));

    private void ActualizarCalculos()
    {
        Raise(nameof(Valor));
        Raise(nameof(Enganche));
        Raise(nameof(EnganchePct));
        Raise(nameof(EnganchePctTexto));
        Raise(nameof(ValorFormateado));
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

    public bool HayMensajeError => !string.IsNullOrEmpty(MensajeError);

    public ObservableCollection<string> Errores => _errores;

    public bool HayErrores => _errores.Count > 0;

    /// <summary>Aviso no bloqueante cuando falla POST /credito tras simular bien.</summary>
    public string? AvisoCredito
    {
        get => _avisoCredito;
        private set
        {
            if (SetProperty(ref _avisoCredito, value))
                Raise(nameof(HayAvisoCredito));
        }
    }

    public bool HayAvisoCredito => !string.IsNullOrEmpty(AvisoCredito);

    // ------------------------------------------------------- prellenado

    /// <summary>Se ejecuta al entrar al paso 3: prellena valor, enganche (20%) e ingreso.</summary>
    public void AlEntrar()
    {
        var inmueble = _wizard.Expediente?.Inmueble;
        if (inmueble != null && string.IsNullOrWhiteSpace(ValorTexto))
            ValorTexto = Fmt.Monto(inmueble.Valor);

        var solicitante = _wizard.Expediente?.Solicitante ?? _wizard.Solicitante.AConstruir();
        if (solicitante.IngresoMensual > 0 && string.IsNullOrWhiteSpace(IngresoTexto))
            IngresoTexto = Fmt.Monto(solicitante.IngresoMensual);

        // Enganche sugerido: 20% del valor (bonificación ENGANCHE_20).
        if (Valor > 0 && string.IsNullOrWhiteSpace(_engancheTexto))
            EngancheTexto = Fmt.Monto(Math.Round(Valor * 0.20, 2));
    }

    // ------------------------------------------------------------- simular

    private async Task SimularAsync()
    {
        MensajeError = null;
        AvisoCredito = null;
        _errores.Clear();
        Raise(nameof(HayErrores));

        var solicitud = ConstruirRequest();

        if (solicitud.ValorInmueble <= 0)
        {
            MensajeError = "El valor del inmueble debe ser mayor a 0.";
            return;
        }

        if (solicitud.Enganche >= solicitud.ValorInmueble)
        {
            MensajeError = "El enganche debe ser menor que el valor del inmueble.";
            return;
        }

        if (solicitud.IngresoMensual <= 0)
        {
            MensajeError = "Capture el ingreso mensual del solicitante.";
            return;
        }

        SimulacionResultado resultado;
        try
        {
            resultado = await _main.Api.PostAsync<SimulacionResultado>("/simulacion", solicitud);
            _main.RegistrarExito();
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);
            if (ex.Status == 400)
            {
                // El backend puede devolver los errores en el cuerpo del 400
                // o en el campo "errores" de una respuesta 200: se muestran igual.
                _errores.Clear();
                _errores.Add(ex.Message);
                Raise(nameof(HayErrores));
                MensajeError = "La simulación tiene errores:";
            }
            else
            {
                MensajeError = ex.SinConexion
                    ? ApiClient.MensajeConexion()
                    : $"No se pudo simular: {ex.Message}";
            }
            return;
        }

        if (resultado.Errores.Count > 0)
        {
            foreach (var error in resultado.Errores)
                _errores.Add(error);
            Raise(nameof(HayErrores));
            MensajeError = "La simulación tiene errores:";
            return;
        }

        _wizard.FijarSimulacion(resultado);

        // Fijar el crédito en el expediente (no bloquea si falla).
        var id = _wizard.Expediente?.Id;
        if (id != null)
        {
            try
            {
                var expediente = await _main.Api.PostAsync<ExpedienteDto>(
                    $"/expedientes/{id}/credito", solicitud);
                _wizard.CargarExpediente(expediente);
                _main.RegistrarExito();
            }
            catch (ApiException ex)
            {
                _main.RegistrarError(ex);
                AvisoCredito = $"La simulación se realizó, pero no se pudo fijar el crédito en el expediente: {ex.Message}";
            }
        }

        _wizard.ActualizarMensaje(null);
        _wizard.AlcanzarPaso(4);
    }

    public SimulacionRequest ConstruirRequest() => new()
    {
        ValorInmueble = Valor,
        Enganche = Enganche,
        PlazoMeses = PlazoMeses,
        TasaAnual = Fmt.ParseDinero(TasaTexto),
        TipoTasa = TipoTasa,
        IngresoMensual = Fmt.ParseDinero(IngresoTexto),
        Bonificaciones = Bonificaciones.Where(b => b.Activa).Select(b => b.Clave).ToList()
    };

    public void Reiniciar()
    {
        ValorTexto = "";
        EngancheTexto = "";
        PlazoIndex = 2;
        TasaTexto = "10.5";
        TipoTasa = "FIJA";
        IngresoTexto = "";
        foreach (var bono in Bonificaciones)
            bono.Activa = false;
        MensajeError = null;
        AvisoCredito = null;
        _errores.Clear();
        Raise(nameof(HayErrores));
    }
}
