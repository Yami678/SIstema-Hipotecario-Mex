package sistema.store;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.util.ArrayList;
import java.util.Comparator;
import java.util.List;
import java.util.Map;
import java.util.concurrent.ConcurrentHashMap;
import java.util.concurrent.atomic.AtomicInteger;

import sistema.api.ApiError;
import sistema.modelo.Expediente;
import sistema.util.Json;

/**
 * Almacén de expedientes en memoria con persistencia a JSON
 * (archivo data/expedientes.json). Sin dependencias externas.
 */
public final class Almacen {

    private static final Map<String, Expediente> DATOS = new ConcurrentHashMap<>();
    private static final AtomicInteger SECUENCIA = new AtomicInteger(0);
    private static final Path ARCHIVO = Paths.get("data", "expedientes.json");

    private Almacen() { }

    /** Genera el siguiente identificador correlativo EXP-000N. */
    public static String nuevoId() {
        return String.format("EXP-%04d", SECUENCIA.incrementAndGet());
    }

    /** Todos los expedientes ordenados por id. */
    public static List<Expediente> todos() {
        List<Expediente> l = new ArrayList<>(DATOS.values());
        l.sort(Comparator.comparing(e -> e.id));
        return l;
    }

    /** Busca por id; lanza ApiError 404 si no existe. */
    public static Expediente buscar(String id) {
        Expediente e = DATOS.get(id);
        if (e == null) throw new ApiError(404, "Expediente no encontrado: " + id);
        return e;
    }

    /** Guarda (o actualiza) el expediente y persiste el almacén. */
    public static void almacenar(Expediente e) {
        DATOS.put(e.id, e);
        persistir();
    }

    /** Vacía el almacén (para resembrar). */
    public static void reiniciar() {
        DATOS.clear();
        SECUENCIA.set(0);
    }

    /** Escribe todo el almacén a data/expedientes.json. */
    public static void persistir() {
        try {
            Files.createDirectories(ARCHIVO.getParent());
            List<Object> lista = new ArrayList<>();
            for (Expediente e : todos()) lista.add(e.toMap());
            Files.writeString(ARCHIVO, Json.escribir(lista), StandardCharsets.UTF_8);
        } catch (IOException ex) {
            System.err.println("[Almacen] No se pudo guardar: " + ex.getMessage());
        }
    }

    /** Carga los expedientes desde disco si el archivo existe. */
    public static void cargar() {
        if (!Files.exists(ARCHIVO)) return;
        try {
            String txt = Files.readString(ARCHIVO, StandardCharsets.UTF_8).trim();
            if (txt.isEmpty()) return;
            int max = 0;
            for (Object o : Json.lista(Json.parse(txt))) {
                Expediente e = Expediente.fromMap(Json.mapa(o));
                if (e.id.isEmpty()) continue;
                DATOS.put(e.id, e);
                try {
                    max = Math.max(max, Integer.parseInt(e.id.substring(4)));
                } catch (Exception ignored) { }
            }
            SECUENCIA.set(max);
            System.out.println("[Almacen] " + DATOS.size() + " expediente(s) cargados desde "
                    + ARCHIVO.toAbsolutePath());
        } catch (Exception ex) {
            System.err.println("[Almacen] Archivo ilegible, se inicia vacío: " + ex.getMessage());
            DATOS.clear();
            SECUENCIA.set(0);
        }
    }

    /** Número de expedientes. */
    public static int total() {
        return DATOS.size();
    }

    /** Mapa utilitario (no usado por la API pública). */
    public static Map<String, Expediente> mapaInterno() {
        return DATOS;
    }
}
