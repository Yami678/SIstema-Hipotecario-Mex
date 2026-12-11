package sistema.modelo;

import java.util.LinkedHashMap;
import java.util.Map;

import sistema.util.Json;

/** Persona física solicitante del crédito. */
public class Solicitante {

    public String nombre = "";
    public String curp = "";
    public String rfc = "";
    public String nss = "";
    public String tipoIngreso = "ASALARIADO"; // ASALARIADO | INDEPENDIENTE
    public double ingresoMensual;
    public String empresa = "";
    public String puesto = "";
    public String fechaIngreso = "";
    public int antiguedadAnios;
    public String domicilio = "";
    public boolean mancomunado;
    public boolean autorizacionBuro;
    public String comprobanteDomicilioFecha = "";
    public int scoreBuro;
    public String riesgoBuro = "SIN_DATOS";

    public static Solicitante fromMap(Map<String, Object> m) {
        Solicitante s = new Solicitante();
        s.nombre = Json.texto(m, "nombre", "");
        s.curp = Json.texto(m, "curp", "");
        s.rfc = Json.texto(m, "rfc", "");
        s.nss = Json.texto(m, "nss", "");
        s.tipoIngreso = Json.texto(m, "tipoIngreso", "ASALARIADO");
        s.ingresoMensual = Json.numero(m, "ingresoMensual", 0);
        s.empresa = Json.texto(m, "empresa", "");
        s.puesto = Json.texto(m, "puesto", "");
        s.fechaIngreso = Json.texto(m, "fechaIngreso", "");
        s.antiguedadAnios = Json.entero(m, "antiguedadAnios", 0);
        s.domicilio = Json.texto(m, "domicilio", "");
        s.mancomunado = Json.booleano(m, "mancomunado", false);
        s.autorizacionBuro = Json.booleano(m, "autorizacionBuro", false);
        s.comprobanteDomicilioFecha = Json.texto(m, "comprobanteDomicilioFecha", "");
        s.scoreBuro = Json.entero(m, "scoreBuro", 0);
        s.riesgoBuro = Json.texto(m, "riesgoBuro", "SIN_DATOS");
        return s;
    }

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("nombre", nombre);
        m.put("curp", curp);
        m.put("rfc", rfc);
        m.put("nss", nss);
        m.put("tipoIngreso", tipoIngreso);
        m.put("ingresoMensual", ingresoMensual);
        m.put("empresa", empresa);
        m.put("puesto", puesto);
        m.put("fechaIngreso", fechaIngreso);
        m.put("antiguedadAnios", antiguedadAnios);
        m.put("domicilio", domicilio);
        m.put("mancomunado", mancomunado);
        m.put("autorizacionBuro", autorizacionBuro);
        m.put("comprobanteDomicilioFecha", comprobanteDomicilioFecha);
        m.put("scoreBuro", scoreBuro);
        m.put("riesgoBuro", riesgoBuro);
        return m;
    }
}
