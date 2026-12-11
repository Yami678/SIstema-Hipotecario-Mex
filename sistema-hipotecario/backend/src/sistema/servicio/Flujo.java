package sistema.servicio;

import java.util.List;

import sistema.api.ApiError;
import sistema.modelo.Expediente;
import sistema.modelo.Registro;
import sistema.modelo.Simulacion;

/**
 * Flujo del expediente con punto de control HITL (Human-in-the-Loop):
 * ninguna aprobación avanza sin la firma explícita de un responsable humano.
 */
public final class Flujo {

    private Flujo() { }

    /** Aplica una transición al expediente. Lanza ApiError con 400/409 según la regla. */
    public static Expediente transicionar(Expediente e, String accion, String responsable, String comentario) {
        if (accion == null || accion.isBlank()) {
            throw new ApiError(400, "Falta la acción de transición");
        }
        if (responsable == null || responsable.isBlank()) {
            throw new ApiError(400, "Principio HITL: se requiere el nombre de un responsable humano para \""
                    + accion.trim().toUpperCase() + "\"");
        }
        String a = accion.trim().toUpperCase();
        switch (a) {
            case "AVANZAR" -> avanzar(e, responsable, comentario);
            case "RECHAZAR" -> {
                if (!Expediente.EVALUACION.equals(e.estado)
                        && !Expediente.APROBACION_HITL.equals(e.estado)) {
                    throw new ApiError(409, "Solo se puede rechazar en estados EVALUACION o "
                            + "APROBACION_HITL (estado actual: " + e.estado + ")");
                }
                e.estado = Expediente.RECHAZADO;
                registrar(e, a, responsable, comentario);
            }
            case "APROBAR_HITL" -> {
                if (!Expediente.APROBACION_HITL.equals(e.estado)) {
                    throw new ApiError(409, "La aprobación HITL solo aplica en estado APROBACION_HITL "
                            + "(estado actual: " + e.estado + ")");
                }
                e.estado = Expediente.APROBADO;
                registrar(e, a, responsable, comentario);
            }
            default -> throw new ApiError(400, "Acción no reconocida: " + accion
                    + " (use AVANZAR, RECHAZAR o APROBAR_HITL)");
        }
        return e;
    }

    /** Avanza un paso en el flujo lineal, validando las condiciones de negocio. */
    private static void avanzar(Expediente e, String responsable, String comentario) {
        String siguiente = switch (e.estado) {
            case Expediente.CAPTURA -> Expediente.DOCUMENTACION;
            case Expediente.DOCUMENTACION -> {
                List<String> faltan = e.faltantesObligatoriosBloques1a3();
                if (!faltan.isEmpty()) {
                    throw new ApiError(409, "Faltan documentos obligatorios: " + String.join(", ", faltan));
                }
                yield Expediente.EVALUACION;
            }
            case Expediente.EVALUACION -> {
                if (e.evaluacion == null) {
                    throw new ApiError(409, "Primero evalúe el expediente (POST /evaluar)");
                }
                if (!"PRECALIFICADO".equals(e.evaluacion.dictamen)) {
                    throw new ApiError(409, "El dictamen debe ser PRECALIFICADO para avanzar "
                            + "(dictamen actual: " + e.evaluacion.dictamen + ")");
                }
                yield Expediente.APROBACION_HITL;
            }
            case Expediente.APROBACION_HITL -> throw new ApiError(409,
                    "Se requiere aprobación HITL explícita (APROBAR_HITL) para aprobar el expediente");
            case Expediente.APROBADO -> Expediente.FORMALIZACION;
            case Expediente.FORMALIZACION -> Expediente.INSCRITO;
            default -> throw new ApiError(409, "El expediente está en estado terminal: " + e.estado);
        };
        e.estado = siguiente;
        registrar(e, "AVANZAR", responsable, comentario);
    }

    /**
     * Fija la simulación de crédito en el expediente.
     * Si el expediente estaba en CAPTURA pasa a DOCUMENTACION (regla del contrato API).
     */
    public static void fijarCredito(Expediente e, Simulacion credito) {
        e.credito = credito;
        if (Expediente.CAPTURA.equals(e.estado)) {
            e.estado = Expediente.DOCUMENTACION;
        }
        registrar(e, "CREDITO_SIMULADO", "Capturista", "");
    }

    private static void registrar(Expediente e, String accion, String responsable, String comentario) {
        e.historial.add(Registro.nuevo(e.estado, accion, responsable, comentario));
    }
}
