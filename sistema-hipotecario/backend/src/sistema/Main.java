package sistema;

import java.util.concurrent.CountDownLatch;

import sistema.api.ServidorApi;
import sistema.store.Almacen;
import sistema.store.Semilla;

/**
 * Sistema Hipotecario — punto de entrada del backend Java.
 *
 * Originación de crédito hipotecario: captura de expediente, validación KYC,
 * checklist documental, simulación (fija/variable con bonificaciones), evaluación
 * de solvencia y flujo de aprobación con punto de control HITL.
 */
public final class Main {

    public static void main(String[] args) throws Exception {
        System.out.println("=====================================================");
        System.out.println("  Sistema Hipotecario");
        System.out.println("  Backend Java (API REST, sin dependencias externas)");
        System.out.println("=====================================================");

        Almacen.cargar();
        if (Almacen.total() == 0) {
            Semilla.sembrar();
        }

        ServidorApi.arrancar();

        // El proceso permanece vivo atendiendo la API (Ctrl+C para detener).
        new CountDownLatch(1).await();
    }
}
