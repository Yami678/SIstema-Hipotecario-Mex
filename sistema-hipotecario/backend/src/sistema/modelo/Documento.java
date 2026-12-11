package sistema.modelo;

import java.util.LinkedHashMap;
import java.util.Map;

import sistema.util.Json;

/** Documento del checklist del expediente. */
public class Documento {

    public String bloque = "";      // 1_SOLICITANTE | 2_INMUEBLE | 3_LEGAL | 4_ORGANISMOS
    public String clave = "";
    public String nombre = "";
    public boolean obligatorio;
    public boolean entregado;
    public boolean vigente;
    public String fechaEntrega = "";
    public String observaciones = "";

    public boolean completo() {
        return entregado && vigente;
    }

    public static Documento fromMap(Map<String, Object> m) {
        Documento d = new Documento();
        d.bloque = Json.texto(m, "bloque", "");
        d.clave = Json.texto(m, "clave", "");
        d.nombre = Json.texto(m, "nombre", "");
        d.obligatorio = Json.booleano(m, "obligatorio", false);
        d.entregado = Json.booleano(m, "entregado", false);
        d.vigente = Json.booleano(m, "vigente", false);
        d.fechaEntrega = Json.texto(m, "fechaEntrega", "");
        d.observaciones = Json.texto(m, "observaciones", "");
        return d;
    }

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("bloque", bloque);
        m.put("clave", clave);
        m.put("nombre", nombre);
        m.put("obligatorio", obligatorio);
        m.put("entregado", entregado);
        m.put("vigente", vigente);
        m.put("fechaEntrega", fechaEntrega);
        m.put("observaciones", observaciones);
        return m;
    }
}
