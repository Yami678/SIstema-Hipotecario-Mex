package sistema.store;

import java.time.LocalDate;
import java.time.format.DateTimeFormatter;

import sistema.catalogo.Checklist;
import sistema.modelo.Documento;
import sistema.modelo.Expediente;
import sistema.modelo.Inmueble;
import sistema.modelo.Registro;
import sistema.modelo.Solicitante;
import sistema.modelo.Simulacion;
import sistema.servicio.Evaluador;
import sistema.servicio.Flujo;
import sistema.servicio.Simulador;
import sistema.util.Util;

/** Datos de demostración del sistema. */
public final class Semilla {

    private Semilla() { }

    private static final DateTimeFormatter F = DateTimeFormatter.ofPattern("yyyy-MM-dd");

    public static void sembrar() {
        Almacen.reiniciar();
        almacenaExpedienteAprobable();
        almacenaExpedienteCaptura();
        Almacen.persistir();
        System.out.println("[Semilla] " + Almacen.total() + " expediente(s) de demostración creados");
    }

    /** EXP-0001: asalariado, expediente íntegro, dictamen PRECALIFICADO, esperando firma HITL. */
    private static void almacenaExpedienteAprobable() {
        Expediente e = new Expediente();
        e.id = Almacen.nuevoId();
        e.fechaCreacion = Util.ahora();

        Solicitante s = new Solicitante();
        s.nombre = "María López García";
        s.curp = "GABS010188MDFRSL09";
        s.rfc = "GABS880101AB9";
        s.nss = "88010112345";
        s.tipoIngreso = "ASALARIADO";
        s.ingresoMensual = 45000;
        s.empresa = "Grupo Industrial del Pacífico, S.A. de C.V.";
        s.puesto = "Analista de operaciones";
        s.fechaIngreso = "2022-03-01";
        s.antiguedadAnios = 4;
        s.domicilio = "Av. Constitución 1230, Los Mochis, Sinaloa";
        s.mancomunado = false;
        s.autorizacionBuro = true;
        s.comprobanteDomicilioFecha = LocalDate.now().minusDays(20).format(F);
        e.solicitante = s;

        Inmueble i = new Inmueble();
        i.domicilio = "Calle Robles 456, Fracc. Los Pinos, Los Mochis, Sinaloa";
        i.valor = 1800000;
        i.tipo = "NUEVO";
        i.tipoCredito = "BANCARIO";
        e.inmueble = i;

        e.documentos = Checklist.generar(s, i);
        for (Documento d : e.documentos) {
            if (d.obligatorio) {
                d.entregado = true;
                d.vigente = true;
                d.fechaEntrega = LocalDate.now().minusDays(10).format(F);
            }
        }

        e.historial.add(Registro.nuevo(e.estado, "CREACION", "Capturista", "Expediente de demostración"));

        Simulacion.Solicitud q = new Simulacion.Solicitud();
        q.valorInmueble = 1800000;
        q.enganche = 360000;
        q.plazoMeses = 240;
        q.tasaAnual = 10.5;
        q.tipoTasa = "FIJA";
        q.ingresoMensual = 45000;
        q.bonificaciones.add("NOMINA");
        q.bonificaciones.add("ENGANCHE_20");
        Flujo.fijarCredito(e, Simulador.simular(q));

        Evaluador.evaluar(e);
        Flujo.transicionar(e, "AVANZAR", "Lic. Alberto Ramírez Arellano",
                "Documentación íntegra y dictamen PRECALIFICADO; pasa a aprobación");

        Almacen.almacenar(e);
    }

    /** EXP-0002: independiente con Infonavit, en captura, con pocos documentos. */
    private static void almacenaExpedienteCaptura() {
        Expediente e = new Expediente();
        e.id = Almacen.nuevoId();
        e.fechaCreacion = Util.ahora();

        Solicitante s = new Solicitante();
        s.nombre = "Juan Pedro Ramírez Soto";
        s.curp = "RAMJ120590HNLTRS05";
        s.rfc = "RAMJ900512K73";
        s.nss = "90051267890";
        s.tipoIngreso = "INDEPENDIENTE";
        s.ingresoMensual = 62000;
        s.empresa = "Autónomo (taller mecánico)";
        s.puesto = "Propietario";
        s.fechaIngreso = "2019-06-15";
        s.antiguedadAnios = 7;
        s.domicilio = "Calle Hidalgo 89, Los Mochis, Sinaloa";
        s.mancomunado = true;
        s.autorizacionBuro = true;
        s.comprobanteDomicilioFecha = LocalDate.now().minusDays(45).format(F);
        e.solicitante = s;

        Inmueble i = new Inmueble();
        i.domicilio = "Av. Universitarios 210, Los Mochis, Sinaloa";
        i.valor = 1250000;
        i.tipo = "USADO";
        i.tipoCredito = "INFONAVIT";
        e.inmueble = i;

        e.documentos = Checklist.generar(s, i);
        // Solo los tres primeros documentos entregados (faltan muchos).
        int vistos = 0;
        for (Documento d : e.documentos) {
            if (vistos < 3 && d.obligatorio) {
                d.entregado = true;
                d.vigente = true;
                d.fechaEntrega = LocalDate.now().minusDays(5).format(F);
                vistos++;
            }
        }

        e.historial.add(Registro.nuevo(e.estado, "CREACION", "Capturista",
                "Alta de expediente; pendiente integración documental"));
        Almacen.almacenar(e);
    }
}
