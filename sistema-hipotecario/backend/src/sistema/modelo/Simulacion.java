package sistema.modelo;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import sistema.util.Json;

/** Resultado de la simulación de crédito hipotecario. */
public class Simulacion {

    /** Solicitud de simulación (entrada). */
    public static class Solicitud {
        public double valorInmueble;
        public double enganche;
        public int plazoMeses;
        public double tasaAnual;
        public String tipoTasa = "FIJA"; // FIJA | VARIABLE
        public double ingresoMensual;
        public List<String> bonificaciones = new ArrayList<>();

        public static Solicitud fromMap(Map<String, Object> m) {
            Solicitud s = new Solicitud();
            s.valorInmueble = Json.numero(m, "valorInmueble", 0);
            s.enganche = Json.numero(m, "enganche", 0);
            s.plazoMeses = Json.entero(m, "plazoMeses", 0);
            s.tasaAnual = Json.numero(m, "tasaAnual", 0);
            s.tipoTasa = Json.texto(m, "tipoTasa", "FIJA").toUpperCase();
            s.ingresoMensual = Json.numero(m, "ingresoMensual", 0);
            for (Object o : Json.lista(m, "bonificaciones")) {
                if (o instanceof String s2) s.bonificaciones.add(s2.toUpperCase());
            }
            return s;
        }
    }

    /** Renglón de la tabla de amortización. */
    public static class Renglon {
        public int numero;
        public String fecha = "";
        public double saldoInicial;
        public double pago;
        public double interes;
        public double abonoCapital;
        public double saldoFinal;

        public Map<String, Object> toMap() {
            Map<String, Object> m = new LinkedHashMap<>();
            m.put("numero", numero);
            m.put("fecha", fecha);
            m.put("saldoInicial", saldoInicial);
            m.put("pago", pago);
            m.put("interes", interes);
            m.put("abonoCapital", abonoCapital);
            m.put("saldoFinal", saldoFinal);
            return m;
        }

        public static Renglon fromMap(Map<String, Object> m) {
            Renglon r = new Renglon();
            r.numero = Json.entero(m, "numero", 0);
            r.fecha = Json.texto(m, "fecha", "");
            r.saldoInicial = Json.numero(m, "saldoInicial", 0);
            r.pago = Json.numero(m, "pago", 0);
            r.interes = Json.numero(m, "interes", 0);
            r.abonoCapital = Json.numero(m, "abonoCapital", 0);
            r.saldoFinal = Json.numero(m, "saldoFinal", 0);
            return r;
        }
    }

    /* ------------------------- Resultado ------------------------- */

    public double montoCredito;
    public double enganchePct;
    public double tasaBase;
    public double tasaBonificada;
    public double descuentoTasa;
    public double mensualidad;
    public double mensualidadSinBonificacion;
    public double ahorroMensual;
    public double ahorroTotal;
    public double totalIntereses;
    public double cat;
    public double capacidadPagoPct;
    public boolean cumpleCapacidad40;

    // Datos complementarios (adicionales al contrato mínimo)
    public double valorInmueble;
    public double enganche;
    public int plazoMeses;
    public String tipoTasa = "FIJA";
    public String fechaGeneracion = "";

    public List<Map<String, Object>> bonificacionesAplicadas = new ArrayList<>();
    public List<Renglon> tablaAmortizacion = new ArrayList<>();
    public List<String> errores = new ArrayList<>();

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("montoCredito", montoCredito);
        m.put("enganchePct", enganchePct);
        m.put("tasaBase", tasaBase);
        m.put("tasaBonificada", tasaBonificada);
        m.put("descuentoTasa", descuentoTasa);
        m.put("mensualidad", mensualidad);
        m.put("mensualidadSinBonificacion", mensualidadSinBonificacion);
        m.put("ahorroMensual", ahorroMensual);
        m.put("ahorroTotal", ahorroTotal);
        m.put("totalIntereses", totalIntereses);
        m.put("cat", cat);
        m.put("capacidadPagoPct", capacidadPagoPct);
        m.put("cumpleCapacidad40", cumpleCapacidad40);
        m.put("valorInmueble", valorInmueble);
        m.put("enganche", enganche);
        m.put("plazoMeses", plazoMeses);
        m.put("tipoTasa", tipoTasa);
        m.put("fechaGeneracion", fechaGeneracion);
        m.put("bonificacionesAplicadas", bonificacionesAplicadas);
        List<Object> tabla = new ArrayList<>();
        for (Renglon r : tablaAmortizacion) tabla.add(r.toMap());
        m.put("tablaAmortizacion", tabla);
        m.put("errores", errores);
        return m;
    }

    public static Simulacion fromMap(Map<String, Object> m) {
        Simulacion s = new Simulacion();
        s.montoCredito = Json.numero(m, "montoCredito", 0);
        s.enganchePct = Json.numero(m, "enganchePct", 0);
        s.tasaBase = Json.numero(m, "tasaBase", 0);
        s.tasaBonificada = Json.numero(m, "tasaBonificada", 0);
        s.descuentoTasa = Json.numero(m, "descuentoTasa", 0);
        s.mensualidad = Json.numero(m, "mensualidad", 0);
        s.mensualidadSinBonificacion = Json.numero(m, "mensualidadSinBonificacion", 0);
        s.ahorroMensual = Json.numero(m, "ahorroMensual", 0);
        s.ahorroTotal = Json.numero(m, "ahorroTotal", 0);
        s.totalIntereses = Json.numero(m, "totalIntereses", 0);
        s.cat = Json.numero(m, "cat", 0);
        s.capacidadPagoPct = Json.numero(m, "capacidadPagoPct", 0);
        s.cumpleCapacidad40 = Json.booleano(m, "cumpleCapacidad40", false);
        s.valorInmueble = Json.numero(m, "valorInmueble", 0);
        s.enganche = Json.numero(m, "enganche", 0);
        s.plazoMeses = Json.entero(m, "plazoMeses", 0);
        s.tipoTasa = Json.texto(m, "tipoTasa", "FIJA");
        s.fechaGeneracion = Json.texto(m, "fechaGeneracion", "");
        for (Object o : Json.lista(m, "bonificacionesAplicadas")) {
            s.bonificacionesAplicadas.add(Json.mapa(o));
        }
        for (Object o : Json.lista(m, "tablaAmortizacion")) {
            s.tablaAmortizacion.add(Renglon.fromMap(Json.mapa(o)));
        }
        for (Object o : Json.lista(m, "errores")) {
            if (o instanceof String t) s.errores.add(t);
        }
        return s;
    }
}
