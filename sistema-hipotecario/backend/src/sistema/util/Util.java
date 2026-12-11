package sistema.util;

import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;

/** Utilidades generales. */
public final class Util {

    private Util() { }

    private static final DateTimeFormatter ISO = DateTimeFormatter.ofPattern("yyyy-MM-dd'T'HH:mm:ss");

    /** Fecha y hora actuales en formato ISO (sin zona). */
    public static String ahora() {
        return LocalDateTime.now().format(ISO);
    }

    /** Redondea a 2 decimales (pesos). */
    public static double r2(double v) {
        return Math.round(v * 100.0) / 100.0;
    }

    /** Redondea a 4 decimales (tasas y porcentajes). */
    public static double r4(double v) {
        return Math.round(v * 10000.0) / 10000.0;
    }

    /**
     * Score de Buró determinista en rango 550–850 derivado de la CURP.
     * Es un sustituto de demostración del motor de scoring (no consume Buró real).
     */
    public static int scoreBuro(String curp) {
        long h = 1469598103934665603L; // FNV-1a
        String s = curp == null ? "" : curp.toUpperCase();
        for (int i = 0; i < s.length(); i++) {
            h ^= s.charAt(i);
            h *= 1099511628211L;
        }
        long v = (h & Long.MAX_VALUE) % 301; // 0..300
        return 550 + (int) v;               // 550..850
    }

    /** Clasificación de riesgo a partir del score. */
    public static String riesgoBuro(int score) {
        if (score <= 0) return "SIN_DATOS";
        if (score >= 730) return "BAJO";
        if (score >= 660) return "MEDIO";
        return "ALTO";
    }

    /** Clasificación de riesgo a partir del score. */
    public static String riesgo(int score) {
        return riesgoBuro(score);
    }
}
