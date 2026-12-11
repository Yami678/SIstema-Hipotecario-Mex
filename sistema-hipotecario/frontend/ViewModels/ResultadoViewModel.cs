using System.Collections.ObjectModel;
using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;

namespace SistemaHipotecario.ViewModels;

/// <summary>Renglón de la tabla de amortización con importes ya formateados.</summary>
public class RenglonViewModel
{
    public RenglonViewModel(RenglonAmortizacion r)
    {
        Numero = r.Numero;
        FechaTexto = Fmt.Fecha(r.Fecha);
        SaldoInicialTexto = Fmt.Dinero(r.SaldoInicial);
        PagoTexto = Fmt.Dinero(r.Pago);
        InteresTexto = Fmt.Dinero(r.Interes);
        AbonoCapitalTexto = Fmt.Dinero(r.AbonoCapital);
        SaldoFinalTexto = Fmt.Dinero(r.SaldoFinal);
    }

    public int Numero { get; }
    public string FechaTexto { get; }
    public string SaldoInicialTexto { get; }
    public string PagoTexto { get; }
    public string InteresTexto { get; }
    public string AbonoCapitalTexto { get; }
    public string SaldoFinalTexto { get; }
}

/// <summary>Paso 4 — Resultado de la simulación en tarjetas.</summary>
public class ResultadoViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly WizardViewModel _wizard;

    public ResultadoViewModel(MainViewModel main, WizardViewModel wizard)
    {
        _main = main;
        _wizard = wizard;
        AnteriorCommand = new AsyncRelayCommand(() =>
        {
            _wizard.IrPaso(3);
            return Task.CompletedTask;
        });
        SiguienteCommand = new AsyncRelayCommand(() => _wizard.AvanzarDesdeResultadoAsync());
    }

    public AsyncRelayCommand AnteriorCommand { get; }
    public AsyncRelayCommand SiguienteCommand { get; }

    private SimulacionResultado? S => _wizard.Simulacion;

    public bool HaySimulacion => S != null;

    public ObservableCollection<RenglonViewModel> Tabla { get; } = new();

    // ------------------------------------------------------------- tarjetas

    public string MensualidadTexto => S == null ? "—" : Fmt.Dinero(S.Mensualidad);
    public string MensualidadSinBonifTexto => S == null ? "—" : Fmt.Dinero(S.MensualidadSinBonificacion);
    public string CatTexto => S == null ? "—" : Fmt.Pct(S.Cat);
    public string TasaBaseTexto => S == null ? "—" : Fmt.Pct(S.TasaBase);
    public string TasaBonificadaTexto => S == null ? "—" : Fmt.Pct(S.TasaBonificada);
    public string DescuentoTexto => S == null ? "" : $"−{Fmt.Num(S.DescuentoTasa, 2)} pts";
    public bool HayDescuento => S != null && S.DescuentoTasa > 0;
    public string MontoCreditoTexto => S == null ? "—" : Fmt.Dinero(S.MontoCredito);

    public string EngancheMontoTexto =>
        S == null ? "—" : Fmt.Dinero(Fmt.ParseDinero(_wizard.SimulacionVm.EngancheTexto));

    public string EnganchePctTexto => S == null ? "—" : Fmt.Pct(S.EnganchePct);
    public string PlazoTexto => S == null ? "—" : $"{_wizard.SimulacionVm.PlazoMeses} meses ({_wizard.SimulacionVm.PlazoMeses / 12} años)";
    public string IngresoTexto => S == null ? "—" : Fmt.Dinero(Fmt.ParseDinero(_wizard.SimulacionVm.IngresoTexto));
    public string TotalInteresesTexto => S == null ? "—" : Fmt.Dinero(S.TotalIntereses);
    public string AhorroMensualTexto => S == null ? "—" : Fmt.Dinero(S.AhorroMensual);
    public string AhorroTotalTexto => S == null ? "—" : Fmt.Dinero(S.AhorroTotal);
    public bool HayAhorro => S != null && S.AhorroMensual > 0;

    public string CapacidadTexto => S == null ? "—" : Fmt.Pct(S.CapacidadPagoPct);
    public bool CapacidadOk => S?.CumpleCapacidad40 == true;
    public bool CapacidadRiesgo => S != null && !S.CumpleCapacidad40;

    public bool EsVariable => string.Equals(_wizard.SimulacionVm.TipoTasa, "VARIABLE",
        StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<BonificacionAplicada> BonificacionesAplicadas =>
        S?.BonificacionesAplicadas ?? (IReadOnlyList<BonificacionAplicada>)Array.Empty<BonificacionAplicada>();

    public bool HayBonificaciones => BonificacionesAplicadas.Count > 0;

    public string AvisoCredito => _wizard.SimulacionVm.AvisoCredito ?? "";
    public bool HayAvisoCredito => !string.IsNullOrEmpty(AvisoCredito);

    public bool HayErrores => _wizard.SimulacionVm.HayErrores;

    public ObservableCollection<string> Errores => _wizard.SimulacionVm.Errores;

    // --------------------------------------------------------------- datos

    public void Refrescar()
    {
        Raise(nameof(HaySimulacion));
        Raise(nameof(MensualidadTexto));
        Raise(nameof(MensualidadSinBonifTexto));
        Raise(nameof(CatTexto));
        Raise(nameof(TasaBaseTexto));
        Raise(nameof(TasaBonificadaTexto));
        Raise(nameof(DescuentoTexto));
        Raise(nameof(HayDescuento));
        Raise(nameof(MontoCreditoTexto));
        Raise(nameof(EngancheMontoTexto));
        Raise(nameof(EnganchePctTexto));
        Raise(nameof(PlazoTexto));
        Raise(nameof(IngresoTexto));
        Raise(nameof(TotalInteresesTexto));
        Raise(nameof(AhorroMensualTexto));
        Raise(nameof(AhorroTotalTexto));
        Raise(nameof(HayAhorro));
        Raise(nameof(CapacidadTexto));
        Raise(nameof(CapacidadOk));
        Raise(nameof(CapacidadRiesgo));
        Raise(nameof(EsVariable));
        Raise(nameof(BonificacionesAplicadas));
        Raise(nameof(HayBonificaciones));
        Raise(nameof(AvisoCredito));
        Raise(nameof(HayAvisoCredito));
        Raise(nameof(HayErrores));
        Raise(nameof(Errores));

        Tabla.Clear();
        if (S != null)
            foreach (var renglon in S.TablaAmortizacion)
                Tabla.Add(new RenglonViewModel(renglon));
    }
}
