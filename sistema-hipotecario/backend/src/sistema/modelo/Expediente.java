package sistema.modelo;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import sistema.util.Json;

/** Expediente de crédito hipotecario (unidad central del sistema). */
public class Expediente {

    /* Estados del flujo (con punto de control HITL). */
    public static final String CAPTURA = "CAPTURA";
    public static final String DOCUMENTACION = "DOCUMENTACION";
    public static final String EVALUACION = "EVALUACION";
    public static final String APROBACION_HITL = "APROBACION_HITL";
    public static final String APROBADO = "APROBADO";
    public static final String FORMALIZACION = "FORMALIZACION";
    public static final String INSCRITO = "INSCRITO";
    public static final String RECHAZADO = "RECHAZADO";

    public String id = "";
    public String estado = CAPTURA;
    public String fechaCreacion = "";
    public Solicitante solicitante = new Solicitante();
    public Inmueble inmueble = new Inmueble();
    public List<Documento> documentos = new ArrayList<>();
    public Simulacion credito;
    public Evaluacion evaluacion;
    public List<Registro> historial = new ArrayList<>();

    public Documento buscarDocumento(String clave) {
        for (Documento d : documentos) {
            if (d.clave.equals(clave)) return d;
        }
        return null;
    }

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("id", id);
        m.put("estado", estado);
        m.put("fechaCreacion", fechaCreacion);
        m.put("solicitante", solicitante.toMap());
        m.put("inmueble", inmueble.toMap());
        List<Object> docs = new ArrayList<>();
        for (Documento d : documentos) docs.add(d.toMap());
        m.put("documentos", docs);
        m.put("credito", credito == null ? null : credito.toMap());
        m.put("evaluacion", evaluacion == null ? null : evaluacion.toMap());
        List<Object> hist = new ArrayList<>();
        for (Registro r : historial) hist.add(r.toMap());
        m.put("historial", hist);
        return m;
    }

    /** Vista resumida para el listado. */
    public Map<String, Object> resumen() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("id", id);
        m.put("estado", estado);
        m.put("solicitanteNombre", solicitante.nombre);
        m.put("curp", solicitante.curp);
        m.put("valorInmueble", inmueble.valor);
        m.put("fechaCreacion", fechaCreacion);
        m.put("documentosCompletos", faltantesObligatoriosBloques1a3().isEmpty());
        m.put("dictamen", evaluacion == null ? null : evaluacion.dictamen);
        return m;
    }

    /** Claves de documentos obligatorios faltantes en los bloques 1 a 3. */
    public List<String> faltantesObligatoriosBloques1a3() {
        List<String> faltan = new ArrayList<>();
        for (Documento d : documentos) {
            boolean bloquePrincipal = d.bloque.equals("1_SOLICITANTE")
                    || d.bloque.equals("2_INMUEBLE")
                    || d.bloque.equals("3_LEGAL");
            if (d.obligatorio && bloquePrincipal && !d.completo()) faltan.add(d.clave);
        }
        return faltan;
    }

    /** Claves de todos los documentos obligatorios faltantes (incluye bloque 4). */
    public List<String> faltantesObligatorios() {
        List<String> faltan = new ArrayList<>();
        for (Documento d : documentos) {
            if (d.obligatorio && !d.completo()) faltan.add(d.clave);
        }
        return faltan;
    }

    public static Expediente fromMap(Map<String, Object> m) {
        Expediente e = new Expediente();
        e.id = Json.texto(m, "id", "");
        e.estado = Json.texto(m, "estado", CAPTURA);
        e.fechaCreacion = Json.texto(m, "fechaCreacion", "");
        e.solicitante = Solicitante.fromMap(Json.mapa(m.get("solicitante")));
        e.inmueble = Inmueble.fromMap(Json.mapa(m.get("inmueble")));
        for (Object o : Json.lista(m, "documentos")) {
            e.documentos.add(Documento.fromMap(Json.mapa(o)));
        }
        if (m.get("credito") instanceof Map<?, ?> c) {
            e.credito = Simulacion.fromMap(Json.mapa(c));
        }
        if (m.get("evaluacion") instanceof Map<?, ?> v) {
            e.evaluacion = Evaluacion.fromMap(Json.mapa(v));
        }
        for (Object o : Json.lista(m, "historial")) {
            e.historial.add(Registro.fromMap(Json.mapa(o)));
        }
        return e;
    }
}
