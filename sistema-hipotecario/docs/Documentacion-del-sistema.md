# Documentación del Sistema Hipotecario

> Documento técnico de referencia del sistema de **originación de crédito
> hipotecario** con supervisión HITL. Complementa el contrato REST
> ([`API.md`](API.md)) y el manual de usuario ([`Manual-de-usuario.md`](Manual-de-usuario.md)).

---

## 1. Visión general

El sistema cubre el ciclo completo de originación de un crédito hipotecario en
México, desde la captura del solicitante hasta la inscripción de la escritura,
pasando por validación KYC, checklist documental, simulación de crédito,
evaluación con dictamen y un flujo de aprobación con **punto de control
HITL** (*Human-in-the-Loop*): ninguna aprobación avanza sin la firma explícita
de un responsable humano, y toda transición queda en el historial.

**Características:**

- Dos procesos separados: **API REST** (Java) y **aplicación de escritorio** (C#/Avalonia) que se comunican por HTTP en `localhost:8081`.
- Procesamiento **100 % local** (principio ZDR: sin telemetría ni llamadas externas).
- Persistencia en archivo JSON (`data/expedientes.json`).
- Sin dependencias de terceros en el backend (JDK `HttpServer` + serializador JSON propio).

---

## 2. Arquitectura

```
┌──────────────────────────────┐        HTTP/JSON (localhost:8081)       ┌──────────────────────────────┐
│  Frontend — Avalonia / .NET  │ ─────────────────────────────────────► │  Backend — Java 21           │
│  wizard de 5 pasos           │ ◄───────────────────────────────────── │  API REST + motor de dominio │
│  (Views + ViewModels MVVM)   │                                        │  (kyc · simulación · flujo)  │
└──────────────────────────────┘                                        └──────────────┬───────────────┘
                                                                                       │
                                                                            ┌──────────▼──────────┐
                                                                            │ data/expedientes.json│
                                                                            └─────────────────────┘
```

### 2.1 Estructura de directorios

```
sistema-hipotecario/
├── backend/src/sistema/
│   ├── Main.java             punto de entrada (arranca ServidorApi)
│   ├── api/
│   │   ├── ServidorApi.java  HttpServer, enrutador, manejo de errores, CORS
│   │   └── ApiError.java     error de negocio → status HTTP
│   ├── kyc/Identidad.java    validación sintáctica CURP / RFC / NSS
│   ├── catalogo/
│   │   ├── Checklist.java    19 documentos en 4 bloques (catálogo)
│   │   └── Bonificaciones.java 5 bonificaciones de tasa
│   ├── modelo/
│   │   ├── Expediente.java   agregado raíz + estados del flujo
│   │   ├── Solicitante.java  datos personales, laborales y score de Buró
│   │   ├── Inmueble.java     datos del inmueble y tipo de crédito
│   │   ├── Documento.java    ítem del checklist (entregado/vigente)
│   │   ├── Simulacion.java   resultado de la simulación + tabla
│   │   ├── Evaluacion.java   dictamen, motivos, KYC, documentación, solvencia
│   │   └── Registro.java     entrada del historial HITL
│   ├── servicio/
│   │   ├── Simulador.java    amortización francesa, CAT, bonificaciones
│   │   ├── Evaluador.java    motor de dictamen (reglas de negocio)
│   │   └── Flujo.java        transiciones de estado con control HITL
│   ├── store/
│   │   ├── Almacen.java      repositorio en memoria + persistencia JSON
│   │   └── Semilla.java      datos de demostración (2 expedientes)
│   └── util/
│       ├── Json.java         parser/serializador JSON propio
│       └── Util.java         score de Buró, redondeo, fechas
│
├── frontend/
│   ├── App.axaml             estilos globales de la aplicación
│   ├── Views/                vistas Avalonia (XAML)
│   │   ├── MainWindow.axaml      contenedor + pestañas
│   │   ├── WizardView.axaml      stepper de 5 pasos + mensajes
│   │   ├── SolicitanteView.axaml paso 1 (captura + validación KYC)
│   │   ├── InmuebleView.axaml    paso 2 (inmueble + checklist)
│   │   ├── SimulacionView.axaml  paso 3 (simulación)
│   │   ├── ResultadoView.axaml   paso 4 (resultado e indicadores)
│   │   ├── EvaluacionView.axaml  paso 5 (dictamen + transiciones HITL)
│   │   └── ExpedientesView.axaml listado y detalle de expedientes
│   ├── ViewModels/           MVVM a mano (ObservableObject + RelayCommand)
│   ├── Models/Dtos.cs        DTO de la API (JSON → objetos)
│   ├── Services/ApiClient.cs cliente HTTP único (BaseUrl = localhost:8081/api)
│   └── Infrastructure/       Sintaxis.cs (validación local), comandos, utilidades
│
├── tests/                    suite de integración (pytest) contra la API viva
├── scripts/                  compilar.sh · arrancar-api.sh · demo-api.sh
├── data/expedientes.json     persistencia (se regenera con POST /sembrar)
└── docs/                     API.md · Documentacion-del-sistema.md · Manual-de-usuario.md
```

### 2.2 Decisiones de diseño

| Decisión | Motivo |
|---|---|
| Backend sin dependencias externas | Política de licenciamiento: sin software libre de terceros |
| JSON propio (`util/Json`) | Misma razón; evita Gson/Jackson |
| Puerto **8081** | El 8080 está ocupado por otros servicios en la máquina de desarrollo |
| Cliente HTTP único en el frontend | Un solo punto de configuración (`ApiClient.BaseUrl`) |
| Validación local duplicada en el cliente (`Sintaxis.cs`) | Retroalimentación inmediata al escribir, sin depender de la red; espejo exacto de `kyc/Identidad.java` |
| MVVM a mano (sin framework) | Control total y dependencias mínimas |
| Suite de integración contra API viva | Valida el contrato real de `docs/API.md` |

---

## 3. Modelo de datos

### 3.1 Expediente (agregado raíz)

```
Expediente
├── id                    "EXP-0001"
├── estado                máquina de estados (sección 5)
├── fechaCreacion         "AAAA-MM-DD"
├── solicitante           Solicitante
├── inmueble              Inmueble
├── documentos[]          Documento (19 ítems del checklist)
├── credito               Simulacion | null
├── evaluacion            Evaluacion | null
└── historial[]           Registro (transiciones HITL)
```

### 3.2 Solicitante

| Campo | Tipo | Notas |
|---|---|---|
| `nombre`, `curp`, `rfc`, `nss` | string | identificadores; validados por KYC |
| `tipoIngreso` | `ASALARIADO` / `INDEPENDIENTE` / ... | |
| `ingresoMensual`, `empresa`, `puesto`, `fechaIngreso`, `antiguedadAnios` | numérico/cadena | antigüedad mínima: **2 años** |
| `domicilio`, `mancomunado` | string/bool | |
| `autorizacionBuro` | bool | **obligatoria**; sin ella se rechaza |
| `comprobanteDomicilioFecha` | fecha | aviso si tiene **más de 90 días** |
| `scoreBuro`, `riesgoBuro` | numérico/enum | calculados en la evaluación |

### 3.3 Documento (checklist)

| Campo | Tipo | Notas |
|---|---|---|
| `bloque` | `1_SOLICITANTE` \| `2_INMUEBLE` \| `3_LEGAL` \| `4_ORGANISMOS` | |
| `clave` | string | identificador estable p. ej. `CURP`, `AVALUO_SHF` |
| `nombre`, `obligatorio` | string/bool | el bloque 4 es opcional/mixto |
| `entregado`, `vigente` | bool | editables desde el frontend |
| `fechaEntrega`, `observaciones` | string | |

> Un documento está **completo** cuando es `entregado && vigente`. Al marcar
> `entregado` sin fecha, el backend rellena `fechaEntrega` con el día actual.

### 3.4 Simulación

| Campo | Origen |
|---|---|
| `valorInmueble`, `enganche`, `plazoMeses`, `tasaAnual`, `tipoTasa` | solicitud |
| `monto`, `engachePct`, `mensualidad` | calculado (francés) |
| `capacidadPagoPct`, `cumpleCapacidad40` | `mensualidad / ingresoMensual` |
| `cat`, `comisionApertura` | búsqueda binaria del tasador (comisión 0.5 %) |
| `bonificaciones[]`, `descuentoTasa`, `tasaFinal` | catálogo + piso 6.0 % |
| `tabla[]` | amortización mensual (saldo, interés, abono, pago) |
| `ahorroMensual`, `ahorroTotal` | vs. tasa sin bonificar |

### 3.5 Evaluación

```
Evaluacion
├── kyc           { curpValida, rfcValido, nssValido, errores[], advertencias[] }
├── documentacion { obligatorios, entregados, faltantes[], completo }
├── solvencia     { capacidadPagoPct, enganchePct, scoreBuro, riesgoBuro,
│                   cumpleCapacidad40, cumpleEnganche, cumpleAntiguedad }
├── dictamen      PRECALIFICADO | OBSERVADO | RECHAZADO
└── motivos[]     razones del dictamen (humanas)
```

---

## 4. Reglas de negocio

### 4.1 Validación KYC (`kyc/Identidad.java` ↔ `Infrastructure/Sintaxis.cs`)

| Identificador | Regla |
|---|---|
| **CURP** | 18 caracteres: `AAAA + ddMMyy + H/M + entidad(2) + 3 consonantes + homoclave + dígito`; fecha real; entidad federativa válida |
| **RFC** (persona física) | 13 caracteres: `AAAA + ddMMyy + 3 de homoclave`; fecha real |
| **NSS** | exactamente 11 dígitos |
| **CURP ↔ RFC** | la fecha de nacimiento debe coincidir (señal de inconsistencia) |

- Campo vacío = *pendiente* (no se marca como error hasta que se escribe algo).
- Si la API no responde, el frontend aplica la **validación local de respaldo** y el flujo no se bloquea.
- Editar cualquier identificador **invalida el sello KYC** y deshabilita *Siguiente* hasta validar de nuevo.

![Validación KYC en el frontend: resultado con los tres indicadores verdes](capturas/04_paso1_kyc.png)

*Figura 1 — El frontend replica las reglas del backend en
`Infrastructure/Sintaxis.cs` y confirma contra `kyc/Identidad.java` con el
servicio KYC (tarjeta de resultado + sello `KYC validado`).*

### 4.2 Simulación (`servicio/Simulador.java`)

- Amortización **francesa** (pago mensual constante).
- **Tasa fija** o **variable**: +0.25 puntos a partir del año 2.
- **Piso de tasa**: 6.0 % anual; el descuento es la suma de bonificaciones aplicadas.

| clave | bonificación | descuento |
|---|---|---|
| `NOMINA` | Nómina en la entidad | 0.25 pts |
| `SEGURO_VIDA` | Contrata seguro de vida | 0.20 pts |
| `ENGANCHE_20` | Enganche ≥ 20 % | 0.30 pts |
| `PLAZO_CORTO` | Plazo ≤ 15 años | 0.15 pts |
| `CLIENTE_EXISTENTE` | Antigüedad ≥ 2 años | 0.10 pts |

- **CAT** por búsqueda binaria de la tasa que iguala el neto desembolsado
  (crédito − comisión de apertura 0.5 %) con el valor presente de los pagos.

### 4.3 Dictamen (`servicio/Evaluador.java`)

Se evalúa en este orden; **cualquier motivo de rechazo gana**:

| Condición | Dictamen |
|---|---|
| KYC inválido (CURP/RFC/NSS) | **RECHAZADO** |
| Sin autorización para consulta a Buró | **RECHAZADO** |
| Capacidad de pago > 40 % de los ingresos | **RECHAZADO** |
| Enganche < 10 % (mínimo legal/Condusef) | **RECHAZADO** |
| Score de Buró < 600 | **RECHAZADO** |
| Sin simulación de crédito | **OBSERVADO** |
| Enganche entre 10 % y 20 % (recomendación Condusef) | **OBSERVADO** |
| Faltan documentos obligatorios de los bloques 1–3 | **OBSERVADO** |
| Antigüedad laboral < 2 años | **OBSERVADO** |
| Aviso de comprobante de domicilio > 90 días / fecha inválida | **OBSERVADO** |
| Faltan documentos del bloque 4 (organismo) | **OBSERVADO** |
| Ninguna de las anteriores | **PRECALIFICADO** |

### 4.4 Integración documental

- **Obligatorios** (bloques 1–3) bloquean el avance de `DOCUMENTACION → EVALUACION`.
- El bloque 4 (`4_ORGANISMOS`) es opcional: su faltante solo genera *OBSERVADO*.
- Un documento está completo con `entregado && vigente`.

---

## 5. Máquina de estados (flujo HITL)

```
CAPTURA ──► DOCUMENTACION ──► EVALUACION ──► APROBACION_HITL ──► APROBADO ──► FORMALIZACION ──► INSCRITO
   │              │                │               │                │
   │              │                ├──► RECHAZADO ◄─┤                └──► RECHAZADO (desde EVALUACION/APROBACION_HITL)
   │              │                │               │
   └──────────────┴── (transiciones AVANZAR / RECHAZAR / APROBAR_HITL)
```

**Reglas de transición** (`servicio/Flujo.java`):

| Acción | Efecto y validaciones |
|---|---|
| `AVANZAR` | Avanza un paso lineal. `DOCUMENTACION → EVALUACION` exige **0 faltantes** en bloques 1–3; `EVALUACION → APROBACION_HITL` exige dictamen **PRECALIFICADO** y evaluación existente; `APROBACION_HITL` **no** avanza con `AVANZAR` (409) |
| `APROBAR_HITL` | Solo aplica en `APROBACION_HITL` → `APROBADO` (409 en otro estado) |
| `RECHAZAR` | Solo desde `EVALUACION` o `APROBACION_HITL` → `RECHAZADO` |
| *(cualquiera)* | **Requiere `responsable`** (principio HITL): si falta → 400 |

**Transiciones automáticas:**

- `POST /credito` (fijar simulación): `CAPTURA → DOCUMENTACION`.
- `POST /evaluar`: `CAPTURA|DOCUMENTACION → EVALUACION` (y registra el dictamen en el historial).

**Toda transición** genera un `Registro` en `historial[]` con `estado`, `accion`,
`responsable`, `comentario` y fecha.

![Paso 5 en ejecución: controles de transición HITL y chip de estado del expediente](capturas/17_paso5_evaluacion.png)

*Figura 2 — El paso 5 muestra el chip de estado del expediente (p. ej.
`EVALUACION`), los botones de transición con el campo obligatorio de
`responsable` y el historial HITL al pie.*

---

## 6. Capa de servicio REST

Contrato completo en [`API.md`](API.md). Resumen:

| Método | Ruta | Función |
|---|---|---|
| GET | `/saludo` | health check + versión |
| POST | `/kyc/validar` | validación sintáctica de CURP/RFC/NSS |
| POST | `/simulacion` | simula crédito sin persistir |
| GET | `/expedientes` | lista resumida |
| POST | `/expedientes` | crea expediente en `CAPTURA` |
| GET | `/expedientes/{id}` | expediente completo |
| PATCH | `/expedientes/{id}/documentos/{clave}` | marca documento |
| POST | `/expedientes/{id}/credito` | fija simulación en el expediente |
| POST | `/expedientes/{id}/evaluar` | KYC + dictamen |
| POST | `/expedientes/{id}/transiciones` | flujo HITL |
| POST | `/sembrar` | reinicia datos de demostración |

**Errores:** `400` validación · `404` no encontrado · `409` conflicto de negocio
(regla de flujo violada). Cuerpo: `{"error": "...", "status": n}`.

El servidor registra cada petición en consola (`[API] METODO /ruta`) para
facilitar la depuración.

---

## 7. Frontend (Avalonia / MVVM)

### 7.1 Patrón

- **Model-View-ViewModel a mano**: `ObservableObject` (notificación de
  propiedades) + `RelayCommand` / `AsyncRelayCommand` (con `CanExecute`).
- **Una vista por paso**, seleccionada por `WizardViewModel.PasoActualVista`.
- **DTOs** en `Models/Dtos.cs` espejan el JSON del backend
  (`PropertyNameCaseInsensitive`).

### 7.2 Los 5 pasos del wizard

| Paso | Vista / ViewModel | Contenido |
|---|---|---|
| 1 | `SolicitanteView` / `SolicitanteViewModel` | identificación + **validación KYC** + ingresos + domicilio |
| 2 | `InmuebleView` / `InmuebleViewModel` | datos del inmueble, **creación del expediente**, checklist de 19 documentos |
| 3 | `SimulacionView` / `SimulacionViewModel` | parámetros y resultado de la simulación |
| 4 | `ResultadoView` / `ResultadoViewModel` | indicadores, tabla de amortización, dictamen preliminar |
| 5 | `EvaluacionView` / `EvaluacionViewModel` | dictamen, motivos, **transiciones HITL** e historial |

Capturas de cada paso del wizard en ejecución:

**Paso 1 — identificación + KYC:**

![Paso 1 con identificación válida y resultado KYC](capturas/03_paso1_valido.png)

**Paso 2 — inmueble + checklist:**

![Paso 2 con checklist desbloqueado tras crear el expediente](capturas/08_paso2_expediente.png)

**Paso 3 — simulación:**

![Paso 3 con las bonificaciones marcadas](capturas/13_paso3_bonificaciones.png)

**Paso 4 — resultado:**

![Paso 4 con indicadores mensualidad, CAT y tasa final](capturas/15_paso4_resultado.png)

**Paso 5 — evaluación con dictamen:**

![Paso 5 con dictamen OBSERVADO y motivos](capturas/18_paso5_dictamen.png)

### 7.3 Validación interactiva del Paso 1

- `Infrastructure/Sintaxis.cs` replica las reglas del backend para dar
  retroalimentación **mientras se escribe** (sin llamada a la red):
  - borde **verde** (`TextBox.valido`) cuando el valor es válido y no vacío;
  - borde **rojo** (`TextBox.invalido`) + etiqueta corta (`CURP inválida`, …)
    cuando es inválido;
  - aviso ámbar si la fecha de CURP y RFC no coinciden.
- La etiqueta en línea es **corta** a propósito: un texto largo ensanchaba la
  columna y desplazaba los campos al escribir. El detalle completo se muestra al
  pulsar *Validar KYC* o *Siguiente*.
- El botón **Siguiente** solo se habilita con
  `IdentificacionOk && KycOk` (identificación completa, sintácticamente válida
  y confirmada por el servicio KYC).
- La tarjeta de resultado KYC se renderiza **justo debajo** de la tarjeta de
  identificación (antes estaba al final del formulario, fuera de pantalla).
- Si la API está caída, se aplica la validación local de respaldo y se avisa.

### 7.4 Acceso a datos

`Services/ApiClient.cs` concentra `BaseUrl` (`http://localhost:8081/api`) y los
métodos `GetAsync`, `PostAsync`, `PatchAsync`. Las excepciones se capturan como
`ApiException`; `SinConexion` (status 0) distingue "API caída" de "error de
negocio".

---

## 8. Persistencia

- **Archivo:** `data/expedientes.json` (lista de expedientes serializada).
- **Repositorio:** `store/Almacen.java` — carga al arrancar, guarda en cada
  escritura.
- **Demo:** `store/Semilla.java` + `POST /sembrar` reinyecta 2 expedientes de
  demostración (idéntico comportamiento que usa la suite de pruebas).

> ⚠️ `POST /sembrar` **sobrescribe** los datos. La suite de pruebas lo invoca
> antes de cada prueba; si hay datos reales en `data/expedientes.json`, conviene
> respaldarlos antes de correr `pytest`.

---

## 9. Pruebas

- **Ubicación:** `tests/` (pytest, Python).
- **Tipo:** integración contra la API **viva** (`http://localhost:8081/api`,
  configurable con la variable de entorno `SISTEMA_API`).
- **Determinismo:** `conftest.py` verifica que la API responda y la fixture
  `limpiar` llama a `POST /sembrar` antes de cada prueba.
- **Cobertura:** KYC, simulación, expedientes, documentos, evaluación/dictamen,
  transiciones HITL, manejo de errores y códigos HTTP.
- **Estado actual: 72 pruebas en verde.**

```bash
# 1. levantar la API
./scripts/arrancar-api.sh
# 2. en otra terminal
python3 -m pytest tests/ -q
```

---

## 10. Puesta en marcha (desarrollo)

```bash
# Compilar backend
./scripts/compilar.sh

# Arrancar API (puerto 8081)
./scripts/arrancar-api.sh

# Aplicación de escritorio (otra terminal)
cd frontend && dotnet run

# Demo de endpoints
./scripts/demo-api.sh
```

**Requisitos:** JDK 21+, .NET SDK 10, Python 3 + `requests`/`pytest` (solo para pruebas).

![Listado de la pestaña Expedientes con la persistencia JSON reflejada en pantalla](capturas/16_expedientes.png)

*Figura 3 — La persistencia en `data/expedientes.json` se refleja en la
pestaña **Expedientes**: cada registro muestra su estado de la máquina y el
último dictamen.*

---

## 11. Correspondencia con la práctica formativa

| Solución / principio | Implementación |
|---|---|
| Originación de crédito (LOS **PRESTO**) | Expediente + simulación + evaluación hasta formalización |
| Validación documental / **KYC** | `kyc/Identidad` + checklist de 4 bloques |
| **BPM notarial** y registral | Estados `FORMALIZACION` e `INSCRITO` con historial |
| Principio **HITL** | Transiciones firmadas por responsable humano, auditables |
| Principio **ZDR** | Todo el procesamiento es local; sin llamadas externas |
| Licenciamiento sin software libre de terceros | Backend sin dependencias; frontend con NuGet de licencia comercial/Apache-2.0 (Avalonia) |

---

## 12. Documentación relacionada

- [`API.md`](API.md) — contrato REST (fuente de verdad de la integración).
- [`Manual-de-usuario.md`](Manual-de-usuario.md) — guía de uso paso a paso.
- `README.md` — visión general y arranque rápido.
