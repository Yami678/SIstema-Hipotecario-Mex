package sistema.servicio;

import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.List;

import sistema.catalogo.Bonificaciones;
import sistema.modelo.Simulacion;
import sistema.util.Util;

/**
 * Motor de simulación de crédito hipotecario.
 * Amortización francesa (pago mensual constante), esquema fijo o variable,
 * bonificaciones de tasa y cálculo de CAT.
 */
public final class Simulador {

    private Simulador() { }

    private static final DateTimeFormatter F = DateTimeFormatter.ofPattern("yyyy-MM-dd");
    /** Ajuste de la tasa variable: a partir del año 2 se incrementa 0.25 puntos. */
    private static final double AJUSTE_VARIABLE = 0.25;

    public static Simulacion simular(Simulacion.Solicitud q) {
        Simulacion s = new Simulacion();
        s.valorInmueble = q.valorInmueble;
        s.enganche = q.enganche;
        s.plazoMeses = q.plazoMeses;
        s.tasaBase = q.tasaAnual;
        s.tipoTasa = "VARIABLE".equalsIgnoreCase(q.tipoTasa) ? "VARIABLE" : "FIJA";
        s.fechaGeneracion = Util.ahora();

        /* ---------------- Validaciones ---------------- */
        if (q.valorInmueble <= 0) {
            s.errores.add("El valor del inmueble debe ser mayor a cero");
        }
        if (q.enganche < 0 || q.enganche >= q.valorInmueble) {
            s.errores.add("El enganche debe ser menor que el valor del inmueble");
        }
        if (q.plazoMeses < 12 || q.plazoMeses > 360) {
            s.errores.add("El plazo debe estar entre 12 y 360 meses");
        }
        if (q.tasaAnual < 5 || q.tasaAnual > 30) {
            s.errores.add("La tasa anual debe estar entre 5% y 30%");
        }
        if (q.ingresoMensual <= 0) {
            s.errores.add("Debe indicar el ingreso mensual");
        }
        if (!s.errores.isEmpty()) return s; // todos los campos numéricos en 0

        double monto = Util.r2(q.valorInmueble - q.enganche);
        double enganchePct = Util.r4(q.enganche / q.valorInmueble * 100);

        /* ---------------- Bonificaciones ---------------- */
        Bonificaciones.Resultado bon = Bonificaciones.aplicar(q.bonificaciones, q.plazoMeses, enganchePct);
        if (!bon.errores.isEmpty()) {
            s.errores.addAll(bon.errores);
            return s;
        }
        double tasaBonificada = Math.max(Bonificaciones.TASA_MINIMA, q.tasaAnual - bon.descuentoTotal);

        s.montoCredito = monto;
        s.enganchePct = enganchePct;
        s.tasaBonificada = Util.r4(tasaBonificada);
        s.descuentoTasa = Util.r4(q.tasaAnual - tasaBonificada);
        s.bonificacionesAplicadas = bon.aplicadas;

        /* ---------------- Tabla de amortización ---------------- */
        construirTabla(s, monto, tasaBonificada, q.plazoMeses, s.tipoTasa);

        /* ---------------- Indicadores ---------------- */
        s.mensualidad = s.tablaAmortizacion.isEmpty() ? 0 : s.tablaAmortizacion.get(0).pago;
        s.mensualidadSinBonificacion = Util.r2(pago(monto, q.tasaAnual, q.plazoMeses));
        s.ahorroMensual = Util.r2(Math.max(0, s.mensualidadSinBonificacion - s.mensualidad));
        s.ahorroTotal = Util.r2(s.ahorroMensual * q.plazoMeses);
        s.capacidadPagoPct = Util.r4(s.mensualidad / q.ingresoMensual * 100);
        s.cumpleCapacidad40 = s.capacidadPagoPct <= 40;

        double comision = monto * 0.005; // comisión de apertura 0.5%
        s.cat = Util.r2(cat(s, monto, comision) * 100);
        return s;
    }

    /** Construye la tabla de amortización (francés; con ajuste anual si la tasa es variable). */
    private static void construirTabla(Simulacion s, double monto, double tasaInicial,
                                       int meses, String tipoTasa) {
        LocalDate inicio = LocalDate.now().withDayOfMonth(1).plusMonths(1);
        List<Simulacion.Renglon> tabla = new ArrayList<>(meses);
        double saldo = monto;
        double pagoMes = 0;
        double totalIntereses = 0;
        int anioActual = -1;

        for (int mes = 1; mes <= meses; mes++) {
            int anio = (mes - 1) / 12;
            double tasaAnio = tasaDelAnio(tasaInicial, anio, tipoTasa);
            if (anio != anioActual) {
                int restantes = meses - mes + 1;
                pagoMes = Util.r2(pago(saldo, tasaAnio, restantes));
                anioActual = anio;
            }
            double i = tasaAnio / 12 / 100;
            double interes = Util.r2(saldo * i);
            double abono = Util.r2(pagoMes - interes);
            double pagoReal = pagoMes;
            if (mes == meses) { // último renglón: se iguala el saldo a cero
                abono = Util.r2(saldo);
                pagoReal = Util.r2(abono + interes);
            }
            Simulacion.Renglon r = new Simulacion.Renglon();
            r.numero = mes;
            r.fecha = inicio.plusMonths(mes - 1).format(F);
            r.saldoInicial = Util.r2(saldo);
            r.pago = pagoReal;
            r.interes = interes;
            r.abonoCapital = abono;
            r.saldoFinal = Util.r2(saldo - abono);
            tabla.add(r);

            saldo = r.saldoFinal;
            totalIntereses += interes;
        }
        s.tablaAmortizacion = tabla;
        s.totalIntereses = Util.r2(totalIntereses);
    }

    /** Tasa vigente en un año del plazo. */
    private static double tasaDelAnio(double tasaInicial, int anio, String tipoTasa) {
        if ("VARIABLE".equals(tipoTasa) && anio >= 1) {
            return tasaInicial + AJUSTE_VARIABLE;
        }
        return tasaInicial;
    }

    /** Pago mensual del sistema francés. */
    static double pago(double principal, double tasaAnual, int meses) {
        if (principal <= 0 || meses <= 0) return 0;
        double i = tasaAnual / 12 / 100;
        if (i == 0) return principal / meses;
        return principal * i / (1 - Math.pow(1 + i, -meses));
    }

    /**
     * CAT aproximado: tasa anual que iguala el neto desembolsado (crédito − comisión
     * de apertura) con el valor presente de los pagos de la tabla.
     */
    private static double cat(Simulacion s, double monto, double comision) {
        double neto = monto - comision;
        int n = s.tablaAmortizacion.size();
        if (n == 0 || neto <= 0) return s.tasaBonificada / 100;

        double baja = 0.0001, alta = 2.0; // 0.01% .. 200% anual
        // f(r) = VP(pagos, r) − neto; es decreciente en r.
        for (int it = 0; it < 100; it++) {
            double media = (baja + alta) / 2;
            double vp = 0;
            for (int t = 1; t <= n; t++) {
                double p = s.tablaAmortizacion.get(t - 1).pago;
                vp += p / Math.pow(1 + media / 12, t);
            }
            if (vp > neto) baja = media;
            else alta = media;
        }
        double r = (baja + alta) / 2;
        if (r <= 0.0001 || r >= 1.9999) return s.tasaBonificada / 100; // sin convergencia
        return r;
    }
}
