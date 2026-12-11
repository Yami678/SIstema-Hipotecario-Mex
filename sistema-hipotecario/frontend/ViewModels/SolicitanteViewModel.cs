using SistemaHipotecario.Infrastructure;
using SistemaHipotecario.Models;
using SistemaHipotecario.Services;

namespace SistemaHipotecario.ViewModels;

/// <summary>Paso 1 — Captura del solicitante y validación KYC.</summary>
public class SolicitanteViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly WizardViewModel _wizard;

    private string _nombre = "";
    private string _curp = "";
    private string _rfc = "";
    private string _nss = "";
    private string _tipoIngreso = "ASALARIADO";
    private string _ingresoTexto = "";
    private string _empresa = "";
    private string _puesto = "";
    private string _fechaIngreso = "";
    private string _antiguedadTexto = "";
    private string _domicilio = "";
    private bool _mancomunado;
    private bool _autorizacionBuro = true;
    private string _comprobanteFecha = "";
    private KycResultado? _kyc;
    private string? _mensajeError;

    public SolicitanteViewModel(MainViewModel main, WizardViewModel wizard)
    {
        _main = main;
        _wizard = wizard;
        ValidarKycCommand = new AsyncRelayCommand(ValidarKycAsync);
        SiguienteCommand = new AsyncRelayCommand(() => _wizard.AvanzarDesdeSolicitanteAsync());
    }

    public AsyncRelayCommand ValidarKycCommand { get; }
    public AsyncRelayCommand SiguienteCommand { get; }

    public string[] TiposIngreso { get; } = { "ASALARIADO", "INDEPENDIENTE" };

    // ------------------------------------------------------------- campos

    public string Nombre
    {
        get => _nombre;
        set { if (SetProperty(ref _nombre, value)) ActualizarValidacion(); }
    }

    public string Curp
    {
        get => _curp;
        set
        {
            if (!SetProperty(ref _curp, value)) return;
            InvalidarKyc();      // al editar el dato, el sello KYC deja de ser válido
            ActualizarValidacion();
        }
    }

    public string Rfc
    {
        get => _rfc;
        set
        {
            if (!SetProperty(ref _rfc, value)) return;
            InvalidarKyc();
            ActualizarValidacion();
        }
    }

    public string Nss
    {
        get => _nss;
        set
        {
            if (!SetProperty(ref _nss, value)) return;
            InvalidarKyc();
            ActualizarValidacion();
        }
    }

    public string TipoIngreso
    {
        get => _tipoIngreso;
        set => SetProperty(ref _tipoIngreso, value);
    }

    public string IngresoTexto
    {
        get => _ingresoTexto;
        set
        {
            if (SetProperty(ref _ingresoTexto, value))
                Raise(nameof(IngresoFormateado));
        }
    }

    public string IngresoFormateado =>
        string.IsNullOrWhiteSpace(IngresoTexto)
            ? ""
            : $"{Fmt.Dinero(Fmt.ParseDinero(IngresoTexto))} MXN";

    public string Empresa
    {
        get => _empresa;
        set => SetProperty(ref _empresa, value);
    }

    public string Puesto
    {
        get => _puesto;
        set => SetProperty(ref _puesto, value);
    }

    public string FechaIngreso
    {
        get => _fechaIngreso;
        set => SetProperty(ref _fechaIngreso, value);
    }

    public string AntiguedadTexto
    {
        get => _antiguedadTexto;
        set => SetProperty(ref _antiguedadTexto, value);
    }

    public string Domicilio
    {
        get => _domicilio;
        set => SetProperty(ref _domicilio, value);
    }

    public bool Mancomunado
    {
        get => _mancomunado;
        set => SetProperty(ref _mancomunado, value);
    }

    public bool AutorizacionBuro
    {
        get => _autorizacionBuro;
        set => SetProperty(ref _autorizacionBuro, value);
    }

    public string ComprobanteFecha
    {
        get => _comprobanteFecha;
        set => SetProperty(ref _comprobanteFecha, value);
    }

    // ------------------------------------------------------ validación local

    /// <summary>
    /// Habilita «Siguiente» sólo cuando la identificación está completa, pasa la
    /// validación sintáctica local y el servicio KYC remoto confirmó los datos.
    /// </summary>
    public bool PuedeContinuar => IdentificacionOk && KycOk;

    /// <summary>Nombre + CURP + RFC + NSS completos y sintácticamente correctos.</summary>
    public bool IdentificacionOk => NombreCompletoOk && CurpLocalOk && RfcLocalOk && NssLocalOk;

    public bool NombreCompletoOk => !string.IsNullOrWhiteSpace(Nombre);

    // -- CURP
    public bool CurpLocalOk => !string.IsNullOrWhiteSpace(Curp) && Sintaxis.Curp(Curp, out _);
    public bool CurpLocalMala => !string.IsNullOrWhiteSpace(Curp) && !Sintaxis.Curp(Curp, out _);
    public string CurpLocalError => Sintaxis.Curp(Curp, out var e) ? "" : e;
    public string CurpErrorCorta => Corto(CurpLocalError);

    // -- RFC
    public bool RfcLocalOk => !string.IsNullOrWhiteSpace(Rfc) && Sintaxis.Rfc(Rfc, out _);
    public bool RfcLocalMala => !string.IsNullOrWhiteSpace(Rfc) && !Sintaxis.Rfc(Rfc, out _);
    public string RfcLocalError => Sintaxis.Rfc(Rfc, out var e) ? "" : e;
    public string RfcErrorCorta => Corto(RfcLocalError);

    // -- NSS
    public bool NssLocalOk => !string.IsNullOrWhiteSpace(Nss) && Sintaxis.Nss(Nss, out _);
    public bool NssLocalMala => !string.IsNullOrWhiteSpace(Nss) && !Sintaxis.Nss(Nss, out _);
    public string NssLocalError => Sintaxis.Nss(Nss, out var e) ? "" : e;
    public string NssErrorCorta => Corto(NssLocalError);

    /// <summary>
    /// Etiqueta breve para el mensaje en línea (evita que el texto largo
    /// ensanche la columna y desplace los campos al escribir). El detalle
    /// completo se muestra al pulsar «Validar KYC» o «Siguiente».
    /// </summary>
    private static string Corto(string mensaje)
    {
        if (string.IsNullOrEmpty(mensaje)) return "";
        int i = mensaje.IndexOf(':');
        return i > 0 ? mensaje[..i] : mensaje;
    }

    /// <summary>Aviso de inconsistencia CURP ↔ RFC (fecha de nacimiento distinta).</summary>
    public bool FechasInconsistentes =>
        CurpLocalOk && RfcLocalOk && !Sintaxis.FechasConsistentes(Curp, Rfc);

    public string MensajeFechas =>
        "La fecha de nacimiento de la CURP no coincide con la del RFC.";

    /// <summary>Resultado KYC del servidor y sin errores.</summary>
    public bool KycOk => Kyc != null && Kyc.Errores.Count == 0;

    private void ActualizarValidacion()
    {
        Raise(nameof(PuedeContinuar));
        Raise(nameof(IdentificacionOk));
        Raise(nameof(NombreCompletoOk));
        Raise(nameof(CurpLocalOk));
        Raise(nameof(CurpLocalMala));
        Raise(nameof(CurpLocalError));
        Raise(nameof(CurpErrorCorta));
        Raise(nameof(RfcLocalOk));
        Raise(nameof(RfcLocalMala));
        Raise(nameof(RfcLocalError));
        Raise(nameof(RfcErrorCorta));
        Raise(nameof(NssLocalOk));
        Raise(nameof(NssLocalMala));
        Raise(nameof(NssLocalError));
        Raise(nameof(NssErrorCorta));
        Raise(nameof(FechasInconsistentes));
        Raise(nameof(MensajeFechas));
        Raise(nameof(KycOk));
    }

    public string? MensajeError
    {
        get => _mensajeError;
        set => SetProperty(ref _mensajeError, value);
    }

    public bool HayMensajeError => !string.IsNullOrEmpty(MensajeError);

    public bool ValidarLocal()
    {
        var problema = ProblemaIdentificacion();
        if (problema != null)
        {
            MensajeError = problema;
            return false;
        }

        if (Kyc == null)
        {
            MensajeError = "Pulse «Validar KYC» para confirmar CURP, RFC y NSS antes de continuar.";
            return false;
        }

        if (!KycOk)
        {
            MensajeError = "La validación KYC arrojó observaciones: corrija los identificadores e intente de nuevo.";
            return false;
        }

        MensajeError = null;
        return true;
    }

    /// <summary>Primer problema detectado en la identificación (null = sin problemas).</summary>
    private string? ProblemaIdentificacion()
    {
        if (string.IsNullOrWhiteSpace(Nombre))
            return "Capture el nombre completo del solicitante.";
        if (string.IsNullOrWhiteSpace(Curp))
            return "Capture la CURP del solicitante.";
        if (CurpLocalMala) return CurpLocalError;
        if (string.IsNullOrWhiteSpace(Rfc))
            return "Capture el RFC del solicitante.";
        if (RfcLocalMala) return RfcLocalError;
        if (string.IsNullOrWhiteSpace(Nss))
            return "Capture el NSS del solicitante.";
        if (NssLocalMala) return NssLocalError;
        if (FechasInconsistentes) return MensajeFechas;
        return null;
    }

    // ------------------------------------------------------------------ KYC

    public KycResultado? Kyc
    {
        get => _kyc;
        private set
        {
            if (SetProperty(ref _kyc, value))
            {
                Raise(nameof(HayKyc));
                Raise(nameof(KycOk));
                Raise(nameof(PuedeContinuar));
                Raise(nameof(KycExitoso));
                Raise(nameof(KycConErrores));
                Raise(nameof(KycConAdvertencias));
                Raise(nameof(KycErrores));
                Raise(nameof(KycAdvertencias));
                Raise(nameof(CurpOk));
                Raise(nameof(CurpMal));
                Raise(nameof(RfcOk));
                Raise(nameof(RfcMal));
                Raise(nameof(NssOk));
                Raise(nameof(NssMal));
                Raise(nameof(TextoCurp));
                Raise(nameof(TextoRfc));
                Raise(nameof(TextoNss));
                Raise(nameof(EstadoKycTexto));
            }
        }
    }

    public bool HayKyc => Kyc != null;
    public bool KycExitoso => Kyc != null && Kyc.Errores.Count == 0;
    public bool KycConErrores => Kyc != null && Kyc.Errores.Count > 0;
    public bool KycConAdvertencias => Kyc != null && Kyc.Advertencias.Count > 0;

    public IReadOnlyList<string> KycErrores =>
        (IReadOnlyList<string>?)Kyc?.Errores ?? Array.Empty<string>();
    public IReadOnlyList<string> KycAdvertencias =>
        (IReadOnlyList<string>?)Kyc?.Advertencias ?? Array.Empty<string>();

    public bool CurpOk => Kyc?.CurpValida == true;
    public bool CurpMal => Kyc != null && !Kyc.CurpValida;
    public bool RfcOk => Kyc?.RfcValido == true;
    public bool RfcMal => Kyc != null && !Kyc.RfcValido;
    public bool NssOk => Kyc?.NssValido == true;
    public bool NssMal => Kyc != null && !Kyc.NssValido;

    public string TextoCurp => Kyc == null ? "" : CurpOk ? "CURP válida" : "CURP inválida";
    public string TextoRfc => Kyc == null ? "" : RfcOk ? "RFC válido" : "RFC inválido";
    public string TextoNss => Kyc == null ? "" : NssOk ? "NSS válido" : "NSS inválido";

    /// <summary>Etiqueta de estado junto al botón «Validar KYC».</summary>
    public string EstadoKycTexto => Kyc == null
        ? "Sin validar"
        : KycOk ? "KYC validado" : "KYC con observaciones";

    /// <summary>Descarta el sello KYC cuando el usuario modifica un identificador.</summary>
    private void InvalidarKyc()
    {
        if (_kyc != null) Kyc = null;
    }

    private async Task ValidarKycAsync()
    {
        MensajeError = null;

        // 1) Retroalimentación inmediata, sin depender de la red.
        var problema = ProblemaIdentificacion();
        if (problema != null)
        {
            MensajeError = problema;
            ActualizarValidacion();
            return;
        }

        try
        {
            // 2) Validación oficial contra el servicio KYC del backend.
            var resultado = await _main.Api.PostAsync<KycResultado>(
                "/kyc/validar",
                new KycRequest { Curp = Curp.Trim(), Rfc = Rfc.Trim(), Nss = Nss.Trim() });

            Kyc = resultado;
            _main.RegistrarExito();

            MensajeError = KycOk
                ? null
                : "La validación KYC encontró observaciones en los identificadores.";
        }
        catch (ApiException ex)
        {
            _main.RegistrarError(ex);

            if (ex.SinConexion)
            {
                // Respaldo local: el flujo no se bloquea si la API no responde.
                Kyc = new KycResultado
                {
                    CurpValida = CurpLocalOk,
                    RfcValido = RfcLocalOk,
                    NssValido = NssLocalOk
                };
                if (FechasInconsistentes)
                    Kyc.Advertencias.Add(MensajeFechas);

                MensajeError = "Sin conexión con la API: se aplicó la validación local de respaldo.";
                return;
            }

            MensajeError = ex.Message;
        }
    }

    // ------------------------------------------------------------- datos

    public SolicitanteDto AConstruir() => new()
    {
        Nombre = Nombre.Trim(),
        Curp = Curp.Trim(),
        Rfc = Rfc.Trim(),
        Nss = Nss.Trim(),
        TipoIngreso = TipoIngreso,
        IngresoMensual = Fmt.ParseDinero(IngresoTexto),
        Empresa = Empresa.Trim(),
        Puesto = Puesto.Trim(),
        FechaIngreso = FechaIngreso.Trim(),
        AntiguedadAnios = Fmt.ParseEntero(AntiguedadTexto),
        Domicilio = Domicilio.Trim(),
        Mancomunado = Mancomunado,
        AutorizacionBuro = AutorizacionBuro,
        ComprobanteDomicilioFecha = ComprobanteFecha.Trim()
    };

    public void Reiniciar()
    {
        Nombre = "";
        Curp = "";
        Rfc = "";
        Nss = "";
        TipoIngreso = "ASALARIADO";
        IngresoTexto = "";
        Empresa = "";
        Puesto = "";
        FechaIngreso = "";
        AntiguedadTexto = "";
        Domicilio = "";
        Mancomunado = false;
        AutorizacionBuro = true;
        ComprobanteFecha = "";
        Kyc = null;
        MensajeError = null;
        ActualizarValidacion();
    }
}
