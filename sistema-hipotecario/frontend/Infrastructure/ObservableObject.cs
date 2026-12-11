using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SistemaHipotecario.Infrastructure;

/// <summary>Base MVVM a mano: INotifyPropertyChanged sin librerías externas.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propiedad = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));

    /// <summary>Notifica una propiedad calculada.</summary>
    protected void Raise(string propiedad) => OnPropertyChanged(propiedad);

    protected bool SetProperty<T>(ref T campo, T valor, [CallerMemberName] string? propiedad = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor))
            return false;

        campo = valor;
        OnPropertyChanged(propiedad);
        return true;
    }
}
