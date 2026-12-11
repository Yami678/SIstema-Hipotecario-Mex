using System.Collections.ObjectModel;
using System.Windows.Input;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>Elemento del stepper de 5 pasos.</summary>
public class PasoItem : ObservableObject
{
    private bool _actual;
    private bool _completado;

    public PasoItem(int numero, string titulo, bool ultimo = false)
    {
        Numero = numero;
        Titulo = titulo;
        Ultimo = ultimo;
    }

    public int Numero { get; }
    public string Titulo { get; }
    public bool Ultimo { get; }

    public string NumeroTexto => Numero.ToString();
    public string Icono => Completado && !Actual ? "✓" : NumeroTexto;

    public bool Actual
    {
        get => _actual;
        set
        {
            if (SetProperty(ref _actual, value))
            {
                Raise(nameof(Icono));
            }
        }
    }

    public bool Completado
    {
        get => _completado;
        set
        {
            if (SetProperty(ref _completado, value))
            {
                Raise(nameof(Icono));
            }
        }
    }

    public ICommand? NavegarCommand { get; set; }
}

/// <summary>
/// Wizard de originación de 5 pasos con sub-ViewModels por paso.
/// </summary>
public class WizardViewModel : ObservableObject
{
    public const string MensajeConexion = "No se pudo conectar con la API en http://localhost:8081";

    private readonly MainViewModel _main;
    private int _pasoActual = 1;
    private int _maxAlcanzado = 1;
    private object _pasoVista;
    private ExpedienteDto? _expediente;
    private SimulacionResultado? _simulacion;
    private string? _mensaje;

    public WizardViewModel(MainViewModel main)
    {
        _main = main;

        Pasos = new ObservableCollection<PasoItem>
        {
            new(1, "Solicitante"),
            new(2, "Inmueble y documentos"),
            new(3, "Simulación"),
            new(4, "Resultado"),
            new(5, "Evaluación", ultimo: true)
        };

        foreach (var paso in Pasos)
        {
            paso.NavegarCommand = new RelayCommand(() => IrPaso(paso.Numero));
        }

        Solicitante = new SolicitanteViewModel(main, this);
        Inmueble = new InmuebleViewModel(main, this);
        SimulacionVm = new SimulacionViewModel(main, this);
        Resultado = new ResultadoViewModel(main, this);
        Evaluacion = new EvaluacionViewModel(main, this);

        _pasoVista = Solicitante;
        NuevoExpedienteCommand = new AsyncRelayCommand(() =>
        {
            Reiniciar();
            return Task.CompletedTask;
        });
        ActualizarPasos();
    }

    public AsyncRelayCommand NuevoExpedienteCommand { get; }

    public SolicitanteViewModel Solicitante { get; }
    public InmuebleViewModel Inmueble { get; }
    public SimulacionViewModel SimulacionVm { get; }
    public ResultadoViewModel Resultado { get; }
    public EvaluacionViewModel Evaluacion { get; }

    public ObservableCollection<PasoItem> Pasos { get; }

    public string? Mensaje
    {
        get => _mensaje;
        set
        {
            if (SetProperty(ref _mensaje, value))
                Raise(nameof(HayMensaje));
        }
    }

    public bool HayMensaje => !string.IsNullOrEmpty(Mensaje);

    public object PasoActualVista
    {
        get => _pasoVista;
        private set => SetProperty(ref _pasoVista, value);
    }

    public int PasoActual
    {
        get => _pasoActual;
        private set
        {
            if (SetProperty(ref _pasoActual, value))
            {
                Raise(nameof(PasoTitulo));
                ActualizarPasos();
            }
        }
    }

    public string PasoTitulo => Pasos.FirstOrDefault(p => p.Numero == PasoActual)?.Titulo ?? "";

    // ---------------------------------------------------------- expediente

    public ExpedienteDto? Expediente => _expediente;

    public bool HayExpediente => _expediente != null;

    public string ExpedienteIdTexto =>
        _expediente == null ? "" : $"Expediente {_expediente.Id}";

    public string EstadoChipTexto => _expediente?.Estado ?? "SIN EXPEDIENTE";

    public bool EstadoEs(string estado) =>
        string.Equals(_expediente?.Estado, estado, StringComparison.OrdinalIgnoreCase);

    public SimulacionResultado? Simulacion => _simulacion;

    public bool HaySimulacion => _simulacion != null;

    /// <summary>Carga/actualiza el expediente compartido y refresca el chip de estado.</summary>
    public void CargarExpediente(ExpedienteDto expediente)
    {
        _expediente = expediente;
        Raise(nameof(Expediente));
        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
        Raise(nameof(EstadoChipTexto));
        Inmueble.SincronizarExpediente();
        Evaluacion.SincronizarExpediente();
    }

    public void FijarSimulacion(SimulacionResultado simulacion)
    {
        _simulacion = simulacion;
        Raise(nameof(Simulacion));
        Raise(nameof(HaySimulacion));
        Resultado.Refrescar();
    }

    public void ActualizarEstado(string estado)
    {
        if (_expediente == null) return;
        _expediente.Estado = estado;
        Raise(nameof(EstadoChipTexto));
        Inmueble.SincronizarExpediente();
        Evaluacion.SincronizarExpediente();
    }

    // ---------------------------------------------------------- navegación

    /// <summary>Navega a un paso ya alcanzado (clic en el stepper).</summary>
    public void IrPaso(int numero)
    {
        if (numero < 1 || numero > 5 || numero > _maxAlcanzado)
            return;

        _mensaje = null;
        Raise(nameof(Mensaje));
        Raise(nameof(HayMensaje));
        PasoActual = numero;
        PasoActualVista = VM(numero);

        if (numero == 2)
            _ = Inmueble.AlEntrarAsync();
        if (numero == 3)
            SimulacionVm.AlEntrar();
        if (numero == 5)
            _ = Evaluacion.AlEntrarAsync();
    }

    /// <summary>Avanza al siguiente paso habilitándolo (se usa tras validar cada etapa).</summary>
    public void AlcanzarPaso(int numero)
    {
        if (numero > _maxAlcanzado)
            _maxAlcanzado = numero;

        IrPaso(numero);
    }

    public Task AvanzarDesdeSolicitanteAsync()
    {
        if (!Solicitante.ValidarLocal())
        {
            Mensaje = Solicitante.MensajeError;
            return Task.CompletedTask;
        }

        Mensaje = null;
        AlcanzarPaso(2);
        return Task.CompletedTask;
    }

    public Task AvanzarDesdeResultadoAsync()
    {
        Mensaje = null;
        AlcanzarPaso(5);
        return Task.CompletedTask;
    }

    public void ActualizarMensaje(string? mensaje) => Mensaje = mensaje;

    private object VM(int numero) => numero switch
    {
        1 => Solicitante,
        2 => Inmueble,
        3 => SimulacionVm,
        4 => Resultado,
        _ => Evaluacion
    };

    private void ActualizarPasos()
    {
        foreach (var paso in Pasos)
        {
            paso.Actual = paso.Numero == _pasoActual;
            paso.Completado = paso.Numero < _maxAlcanzado && paso.Numero != _pasoActual;
        }
    }

    // ------------------------------------------------------ nuevo expediente

    public void Reiniciar()
    {
        _expediente = null;
        _simulacion = null;
        _maxAlcanzado = 1;
        _mensaje = null;

        Raise(nameof(Expediente));
        Raise(nameof(HayExpediente));
        Raise(nameof(ExpedienteIdTexto));
        Raise(nameof(EstadoChipTexto));
        Raise(nameof(Simulacion));
        Raise(nameof(HaySimulacion));
        Raise(nameof(Mensaje));
        Raise(nameof(HayMensaje));

        Solicitante.Reiniciar();
        Inmueble.Reiniciar();
        SimulacionVm.Reiniciar();
        Resultado.Refrescar();
        Evaluacion.Reiniciar();

        _main.LimpiarErrorConexion();
        IrPaso(1);
        PasoActualVista = Solicitante;
    }
}
