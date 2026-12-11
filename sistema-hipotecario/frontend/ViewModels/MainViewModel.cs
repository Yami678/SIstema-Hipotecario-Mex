using System.Windows.Input;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>
/// ViewModel raíz: navegación entre Originación (wizard) y Expedientes,
/// más el banner global de error de conexión con la API.
/// </summary>
public class MainViewModel : ObservableObject
{
    private string? _errorConexion;
    private string _vista = "origen";

    public MainViewModel()
    {
        // Red global de seguridad para los comandos: nada tumbe la aplicación.
        RelayCommand.ErrorGlobal = ManejarErrorGlobal;

        Api = new ApiClient();
        Wizard = new WizardViewModel(this);
        Expedientes = new ExpedientesViewModel(this);

        IrOrigenCommand = new RelayCommand(IrAOrigen);
        IrExpedientesCommand = new RelayCommand(IrAExpedientes);
        ReintentarCommand = new AsyncRelayCommand(ReintentarAsync);
    }

    private void ManejarErrorGlobal(Exception ex)
    {
        if (ex is ApiException apiEx)
        {
            RegistrarError(apiEx);
            if (!apiEx.SinConexion)
                Wizard.ActualizarMensaje(apiEx.Message);
            return;
        }

        ErrorConexion = "Error inesperado en la aplicación: " + ex.Message;
    }

    public ApiClient Api { get; }
    public WizardViewModel Wizard { get; }
    public ExpedientesViewModel Expedientes { get; }

    public ICommand IrOrigenCommand { get; }
    public ICommand IrExpedientesCommand { get; }
    public ICommand ReintentarCommand { get; }

    /// <summary>Prueba la conectividad vía GET /saludo y reintenta la carga de la vista actual.</summary>
    private async Task ReintentarAsync()
    {
        try
        {
            await Api.GetAsync<SaludoDto>("/saludo");
            LimpiarErrorConexion();
        }
        catch (ApiException ex)
        {
            RegistrarError(ex);
        }

        if (Vista == "expedientes")
            await Expedientes.CargarAsync();
    }

    /// <summary>Banner rojo de conexión. null = sin error.</summary>
    public string? ErrorConexion
    {
        get => _errorConexion;
        private set
        {
            if (SetProperty(ref _errorConexion, value))
            {
                Raise(nameof(HayErrorConexion));
            }
        }
    }

    public bool HayErrorConexion => !string.IsNullOrEmpty(ErrorConexion);

    /// <summary>"origen" (wizard) o "expedientes".</summary>
    public string Vista
    {
        get => _vista;
        private set
        {
            if (SetProperty(ref _vista, value))
            {
                Raise(nameof(OrigenActivo));
                Raise(nameof(ExpedientesActivo));
                Raise(nameof(Contenido));
            }
        }
    }

    public bool OrigenActivo => Vista == "origen";
    public bool ExpedientesActivo => Vista == "expedientes";

    public object Contenido => Vista == "origen" ? Wizard : Expedientes;

    public void IrAOrigen()
    {
        Vista = "origen";
        LimpiarErrorConexion();
    }

    public void IrAExpedientes()
    {
        Vista = "expedientes";
        LimpiarErrorConexion();
        _ = Expedientes.CargarAsync();
    }

    /// <summary>Registra el resultado de una llamada: mantiene/limpia el banner de conexión.</summary>
    public void RegistrarError(ApiException ex)
    {
        ErrorConexion = ex.SinConexion ? ApiClient.MensajeConexion() : null;
    }

    public void RegistrarExito()
    {
        ErrorConexion = null;
    }

    public void LimpiarErrorConexion() => ErrorConexion = null;
}
