package sistema.kyc;

import java.time.LocalDate;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Set;

import sistema.util.Json;

/**
 * Motor de validación sintáctica de identificadores (KYC):
 * CURP, RFC y NSS conforme a la normativa mexicana.
 * Corresponde al módulo "validación documental y cumplimiento (KYC)".
 */
public final class Identidad {

    private Identidad() { }

    private static final Set<String> ENTIDADES = Set.of(
            "AS", "BC", "BS", "CC", "CL", "CM", "CS", "CH", "DF", "DG", "GT", "GR",
            "HG", "JC", "MC", "MN", "MS", "NT", "NL", "OC", "PL", "QT", "QR", "SP",
            "SL", "SR", "TC", "TS", "TL", "VC", "YN", "ZS", "NE");

    private static final DateTimeFormatter F_FECHA = DateTimeFormatter.ofPattern("ddMMyy");

    /** Resultado de la validación de identificadores. */
    public static final class Resultado {
        public boolean curpValida;
        public boolean rfcValido;
        public boolean nssValido;
        public final List<String> errores = new ArrayList<>();
        public final List<String> advertencias = new ArrayList<>();

        public boolean ok() {
            return curpValida && rfcValido && nssValido;
        }

        public Map<String, Object> toMap() {
            return Map.of(
                    "curpValida", curpValida,
                    "rfcValido", rfcValido,
                    "nssValido", nssValido,
                    "errores", errores,
                    "advertencias", advertencias);
        }
    }

    /** Valida CURP, RFC y NSS (y su consistencia cruzada). */
    public static Resultado validar(String curp, String rfc, String nss) {
        Resultado r = new Resultado();
        String c = normaliza(curp);
        String f = normaliza(rfc);
        String n = normaliza(nss);

        r.curpValida = validarCurp(c, r);
        r.rfcValido = validarRfc(f, r);
        r.nssValido = validarNss(n, r);

        // Consistencia CURP ↔ RFC: la fecha de nacimiento debe coincidir.
        if (r.curpValida && r.rfcValido) {
            String fechaCurp = c.substring(4, 10); // ddMMyy
            String fechaRfc = f.substring(4, 10);  // yyMMdd
            String curpEnRfc = fechaCurp.substring(4) + fechaCurp.substring(2, 4) + fechaCurp.substring(0, 2);
            if (!curpEnRfc.equals(fechaRfc)) {
                r.advertencias.add("La fecha de nacimiento registrada en CURP y RFC no coincide");
            }
        }
        return r;
    }

    private static String normaliza(String v) {
        return v == null ? "" : v.trim().toUpperCase();
    }

    /** CURP: 4 letras + 6 dígitos de fecha + sexo (H/M) + 2 de entidad + 3 consonantes internas + homoclave + dígito verificador. */
    static boolean validarCurp(String c, Resultado r) {
        if (c.isEmpty()) {
            r.errores.add("CURP vacía");
            return false;
        }
        if (!c.matches("[A-Z]{4}\\d{6}[HM][A-Z]{2}[BCDFGHJKLMNPQRSTVWXYZ]{3}[0-9A-Z]\\d")) {
            r.errores.add("CURP con formato inválido (18 caracteres: 4 letras, 6 de fecha, H/M, entidad, 3 consonantes internas, homoclave y dígito)");
            return false;
        }
        try {
            LocalDate.parse(c.substring(4, 10), F_FECHA);
        } catch (Exception e) {
            r.errores.add("CURP: la fecha de nacimiento no es una fecha válida");
            return false;
        }
        String entidad = c.substring(11, 13);
        if (!ENTIDADES.contains(entidad)) {
            r.errores.add("CURP: clave de entidad federativa desconocida (" + entidad + ")");
            return false;
        }
        return true;
    }

    /** RFC de persona física: 4 letras + 6 dígitos de fecha + 3 de homoclave (13 caracteres). */
    static boolean validarRfc(String f, Resultado r) {
        if (f.isEmpty()) {
            r.errores.add("RFC vacío");
            return false;
        }
        if (!f.matches("[A-ZÑ&]{4}\\d{6}[A-Z\\d]{3}")) {
            r.errores.add("RFC de persona física inválido (13 caracteres: 4 letras, 6 de fecha y 3 de homoclave)");
            return false;
        }
        String yyMMdd = f.substring(4, 10);
        try {
            int yy = Integer.parseInt(yyMMdd.substring(0, 2));
            int anio = yy <= 25 ? 2000 + yy : 1900 + yy;
            LocalDate.of(anio,
                    Integer.parseInt(yyMMdd.substring(2, 4)),
                    Integer.parseInt(yyMMdd.substring(4, 6)));
        } catch (Exception e) {
            r.errores.add("RFC: la fecha de nacimiento no es una fecha válida");
            return false;
        }
        return true;
    }

    /** NSS del IMSS: exactamente 11 dígitos. */
    static boolean validarNss(String n, Resultado r) {
        if (n.isEmpty()) {
            r.errores.add("NSS vacío");
            return false;
        }
        if (!n.matches("\\d{11}")) {
            r.errores.add("NSS inválido (se esperan 11 dígitos)");
            return false;
        }
        return true;
    }

    /** Convierte el resultado a JSON (para el endpoint /kyc/validar). */
    public static String aJson(Resultado r) {
        return Json.escribir(r.toMap());
    }
}
