package sistema.util;

import java.util.ArrayList;
import java.util.Collection;
import java.util.List;
import java.util.Map;

/**
 * Analizador y escritor JSON minimalista sin dependencias externas.
 * El sistema no usa librerías de terceros (política de licenciamiento del proyecto).
 */
public final class Json {

    private Json() { }

    /* ============================== Lectura ============================== */

    public static Object parse(String texto) {
        if (texto == null) throw new JsonException("JSON nulo");
        Lector l = new Lector(texto);
        l.espacios();
        Object v = l.valor();
        l.espacios();
        if (!l.fin()) throw new JsonException("Caracteres inesperados al final del JSON");
        return v;
    }

    @SuppressWarnings("unchecked")
    public static Map<String, Object> objeto(Object v) {
        if (v instanceof Map) return (Map<String, Object>) v;
        throw new JsonException("Se esperaba un objeto JSON");
    }

    public static Map<String, Object> objeto(String texto) {
        return objeto(parse(texto));
    }

    public static String texto(Map<String, Object> m, String k, String def) {
        Object v = m.get(k);
        return v instanceof String ? (String) v : def;
    }

    public static double numero(Map<String, Object> m, String k, double def) {
        Object v = m.get(k);
        return v instanceof Number ? ((Number) v).doubleValue() : def;
    }

    public static int entero(Map<String, Object> m, String k, int def) {
        Object v = m.get(k);
        return v instanceof Number ? ((Number) v).intValue() : def;
    }

    public static boolean booleano(Map<String, Object> m, String k, boolean def) {
        Object v = m.get(k);
        return v instanceof Boolean ? (Boolean) v : def;
    }

    @SuppressWarnings("unchecked")
    public static List<Object> lista(Map<String, Object> m, String k) {
        Object v = m.get(k);
        return v instanceof List ? (List<Object>) v : new ArrayList<>();
    }

    @SuppressWarnings("unchecked")
    public static List<Object> lista(Object v) {
        return v instanceof List ? (List<Object>) v : new ArrayList<>();
    }

    /** Devuelve el mapa del objeto o un mapa vacío si no lo es. */
    @SuppressWarnings("unchecked")
    public static Map<String, Object> mapa(Object v) {
        return v instanceof Map ? (Map<String, Object>) v : new java.util.LinkedHashMap<>();
    }

    /* ============================== Escritura ============================== */

    public static String escribir(Object v) {
        StringBuilder sb = new StringBuilder(512);
        escribir(v, sb);
        return sb.toString();
    }

    @SuppressWarnings("unchecked")
    private static void escribir(Object v, StringBuilder sb) {
        if (v == null) {
            sb.append("null");
        } else if (v instanceof String s) {
            cadena(s, sb);
        } else if (v instanceof Boolean b) {
            sb.append(b ? "true" : "false");
        } else if (v instanceof Number n) {
            numeroJson(n, sb);
        } else if (v instanceof Map<?, ?> m) {
            sb.append('{');
            boolean primero = true;
            for (Map.Entry<?, ?> e : m.entrySet()) {
                if (!primero) sb.append(',');
                primero = false;
                cadena(String.valueOf(e.getKey()), sb);
                sb.append(':');
                escribir(e.getValue(), sb);
            }
            sb.append('}');
        } else if (v instanceof Collection<?> c) {
            sb.append('[');
            boolean primero = true;
            for (Object o : c) {
                if (!primero) sb.append(',');
                primero = false;
                escribir(o, sb);
            }
            sb.append(']');
        } else {
            cadena(String.valueOf(v), sb);
        }
    }

    private static void numeroJson(Number n, StringBuilder sb) {
        if (n instanceof Integer || n instanceof Long || n instanceof Short || n instanceof Byte) {
            sb.append(n.longValue());
            return;
        }
        double d = n.doubleValue();
        if (Double.isNaN(d) || Double.isInfinite(d)) {
            sb.append("null");
        } else if (d == Math.floor(d) && Math.abs(d) < 1e15) {
            sb.append((long) d);
        } else {
            sb.append(d);
        }
    }

    private static void cadena(String s, StringBuilder sb) {
        sb.append('"');
        for (int i = 0; i < s.length(); i++) {
            char c = s.charAt(i);
            switch (c) {
                case '"' -> sb.append("\\\"");
                case '\\' -> sb.append("\\\\");
                case '\b' -> sb.append("\\b");
                case '\f' -> sb.append("\\f");
                case '\n' -> sb.append("\\n");
                case '\r' -> sb.append("\\r");
                case '\t' -> sb.append("\\t");
                default -> {
                    if (c < 0x20) sb.append(String.format("\\u%04x", (int) c));
                    else sb.append(c);
                }
            }
        }
        sb.append('"');
    }

    /* ============================== Lector ============================== */

    private static final class Lector {
        private final String s;
        private int i;

        Lector(String s) { this.s = s; }

        boolean fin() { return i >= s.length(); }

        void espacios() {
            while (i < s.length() && Character.isWhitespace(s.charAt(i))) i++;
        }

        char mirar() {
            if (fin()) throw new JsonException("JSON incompleto");
            return s.charAt(i);
        }

        char sig() {
            if (fin()) throw new JsonException("JSON incompleto");
            return s.charAt(i++);
        }

        void leer(String palabra) {
            if (!s.startsWith(palabra, i)) {
                throw new JsonException("Se esperaba \"" + palabra + "\" en la posición " + i);
            }
            i += palabra.length();
        }

        Object valor() {
            char c = mirar();
            return switch (c) {
                case '{' -> objeto();
                case '[' -> arreglo();
                case '"' -> cadena();
                case 't' -> { leer("true"); yield Boolean.TRUE; }
                case 'f' -> { leer("false"); yield Boolean.FALSE; }
                case 'n' -> { leer("null"); yield null; }
                default -> numero();
            };
        }

        Map<String, Object> objeto() {
            Map<String, Object> m = new java.util.LinkedHashMap<>();
            sig(); // {
            espacios();
            if (mirar() == '}') { sig(); return m; }
            while (true) {
                espacios();
                String k = cadena();
                espacios();
                if (sig() != ':') throw new JsonException("Se esperaba ':' después de \"" + k + "\"");
                espacios();
                m.put(k, valor());
                espacios();
                char c = sig();
                if (c == '}') return m;
                if (c != ',') throw new JsonException("Se esperaba ',' o '}' en la posición " + (i - 1));
            }
        }

        List<Object> arreglo() {
            List<Object> a = new ArrayList<>();
            sig(); // [
            espacios();
            if (mirar() == ']') { sig(); return a; }
            while (true) {
                espacios();
                a.add(valor());
                espacios();
                char c = sig();
                if (c == ']') return a;
                if (c != ',') throw new JsonException("Se esperaba ',' o ']' en la posición " + (i - 1));
            }
        }

        String cadena() {
            if (sig() != '"') throw new JsonException("Se esperaba una cadena en la posición " + (i - 1));
            StringBuilder sb = new StringBuilder();
            while (true) {
                if (fin()) throw new JsonException("Cadena JSON sin cerrar");
                char c = sig();
                if (c == '"') return sb.toString();
                if (c == '\\') {
                    if (fin()) throw new JsonException("Escape incompleto");
                    char e = sig();
                    switch (e) {
                        case '"' -> sb.append('"');
                        case '\\' -> sb.append('\\');
                        case '/' -> sb.append('/');
                        case 'b' -> sb.append('\b');
                        case 'f' -> sb.append('\f');
                        case 'n' -> sb.append('\n');
                        case 'r' -> sb.append('\r');
                        case 't' -> sb.append('\t');
                        case 'u' -> {
                            if (i + 4 > s.length()) throw new JsonException("\\u incompleto");
                            sb.append((char) Integer.parseInt(s.substring(i, i + 4), 16));
                            i += 4;
                        }
                        default -> throw new JsonException("Escape inválido: \\" + e);
                    }
                } else {
                    sb.append(c);
                }
            }
        }

        Object numero() {
            int ini = i;
            if (!fin() && (s.charAt(i) == '-' || s.charAt(i) == '+')) i++;
            while (!fin() && esParteDeNumero(s.charAt(i))) i++;
            String t = s.substring(ini, i);
            try {
                return Double.parseDouble(t);
            } catch (NumberFormatException e) {
                throw new JsonException("Número inválido: \"" + t + "\"");
            }
        }

        private static boolean esParteDeNumero(char c) {
            return Character.isDigit(c) || c == '.' || c == 'e' || c == 'E' || c == '-' || c == '+';
        }
    }

    public static final class JsonException extends RuntimeException {
        public JsonException(String mensaje) { super(mensaje); }
    }
}
