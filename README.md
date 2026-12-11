# Sistema Hipotecario

Sistema de **originación de crédito hipotecario** para la práctica formativa.

El software implementa los cuatro bloques de documentación del proceso hipotecario
en México (requisitos checklist 2026 de Promotora Residencial), con validación KYC,
simulación de crédito **fija/variable con bonificaciones** (patrón de UX del proceso
hipotecario de ABANCA) y un flujo de aprobación con **punto de control HITL**
(Human-in-the-Loop), uno de los principios no negociables del análisis.

## Arquitectura

```
sistema-hipotecario/
├── backend/                ← API REST en Java 21 (sin dependencias externas)
│   └── src/sistema/
│       ├── Main.java             punto de entrada
│       ├── api/                  servidor HTTP + enrutador + ApiError
│       ├── kyc/Identidad.java    validación sintáctica CURP / RFC / NSS
│       ├── catalogo/             Checklist (4 bloques) y Bonificaciones
│       ├── modelo/               Expediente, Solicitante, Inmueble, Documento,
│       │                         Simulación, Evaluación, Registro (historial)
│       ├── servicio/             Simulador (francés + CAT), Evaluador (dictamen),
│       │                         Flujo (transiciones HITL)
│       ├── store/                almacén en memoria + persistencia JSON
│       └── util/                 Json propio, Util (score de Buró)
├── frontend/               ← Aplicación de escritorio en C# (Avalonia 11)
│                             wizard de 5 pasos + vista de expedientes
├── docs/                   documentación (ver «Documentación» abajo)
│   ├── API.md                  contrato REST (fuente de verdad de la integración)
│   ├── Documentacion-del-sistema.md   arquitectura, modelo de datos, reglas y flujo
│   ├── Manual-de-usuario.md     guía de uso paso a paso + solución de problemas
│   ├── *.docx · *.pdf          los dos documentos anteriores, listos para imprimir
│   └── capturas/               20 capturas de la aplicación (pantallas reales)
├── data/expedientes.json   persistencia generada por el backend
├── tests/                  suite de integración (pytest) — 72 pruebas
└── scripts/                compilar.sh · arrancar-api.sh · demo-api.sh
```

**Stack:** Java 21 (JDK `HttpServer`, JSON propio — política de licenciamiento sin
software libre de terceros) · C# / .NET 10 con Avalonia (multiplataforma) ·
persistencia JSON en disco.

## Puesta en marcha

```bash
# 1. API REST (puerto 8081)
./scripts/arrancar-api.sh

# 2. Aplicación de escritorio (en otra terminal)
cd frontend && dotnet run

# Demo de endpoints
./scripts/demo-api.sh
```

## Qué cubre el sistema

| Bloque | Contenido |
|---|---|
| **1. Solicitante** | Identificación oficial, acta de nacimiento, acta de matrimonio (mancomunado), CURP, comprobante de domicilio (≤ 3 meses), comprobantes de ingresos (nómina 3 meses + carta laboral / estados de cuenta 6 meses + declaraciones SAT), autorización Buró |
| **2. Inmueble** | Título de propiedad, certificado de libertad de gravamen, avalúo SHF, boletas de predial y agua al corriente, plano y memoria descriptiva |
| **3. Legal** | Solicitud firmada, contrato de apertura con tablas y CAT, pólizas (vida, daños, desempleo), escritura pública ante notario |
| **4. Organismos** | Infonavit, FOVISSSTE e ISSFAM (según tipo de crédito), esquemas combinados |

### Funcionalidades

- **Validación KYC**: sintaxis de CURP (18 caracteres, entidad federativa, fecha),
  RFC de persona física y NSS; detección de inconsistencia de fechas CURP ↔ RFC.
- **Simulación**: amortización francesa, tasa **fija o variable** (ajuste +0.25 pts
  desde el año 2), 5 bonificaciones con descuento de tasa, **CAT** por búsqueda
  binaria del tasador, capacidad de pago y ahorro.
- **Evaluación**: dictamen `PRECALIFICADO / OBSERVADO / RECHAZADO` con reglas de
  negocio (40% de capacidad, enganche 10%/20% Condusef, score de Buró, antigüedad
  laboral, integración documental).
- **Flujo HITL**: `CAPTURA → DOCUMENTACION → EVALUACION → APROBACION_HITL →
  APROBADO → FORMALIZACION → INSCRITO`; toda transición exige un **responsable
  humano** y queda en el historial del expediente.
- **Persistencia JSON** con datos de demostración (2 expedientes).

## Correspondencia solución – implementación

| Solución | Implementación en el sistema |
|---|---|
| Originación de crédito (LOS **PRESTO**) | Expediente, simulación, evaluación y flujo hasta la formalización |
| Validación documental y cumplimiento (**KYC**) | `kyc/Identidad` + checklist de 4 bloques |
| **BPM notarial** y registral | Estados `FORMALIZACION` e `INSCRITO` con historial |
| Principio **HITL** | Transiciones firmadas por responsable humano |
| Principio **ZDR** | Sin telemetría ni llamadas externas: todo el procesamiento es local |
| Licenciamiento sin software libre de terceros | Backend sin dependencias; frontend con paquetes NuGet con licencia comercial/Apache-2.0 de Avalonia |

## Documentación

| Documento | Contenido |
|---|---|
| [`docs/Documentacion-del-sistema.md`](docs/Documentacion-del-sistema.md) | **Documentación del sistema**: arquitectura, módulos backend/frontend, modelo de datos, reglas de negocio (KYC, simulación, dictamen), máquina de estados HITL, API, pruebas y puesta en marcha |
| [`docs/Manual-de-usuario.md`](docs/Manual-de-usuario.md) | **Manual de usuario**: puesta en marcha, recorrido de los 5 pasos, validación interactiva, solución de problemas y preguntas frecuentes |
| [`docs/API.md`](docs/API.md) | Contrato REST (fuente de verdad de la integración) |

Los dos documentos anteriores también están disponibles **con capturas de
pantalla** en formatos listos para imprimir/compartir:

| Versión | Documentación del sistema | Manual de usuario |
|---|---|---|
| Word (DOCX) | [`docs/Documentacion-del-sistema.docx`](docs/Documentacion-del-sistema.docx) | [`docs/Manual-de-usuario.docx`](docs/Manual-de-usuario.docx) |
| PDF | [`docs/Documentacion-del-sistema.pdf`](docs/Documentacion-del-sistema.pdf) | [`docs/Manual-de-usuario.pdf`](docs/Manual-de-usuario.pdf) |

> Para regenerarlos tras editar los `.md`:
> `python3 scripts/md_a_docx.py && cd docs && soffice --headless --convert-to pdf --outdir . *.docx`

### Pruebas

```bash
./scripts/arrancar-api.sh          # la API debe estar en el puerto 8081
python3 -m pytest tests/ -q        # 72 pruebas de integración
```

> La suite reinicia los datos de demostración (`POST /sembrar`) antes de cada
> prueba; respalde `data/expedientes.json` si tiene expedientes reales.

## Referencias

- Requisitos de crédito hipotecario en México (checklist 2026):
  https://info.promotoraresidencial.com/blog/requisitos-para-tramitar-tu-credito-hipotecario-en-mexico-checklist
- Diseño UX de proceso hipotecario (fija/variable + bonificaciones):
  http://martavelasco.com/web-ux-proceso-hipotecario.html
- Contrato de integración: `docs/API.md`
