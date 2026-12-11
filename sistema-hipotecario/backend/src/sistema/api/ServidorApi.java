package sistema.api;

import com.sun.net.httpserver.HttpExchange;
import com.sun.net.httpserver.HttpServer;

import java.io.IOException;
import java.io.OutputStream;
import java.net.InetSocketAddress;
import java.nio.charset.StandardCharsets;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import java.util.concurrent.Executors;

import sistema.catalogo.Checklist;
import sistema.kyc.Identidad;
import sistema.modelo.Expediente;
import sistema.modelo.Inmueble;
import sistema.modelo.Registro;
import sistema.modelo.Solicitante;
import sistema.modelo.Simulacion;
import sistema.servicio.Evaluador;
import sistema.servicio.Flujo;
import sistema.servicio.Simulador;
import sistema.store.Almacen;
import sistema.store.Semilla;
import sistema.util.Json;

/**
 * API REST del sistema hipotecario (JDK HttpServer, sin dependencias externas).
 * Implementa el contrato documentado en docs/API.md.
 */
public final class ServidorApi {

    public static final int PUERTO = 8081;

    private ServidorApi() { }

    public static void arrancar() throws IOException {
        HttpServer servidor = HttpServer.create(new InetSocketAddress(PUERTO), 0);
        servidor.createContext("/api", ServidorApi::manejar);
        servidor.setExecutor(Executors.newFixedThreadPool(8));
        servidor.start();
        System.out.println("[API] Escuchando en http://localhost:" + PUERTO + "/api");
    }

    /* ============================== Enrutador ============================== */

    private static void manejar(HttpExchange ex) {
        try {
            cabecerasCors(ex);
            if ("OPTIONS".equalsIgnoreCase(ex.getRequestMethod())) {
                ex.sendResponseHeaders(204, -1);
                return;
            }
            String ruta = ex.getRequestURI().getPath();
            String rel = ruta.startsWith("/api") ? ruta.substring(4) : ruta;
            if (rel.isEmpty()) rel = "/";
            String[] seg = rel.split("/");
            String metodo = ex.getRequestMethod().toUpperCase();
            String raiz = seg.length > 1 ? seg[1] : "";
            System.out.println("[API] " + metodo + " " + ruta);

            switch (raiz) {
                case "saludo" -> {
                    enviar(ex, 200, Map.of(
                            "mensaje", "API Sistema Hipotecario",
                            "version", "1.0"));
                }
                case "kyc" -> {
                    exigir(metodo, "POST");
                    if (seg.length < 3 || !"validar".equals(seg[2])) {
                        throw new ApiError(404, "Ruta no encontrada: " + rel);
                    }
                    Map<String, Object> cuerpo = Json.objeto(cuerpo(ex));
                    Identidad.Resultado r = Identidad.validar(
                            Json.texto(cuerpo, "curp", ""),
                            Json.texto(cuerpo, "rfc", ""),
                            Json.texto(cuerpo, "nss", ""));
                    enviar(ex, 200, r.toMap());
                }
                case "simulacion" -> {
                    exigir(metodo, "POST");
                    Simulacion.Solicitud q = Simulacion.Solicitud.fromMap(Json.objeto(cuerpo(ex)));
                    Simulacion r = Simulador.simular(q);
                    if (!r.errores.isEmpty()) {
                        Map<String, Object> err = new LinkedHashMap<>();
                        err.put("error", String.join(" | ", r.errores));
                        err.put("errores", r.errores);
                        err.put("status", 400);
                        enviar(ex, 400, err);
                        return;
                    }
                    enviar(ex, 200, r.toMap());
                }
                case "sembrar" -> {
                    exigir(metodo, "POST");
                    Semilla.sembrar();
                    enviar(ex, 200, Map.of("expedientes", Almacen.total()));
                }
                case "expedientes" -> manejarExpedientes(ex, metodo, seg, rel);
                default -> throw new ApiError(404, "Ruta no encontrada: " + rel);
            }
        } catch (ApiError e) {
            error(ex, e.status(), e.getMessage());
        } catch (Json.JsonException e) {
            error(ex, 400, "JSON inválido: " + e.getMessage());
        } catch (Exception e) {
            e.printStackTrace();
            error(ex, 500, "Error interno: " + e.getMessage());
        }
    }

    private static void manejarExpedientes(HttpExchange ex, String metodo, String[] seg, String rel)
            throws IOException {
        // /expedientes            → GET lista | POST crear
        // /expedientes/{id}       → GET detalle
        // /expedientes/{id}/documentos/{clave} → PATCH
        // /expedientes/{id}/credito|evaluar|transiciones → POST
        if (seg.length == 2) {
            if ("GET".equals(metodo)) {
                var lista = Almacen.todos().stream().map(Expediente::resumen).toList();
                enviar(ex, 200, lista);
                return;
            }
            if ("POST".equals(metodo)) {
                enviar(ex, 200, crear(Json.objeto(cuerpo(ex))));
                return;
            }
            throw new ApiError(405, "Método no permitido: " + metodo);
        }

        String id = seg[2];
        Expediente e = Almacen.buscar(id);

        if (seg.length == 3) {
            exigir(metodo, "GET");
            enviar(ex, 200, e.toMap());
            return;
        }

        String accion = seg[3];
        switch (accion) {
            case "documentos" -> {
                exigir(metodo, "PATCH");
                if (seg.length < 5) throw new ApiError(400, "Falta la clave del documento");
                var d = e.buscarDocumento(seg[4]);
                if (d == null) throw new ApiError(404, "Documento no encontrado: " + seg[4]);
                Map<String, Object> cuerpo = Json.objeto(cuerpo(ex));
                d.entregado = Json.booleano(cuerpo, "entregado", d.entregado);
                d.vigente = Json.booleano(cuerpo, "vigente", d.vigente);
                d.fechaEntrega = Json.texto(cuerpo, "fechaEntrega", d.fechaEntrega);
                d.observaciones = Json.texto(cuerpo, "observaciones", d.observaciones);
                if (d.entregado && d.fechaEntrega.isBlank()) {
                    d.fechaEntrega = sistema.util.Util.ahora().substring(0, 10);
                }
                Almacen.almacenar(e);
                enviar(ex, 200, e.toMap());
            }
            case "credito" -> {
                exigir(metodo, "POST");
                Simulacion.Solicitud q = Simulacion.Solicitud.fromMap(Json.objeto(cuerpo(ex)));
                Simulacion r = Simulador.simular(q);
                if (!r.errores.isEmpty()) {
                    Map<String, Object> err = new LinkedHashMap<>();
                    err.put("error", String.join(" | ", r.errores));
                    err.put("errores", r.errores);
                    err.put("status", 400);
                    enviar(ex, 400, err);
                    return;
                }
                Flujo.fijarCredito(e, r);
                Almacen.almacenar(e);
                enviar(ex, 200, e.toMap());
            }
            case "evaluar" -> {
                exigir(metodo, "POST");
                var ev = Evaluador.evaluar(e);
                Almacen.almacenar(e);
                enviar(ex, 200, ev.toMap());
            }
            case "transiciones" -> {
                exigir(metodo, "POST");
                Map<String, Object> cuerpo = Json.objeto(cuerpo(ex));
                Flujo.transicionar(e,
                        Json.texto(cuerpo, "accion", ""),
                        Json.texto(cuerpo, "responsable", ""),
                        Json.texto(cuerpo, "comentario", ""));
                Almacen.almacenar(e);
                enviar(ex, 200, e.toMap());
            }
            default -> throw new ApiError(404, "Ruta no encontrada: " + rel);
        }
    }

    /** Crea un expediente nuevo a partir de los datos de solicitante e inmueble. */
    private static Map<String, Object> crear(Map<String, Object> cuerpo) {
        Solicitante s = Solicitante.fromMap(Json.mapa(cuerpo.get("solicitante")));
        Inmueble i = Inmueble.fromMap(Json.mapa(cuerpo.get("inmueble")));

        if (s.nombre.isBlank()) throw new ApiError(400, "El nombre del solicitante es obligatorio");
        if (s.curp.isBlank()) throw new ApiError(400, "La CURP del solicitante es obligatoria");
        if (s.rfc.isBlank()) throw new ApiError(400, "El RFC del solicitante es obligatorio");
        if (s.nss.isBlank()) throw new ApiError(400, "El NSS del solicitante es obligatorio");
        if (i.valor <= 0) throw new ApiError(400, "El valor del inmueble debe ser mayor a cero");

        Expediente e = new Expediente();
        e.id = Almacen.nuevoId();
        e.estado = Expediente.CAPTURA;
        e.fechaCreacion = sistema.util.Util.ahora();
        e.solicitante = s;
        e.inmueble = i;
        e.documentos = Checklist.generar(s, i);
        e.historial.add(Registro.nuevo(e.estado, "CREACION", "Capturista", "Alta de expediente"));
        Almacen.almacenar(e);
        return e.toMap();
    }

    /* ============================== Utilidades HTTP ============================== */

    private static String cuerpo(HttpExchange ex) throws IOException {
        try (var is = ex.getRequestBody()) {
            return new String(is.readAllBytes(), StandardCharsets.UTF_8);
        }
    }

    private static void exigir(String metodo, String esperado) {
        if (!esperado.equalsIgnoreCase(metodo)) {
            throw new ApiError(405, "Método no permitido: " + metodo + " (se esperaba " + esperado + ")");
        }
    }

    private static void cabecerasCors(HttpExchange ex) {
        ex.getResponseHeaders().set("Access-Control-Allow-Origin", "*");
        ex.getResponseHeaders().set("Access-Control-Allow-Methods", "GET, POST, PATCH, OPTIONS");
        ex.getResponseHeaders().set("Access-Control-Allow-Headers", "Content-Type");
    }

    private static void enviar(HttpExchange ex, int status, Object dato) throws IOException {
        byte[] bytes = Json.escribir(dato).getBytes(StandardCharsets.UTF_8);
        ex.getResponseHeaders().set("Content-Type", "application/json; charset=utf-8");
        ex.sendResponseHeaders(status, bytes.length);
        try (OutputStream os = ex.getResponseBody()) {
            os.write(bytes);
        }
    }

    private static void error(HttpExchange ex, int status, String mensaje) {
        try {
            enviar(ex, status, Map.of("error", mensaje == null ? "Error" : mensaje, "status", status));
        } catch (IOException ignored) { }
    }
}
