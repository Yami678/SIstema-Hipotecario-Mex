package sistema.modelo;

import java.util.LinkedHashMap;
import java.util.Map;

import sistema.util.Json;

/** Inmueble que sirve de garantía hipotecaria. */
public class Inmueble {

    public String domicilio = "";
    public double valor;
    public String tipo = "NUEVO";                 // NUEVO | USADO | CONSTRUCCION
    public String tipoCredito = "BANCARIO";       // BANCARIO | INFONAVIT | FOVISSSTE | ISSFAM | COMBINADO

    public static Inmueble fromMap(Map<String, Object> m) {
        Inmueble i = new Inmueble();
        i.domicilio = Json.texto(m, "domicilio", "");
        i.valor = Json.numero(m, "valor", 0);
        i.tipo = Json.texto(m, "tipo", "NUEVO");
        i.tipoCredito = Json.texto(m, "tipoCredito", "BANCARIO");
        return i;
    }

    public Map<String, Object> toMap() {
        Map<String, Object> m = new LinkedHashMap<>();
        m.put("domicilio", domicilio);
        m.put("valor", valor);
        m.put("tipo", tipo);
        m.put("tipoCredito", tipoCredito);
        return m;
    }
}
