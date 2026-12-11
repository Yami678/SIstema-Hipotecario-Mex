package sistema.servicio;

import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import sistema.kyc.Identidad;
import sistema.modelo.Evaluacion;
import sistema.modelo.Expediente;
import sistema.modelo.Registro;
import sistema.modelo.Simulacion;
import sistema.util.Util;

/**
 * Motor de evaluación del expediente: validación KYC, integración documental
 * y medición de solvencia. Emite el dictamen que habilita el punto de control HITL.
 */
public final class Evaluador {

    private Evaluador() { }

    private static final int ANTIGUEDAD_MINIMA = 2;   // años de antigüedad laboral
    private static final int SCORE_MINIMO = 600;
    private static final DateTimeFormatter F = DateTimeFormatter.ofPattern("yyyy-MM-dd");

    public static Evaluacion evaluar(Expediente e) {
        Evaluacion ev = new Evaluacion();

        /* ---------------- 1. KYC / identificadores ---------------- */
        Identidad.Resultado kyc = Identidad.validar(
                e.solicitante.curp, e.solicitante.rfc, e.solicitante.nss);
        advertenciaDomicilio(e, kyc);
        ev.kyc = kyc.toMap();

        /* ---------------- 2. Integración documental ---------------- */
        int obligatorios = 0, entregados = 0;
        for (var d : e.documentos) {
            if (d.obligatorio) {
                obligatorios++;
                if (d.completo()) entregados++;
            }
        }
        List<String> faltantes = e.faltantesObligatorios();
        Map<String, Object> doc = new LinkedHashMap<>();
        doc.put("obligatorios", obligatorios);
        doc.put("entregados", entregados);
        doc.put("faltantes", faltantes);
        doc.put("completo", faltantes.isEmpty());
        ev.documentacion = doc;

        /* ---------------- 3. Solvencia ---------------- */
        Simulacion c = e.credito;
        boolean conCredito = c != null && c.plazoMeses > 0;
        double enganchePct = conCredito ? c.enganchePct : 0;
        double capacidadPct = conCredito ? c.capacidadPagoPct : 0;
        boolean autoriza = e.solicitante.autorizacionBuro;
        int score = autoriza ? Util.scoreBuro(e.solicitante.curp) : 0;
        boolean cumpleAntiguedad = e.solicitante.antiguedadAnios >= ANTIGUEDAD_MINIMA;

        e.solicitante.scoreBuro = score;
        e.solicitante.riesgoBuro = Util.riesgoBuro(score);

        Map<String, Object> sol = new LinkedHashMap<>();
        sol.put("capacidadPagoPct", capacidadPct);
        sol.put("cumpleCapacidad40", conCredito && c.cumpleCapacidad40);
        sol.put("enganchePct", enganchePct);
        sol.put("cumpleEnganche", conCredito && enganchePct >= 10);
        sol.put("scoreBuro", score);
        sol.put("riesgoBuro", e.solicitante.riesgoBuro);
        sol.put("cumpleAntiguedad", cumpleAntiguedad);
        sol.put("minAntiguedadAnios", ANTIGUEDAD_MINIMA);
        ev.solvencia = sol;

        /* ---------------- 4. Dictamen ---------------- */
        List<String> motivos = new ArrayList<>();
        boolean rechazar = false;
        boolean observar = false;

        if (!kyc.ok()) {
            rechazar = true;
            motivos.add("Identificadores inválidos: " + String.join("; ", kyc.errores));
        }
        if (!autoriza) {
            rechazar = true;
            motivos.add("Sin autorización para consulta al Buró de Crédito");
        }
        if (!conCredito) {
            observar = true;
            motivos.add("Falta simular el crédito");
        } else {
            if (!c.cumpleCapacidad40) {
                rechazar = true;
                motivos.add(String.format("La capacidad de pago (%.2f%%) excede el 40%% de los ingresos", capacidadPct));
            }
            if (enganchePct < 10) {
                rechazar = true;
                motivos.add(String.format("Enganche insuficiente (%.2f%%): mínimo 10%% del valor", enganchePct));
            }
            if (score > 0 && score < SCORE_MINIMO) {
                rechazar = true;
                motivos.add("Score de Buró insuficiente (" + score + " < " + SCORE_MINIMO + ")");
            }
            if (enganchePct < 20) {
                observar = true;
                motivos.add(String.format("Enganche por debajo del 20%% recomendado por la Condusef (%.2f%%)", enganchePct));
            }
        }
        List<String> faltantes1a3 = e.faltantesObligatoriosBloques1a3();
        if (!faltantes1a3.isEmpty()) {
            observar = true;
            motivos.add("Faltan " + faltantes1a3.size() + " documento(s) obligatorio(s): "
                    + String.join(", ", faltantes1a3));
        }
        if (!cumpleAntiguedad) {
            observar = true;
            motivos.add("Antigüedad laboral menor a " + ANTIGUEDAD_MINIMA + " años");
        }
        for (String adv : kyc.advertencias) {
            observar = true;
            motivos.add(adv);
        }
        List<String> faltantes4 = new ArrayList<>(faltantes);
        faltantes4.removeAll(faltantes1a3);
        if (!faltantes4.isEmpty()) {
            observar = true;
            motivos.add("Documentación del organismo de vivienda incompleta: " + String.join(", ", faltantes4));
        }

        ev.dictamen = rechazar ? "RECHAZADO" : (observar ? "OBSERVADO" : "PRECALIFICADO");
        ev.motivos = motivos;
        e.evaluacion = ev;

        /* El paso a EVALUACION del flujo se registra aquí (regla del contrato API). */
        if (Expediente.CAPTURA.equals(e.estado) || Expediente.DOCUMENTACION.equals(e.estado)) {
            e.estado = Expediente.EVALUACION;
            e.historial.add(Registro.nuevo(e.estado, "EVALUACION", "Motor de evaluación",
                    "Dictamen: " + ev.dictamen));
        }
        return ev;
    }

    /** Aviso si el comprobante de domicilio tiene más de 3 meses de antigüedad. */
    private static void advertenciaDomicilio(Expediente e, Identidad.Resultado kyc) {
        String fecha = e.solicitante.comprobanteDomicilioFecha;
        if (fecha == null || fecha.isBlank()) {
            kyc.advertencias.add("Sin fecha de comprobante de domicilio");
            return;
        }
        try {
            LocalDate f = LocalDate.parse(fecha, F);
            long dias = java.time.temporal.ChronoUnit.DAYS.between(f, LocalDate.now());
            if (dias < 0) kyc.advertencias.add("La fecha del comprobante de domicilio es futura");
            else if (dias > 90) kyc.advertencias.add("Comprobante de domicilio con " + dias
                    + " días de antigüedad (máximo 90)");
        } catch (Exception ex) {
            kyc.advertencias.add("Fecha de comprobante de domicilio inválida: " + fecha);
        }
    }

    /** Atajo para crear registros del historial. */
}
