using System.Windows.Input;

namespace SistemaHipotecario.Infrastructure;

/// <summary>Comando ICommand síncrono (MVVM a mano).</summary>
public class RelayCommand : ICommand
{
    /// <summary>Manejador global: evita que un error inesperado tumbe la aplicación.</summary>
    public static Action<Exception>? ErrorGlobal;

    private readonly Action _ejecutar;
    private readonly Func<bool>? _puedeEjecutar;

    public RelayCommand(Action ejecutar, Func<bool>? puedeEjecutar = null)
    {
        _ejecutar = ejecutar;
        _puedeEjecutar = puedeEjecutar;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parametro) => _puedeEjecutar?.Invoke() ?? true;

    public void Execute(object? parametro)
    {
        try
        {
            _ejecutar();
        }
        catch (Exception ex)
        {
            ErrorGlobal?.Invoke(ex);
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>Comando ICommand asíncrono: se deshabilita mientras se ejecuta.</summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task> _ejecutar;
    private readonly Func<bool>? _puedeEjecutar;
    private bool _ocupado;

    public AsyncRelayCommand(Func<Task> ejecutar, Func<bool>? puedeEjecutar = null)
    {
        _ejecutar = ejecutar;
        _puedeEjecutar = puedeEjecutar;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parametro) =>
        !_ocupado && (_puedeEjecutar?.Invoke() ?? true);

    public async void Execute(object? parametro)
    {
        if (!CanExecute(parametro))
            return;

        _ocupado = true;
        RaiseCanExecuteChanged();
        try
        {
            await _ejecutar();
        }
        catch (Exception ex)
        {
            // Nunca se deja propagar: se notifica y la app sigue viva.
            ErrorGlobal?.Invoke(ex);
        }
        finally
        {
            _ocupado = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    public static Action<Exception>? ErrorGlobal => RelayCommand.ErrorGlobal;
}
