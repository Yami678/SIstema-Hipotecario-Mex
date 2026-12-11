package sistema.modelo;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

import sistema.util.Json;

/** Dictamen de evaluación del expediente: KYC + documentación + solvencia. */
public class Evaluacion {

    public Map<String, Object> kyc = new LinkedHashMap<>();
    public Map<String, Object> documentacion = new LinkedHashMap<>();
    public Map<String, Object> solvencia = new LinkedHashMap<>();
    public String dictamen = ""; // PRECALIFICADO | OBSERVADO | RECHAZADO
    public List<String> motivos = new ArrayList<>();

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("kyc", kyc);
        m.put("documentacion", documentacion);
        m.put("solvencia", solvencia);
        m.put("dictamen", dictamen);
        m.put("motivos", motivos);
        return m;
    }

    public static Evaluacion fromMap(Map<String, Object> m) {
        Evaluacion e = new Evaluacion();
        e.kyc = Json.mapa(m.get("kyc"));
        e.documentacion = Json.mapa(m.get("documentacion"));
        e.solvencia = Json.mapa(m.get("solvencia"));
        e.dictamen = Json.texto(m, "dictamen", "");
        for (Object o : Json.lista(m, "motivos")) {
            if (o instanceof String s) e.motivos.add(s);
        }
        return e;
    }
}
