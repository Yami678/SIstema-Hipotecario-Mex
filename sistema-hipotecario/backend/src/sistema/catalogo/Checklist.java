package sistema.catalogo;

import java.util.ArrayList;
import java.util.List;

import sistema.modelo.Documento;
import sistema.modelo.Inmueble;
import sistema.modelo.Solicitante;

/**
 * Catálogo documental del expediente hipotecario, con base en los requisitos
 * de crédito hipotecario en México (Promotora Residencial, checklist 2026).
 *
 * Bloques:
 *  1_SOLICITANTE — documentación de la persona física
 *  2_INMUEBLE    — documentación del inmueble (garantía)
 *  3_LEGAL       — formalización y seguros
 *  4_ORGANISMOS  — organismos de vivienda (opcional/mixto)
 */
public final class Checklist {

    private Checklist() { }

    /** Genera los documentos del expediente según el perfil del solicitante y el tipo de crédito. */
    public static List<Documento> generar(Solicitante s, Inmueble i) {
        List<Documento> docs = new ArrayList<>();

        /* ---------- Bloque 1: documentación del solicitante ---------- */
        docs.add(doc("1_SOLICITANTE", "IDENTIFICACION_OFICIAL",
                "Identificación oficial vigente (INE, pasaporte vigente o cédula profesional)", true));
        docs.add(doc("1_SOLICITANTE", "ACTA_NACIMIENTO", "Acta de nacimiento", true));
        docs.add(doc("1_SOLICITANTE", "ACTA_MATRIMONIO",
                "Acta de matrimonio (crédito mancomunado o conyugal)", s.mancomunado));
        docs.add(doc("1_SOLICITANTE", "CURP", "Clave Única de Registro de Población (CURP)", true));
        docs.add(doc("1_SOLICITANTE", "COMPROBANTE_DOMICILIO",
                "Comprobante de domicilio reciente (luz, agua o predial, máx. 3 meses)", true));

        if ("INDEPENDIENTE".equalsIgnoreCase(s.tipoIngreso)) {
            docs.add(doc("1_SOLICITANTE", "ESTADOS_CUENTA",
                    "Estados de cuenta bancarios de los últimos 6 meses", true));
            docs.add(doc("1_SOLICITANTE", "DECLARACIONES_FISCAL",
                    "Declaración de ISR del último año o constancia de situación fiscal (SAT)", true));
        } else {
            docs.add(doc("1_SOLICITANTE", "RECIBOS_NOMINA",
                    "Recibos de nómina membretados de los últimos 3 meses", true));
            docs.add(doc("1_SOLICITANTE", "CARTA_LABORAL",
                    "Carta laboral con puesto, sueldo y antigüedad firmada por RH", true));
        }
        docs.add(doc("1_SOLICITANTE", "AUTORIZACION_BURO",
                "Autorización para consulta de historial crediticio (Buró/Círculo de Crédito)", true));

        /* ---------- Bloque 2: documentación del inmueble ---------- */
        docs.add(doc("2_INMUEBLE", "TITULO_PROPIEDAD",
                "Título de propiedad (escritura pública inscrita en el RPP)", true));
        docs.add(doc("2_INMUEBLE", "LIBERTAD_GRAVAMEN",
                "Certificado de libertad de gravamen", true));
        docs.add(doc("2_INMUEBLE", "AVALUO_SHF",
                "Avalúo comercial de perito valuador registrado ante la SHF", true));
        docs.add(doc("2_INMUEBLE", "PREDIAL_AGUA",
                "Boletas de predial y agua del año en curso al corriente", true));
        docs.add(doc("2_INMUEBLE", "PLANO_ARQUITECTONICO",
                "Plano arquitectónico y memoria descriptiva", false));

        /* ---------- Bloque 3: documentación legal y formalización ---------- */
        docs.add(doc("3_LEGAL", "SOLICITUD_CREDITO",
                "Solicitud formal de crédito firmada por el acreditado", true));
        docs.add(doc("3_LEGAL", "CONTRATO_APERTURA",
                "Contrato de apertura de crédito (tablas de amortización, tasas y CAT)", true));
        docs.add(doc("3_LEGAL", "SEGURO_VIDA", "Póliza de seguro de vida", true));
        docs.add(doc("3_LEGAL", "SEGURO_DANOS", "Póliza de seguro de daños del inmueble", true));
        docs.add(doc("3_LEGAL", "SEGURO_DESEMPLEO", "Póliza de seguro de desempleo", true));
        docs.add(doc("3_LEGAL", "ESCRITURA_NOTARIAL",
                "Escritura pública de compraventa e hipoteca ante Notario Público", true));

        /* ---------- Bloque 4: organismos de vivienda (opcional o mixto) ---------- */
        String credito = i.tipoCredito == null ? "BANCARIO" : i.tipoCredito.toUpperCase();
        if (credito.equals("INFONAVIT") || credito.equals("COMBINADO")) {
            docs.add(doc("4_ORGANISMOS", "INFONAVIT_RETENCION",
                    "Infonavit: constancia de retención de descuentos", credito.equals("INFONAVIT")));
            docs.add(doc("4_ORGANISMOS", "INFONAVIT_MOVIMIENTOS",
                    "Infonavit: resumen de movimientos de la subcuenta", credito.equals("INFONAVIT")));
            docs.add(doc("4_ORGANISMOS", "INFONAVIT_SUSPENSION",
                    "Infonavit: aviso de suspensión o retención", credito.equals("INFONAVIT")));
        }
        if (credito.equals("FOVISSSTE") || credito.equals("COMBINADO")) {
            docs.add(doc("4_ORGANISMOS", "FOVISSSTE_TALON",
                    "FOVISSSTE: talón de pago de la última quincena", credito.equals("FOVISSSTE")));
            docs.add(doc("4_ORGANISMOS", "FOVISSSTE_SERVICIOS",
                    "FOVISSSTE: certificado de servicios", credito.equals("FOVISSSTE")));
            docs.add(doc("4_ORGANISMOS", "FOVISSSTE_EXPEDIENTE",
                    "FOVISSSTE: expediente electrónico de la institución", credito.equals("FOVISSSTE")));
        }
        if (credito.equals("ISSFAM")) {
            docs.add(doc("4_ORGANISMOS", "ISSFAM_F16DV", "ISSFAM: formato de solicitud F16DV", true));
            docs.add(doc("4_ORGANISMOS", "ISSFAM_SERVICIOS", "ISSFAM: certificado de servicios", true));
            docs.add(doc("4_ORGANISMOS", "ISSFAM_PERCEPCIONES", "ISSFAM: certificado de percepciones", true));
        }
        return docs;
    }

    private static Documento doc(String bloque, String clave, String nombre, boolean obligatorio) {
        Documento d = new Documento();
        d.bloque = bloque;
        d.clave = clave;
        d.nombre = nombre;
        d.obligatorio = obligatorio;
        d.entregado = false;
        d.vigente = false;
        return d;
    }

    /** Nombre de presentación de un bloque. */
    public static String nombreBloque(String bloque) {
        return switch (bloque) {
            case "1_SOLICITANTE" -> "1. Documentación del solicitante";
            case "2_INMUEBLE" -> "2. Documentación del inmueble (garantía)";
            case "3_LEGAL" -> "3. Documentación legal y de formalización";
            case "4_ORGANISMOS" -> "4. Organismos de vivienda (opcional)";
            default -> bloque;
        };
    }
}
