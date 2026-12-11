using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;

namespace SistemaHipotecario.ViewModels;

/// <summary>Documento del checklist con estado editable y marca de cambios pendientes.</summary>
public class DocumentoItem : ObservableObject
{
    private bool _entregado;
    private bool _vigente;
    private bool _modificado;

    public DocumentoItem(DocumentoDto dto)
    {
        Bloque = dto.Bloque;
        Clave = dto.Clave;
        Nombre = dto.Nombre;
        Obligatorio = dto.Obligatorio;
        _entregado = dto.Entregado;
        _vigente = dto.Vigente;
    }

    public string Bloque { get; }
    public string Clave { get; }
    public string Nombre { get; }
    public bool Obligatorio { get; }

    public bool Entregado
    {
        get => _entregado;
        set
        {
            if (!SetProperty(ref _entregado, value)) return;
            if (value && !_vigente)
            {
                // entregado implica vigente a la fecha de entrega
                // (el usuario puede desmarcarlo después si el documento está vencido)
                _vigente = true;
                OnPropertyChanged(nameof(Vigente));
            }
            else if (!value && _vigente)
            {
                // si no se entrega, no puede estar vigente (sin evento duplicado)
                _vigente = false;
                OnPropertyChanged(nameof(Vigente));
            }
            Modificado = true;
            Cambio?.Invoke();
        }
    }

    public bool Vigente
    {
        get => _vigente;
        set
        {
            if (!SetProperty(ref _vigente, value)) return;
            Modificado = true;
            Cambio?.Invoke();
        }
    }

    public bool Modificado
    {
        get => _modificado;
        set => SetProperty(ref _modificado, value);
    }

    /// <summary>Se dispara cuando el usuario cambia los checkboxes.</summary>
    public event Action? Cambio;

    public DocumentoPatch AParchear() => new()
    {
        Entregado = Entregado,
        Vigente = Vigente
    };

    public static DocumentoItem De(DocumentoDto dto) => new(dto);
}
