package sistema.catalogo;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Catálogo de bonificaciones de la simulación hipotecaria
 * (fijo vs. variable con bonificaciones, según el diseño UX de proceso hipotecario).
 */
public final class Bonificaciones {

    private Bonificaciones() { }

    /** Piso de tasa anual (6%). */
    public static final double TASA_MINIMA = 6.0;

    public static final class Bonificacion {
        public final String clave;
        public final String nombre;
        public final String descripcion;
        public final double descuento;

        Bonificacion(String clave, String nombre, String descripcion, double descuento) {
            this.clave = clave;
            this.nombre = nombre;
            this.descripcion = descripcion;
            this.descuento = descuento;
        }
    }

    private static final List<Bonificacion> CATALOGO = List.of(
            new Bonificacion("NOMINA", "Nómina en la entidad",
                    "Destina tu nómina a la entidad que otorga el crédito", 0.25),
            new Bonificacion("SEGURO_VIDA", "Contrata seguro de vida",
                    "Póliza de vida vinculada al crédito hipotecario", 0.20),
            new Bonificacion("ENGANCHE_20", "Enganche ≥ 20%",
                    "Aporta al menos el 20% del valor de la vivienda (recomendación Condusef)", 0.30),
            new Bonificacion("PLAZO_CORTO", "Plazo ≤ 15 años",
                    "Elige un plazo no mayor a 15 años", 0.15),
            new Bonificacion("CLIENTE_EXISTENTE", "Cliente con antigüedad ≥ 2 años",
                    "Relación comercial vigente con la entidad", 0.10));

    public static List<Map<String, Object>> catalogo() {
        List<Map<String, Object>> out = new ArrayList<>();
        for (Bonificacion b : CATALOGO) {
            Map<String, Object> m = new LinkedHashMap<>();
            m.put("clave", b.clave);
            m.put("nombre", b.nombre);
            m.put("descripcion", b.descripcion);
            m.put("descuentoTasa", b.descuento);
            out.add(m);
        }
        return out;
    }

    public static Bonificacion buscar(String clave) {
        for (Bonificacion b : CATALOGO) {
            if (b.clave.equalsIgnoreCase(clave)) return b;
        }
        return null;
    }

    /** Suma de los descuentos de las bonificaciones indicadas; lanza error si alguna no existe. */
    public static Resultado aplicar(List<String> claves, int plazoMeses, double enganchePct) {
        Resultado r = new Resultado();
        double total = 0;
        for (String clave : claves) {
            Bonificacion b = buscar(clave);
            if (b == null) {
                r.error("Bonificación no reconocida: " + clave);
                continue;
            }
            // ENGANCHE_20 y PLAZO_CORTO solo aplican si realmente se cumple la condición.
            if (b.clave.equals("ENGANCHE_20") && enganchePct < 20) continue;
            if (b.clave.equals("PLAZO_CORTO") && plazoMeses > 180) continue;
            total += b.descuento;
            Map<String, Object> m = new LinkedHashMap<>();
            m.put("clave", b.clave);
            m.put("nombre", b.nombre);
            m.put("descuentoTasa", b.descuento);
            r.aplicadas.add(m);
        }
        r.descuentoTotal = total;
        return r;
    }

    public static final class Resultado {
        public double descuentoTotal;
        public final List<Map<String, Object>> aplicadas = new ArrayList<>();
        public final List<String> errores = new ArrayList<>();

        void error(String e) { errores.add(e); }
    }
}
