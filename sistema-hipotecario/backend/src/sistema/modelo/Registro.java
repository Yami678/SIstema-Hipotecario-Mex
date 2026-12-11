package sistema.modelo;

import java.util.LinkedHashMap;
import java.util.Map;

import sistema.util.Json;

/** Registro del historial HITL del expediente. */
public class Registro {

    public String fecha = "";
    public String estado = "";
    public String accion = "";
    public String responsable = "";
    public String comentario = "";

    public static Registro nuevo(String estado, String accion, String responsable, String comentario) {
        Registro r = new Registro();
        r.fecha = sistema.util.Util.ahora();
        r.estado = estado;
        r.accion = accion;
        r.responsable = responsable == null ? "" : responsable;
        r.comentario = comentario == null ? "" : comentario;
        return r;
    }

    public static Registro fromMap(Map<String, Object> m) {
        Registro r = new Registro();
        r.fecha = Json.texto(m, "fecha", "");
        r.estado = Json.texto(m, "estado", "");
        r.accion = Json.texto(m, "accion", "");
        r.responsable = Json.texto(m, "responsable", "");
        r.comentario = Json.texto(m, "comentario", "");
        return r;
    }

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("fecha", fecha);
        m.put("estado", estado);
        m.put("accion", accion);
        m.put("responsable", responsable);
        m.put("comentario", comentario);
        return m;
    }
}
