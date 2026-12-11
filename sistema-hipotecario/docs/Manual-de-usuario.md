# Manual de Usuario — Sistema Hipotecario

> Guía de uso de la aplicación de escritorio para originación de crédito
> hipotecario con supervisión HITL.
> Versión de la aplicación: **1.0** · API: **1.0** (puerto `8081`).

---

## 1. Introducción

### 1.1 ¿Qué es este sistema?

Es una aplicación de escritorio que acompaña al personal de originación en el
ciclo completo de una solicitud de crédito hipotecario:

1. Captura y **validación de identidad (KYC)** del solicitante.
2. Captura del inmueble y **checklist de 19 documentos**.
3. **Simulación** de crédito (tasa fija o variable con bonificaciones).
4. **Resultado** con indicadores y tabla de amortización.
5. **Evaluación y aprobación** con punto de control HITL (un responsable humano
   firma cada decisión y queda en el historial).

### 1.2 ¿Quién lo usa?

- **Capturista / gestor de originación**: realiza los pasos 1 a 4.
- **Analista / comité de crédito**: realiza el paso 5 (dictamen y aprobación).

### 1.3 Requisitos

| Componente | Requisito |
|---|---|
| Sistema operativo | Windows, Linux o macOS |
| API del sistema | `./scripts/arrancar-api.sh` (puerto **8081**) |
| .NET SDK | 10 o superior (solo para compilar/ejecutar desde código) |
| Resolución de pantalla | 1366 × 768 o superior (recomendado 1920 × 1080) |

---

## 2. Puesta en marcha

Abra **dos terminales** en la carpeta del proyecto:

```bash
# Terminal 1 — arrancar la API REST
./scripts/arrancar-api.sh
```

Espere el mensaje:

```
[API] Escuchando en http://localhost:8081/api
```

```bash
# Terminal 2 — arrancar la aplicación de escritorio
cd frontend && dotnet run
```

Se abrirá la ventana **Sistema Hipotecario**.

> **Si la API no está corriendo**, la aplicación se abrirá igualmente, pero las
> acciones que requieren servidor (crear expediente, evaluar, aprobar) mostrarán
> un mensaje de error de conexión. Valide la identificación con el respaldo local
> y arranque la API para continuar.

### 2.1 Datos de demostración

La API arranca con **2 expedientes de ejemplo** (`EXP-0001`, `EXP-0002`).
Para restaurarlos en cualquier momento:

```bash
curl -X POST http://localhost:8081/api/sembrar
```

> ⚠️ Este comando **borra** los expedientes existentes y los reemplaza por los
> de demostración.

---

## 3. Interfaz general

```
┌──────────────────────────────────────────────────────────────────────┐
│ Sistema Hipotecario                      [Origenación] [Expedientes]│
├──────────────────────────────────────────────────────────────────────┤
│ 1 Solicitante › 2 Inmueble › 3 Simulación › 4 Resultado › 5 Eval.   │
│                                            [SIN EXPEDIENTE] [Nuevo] │
├──────────────────────────────────────────────────────────────────────┤
│                                                                      │
│                     (contenido del paso activo)                      │
│                                                                      │
├──────────────────────────────────────────────────────────────────────┤
│  [ ← Anterior ]                                    [ Siguiente → ] │
└──────────────────────────────────────────────────────────────────────┘
```

| Elemento | Descripción |
|---|---|
| **Barra superior** | Título y pestañas: **Origenación** (wizard de 5 pasos) y **Expedientes** (consulta) |
| **Stepper** | Muestra los 5 pasos. El círculo **verde ✓** indica pasos completados; el resaltado es el paso actual |
| **Chip de estado** | A la derecha del stepper: `SIN EXPEDIENTE` o el ID del expediente (`EXP-0003`) con su estado |
| **Botón Nuevo expediente** | Reinicia el wizard para capturar otra solicitud |
| **Barra de mensajes** | Aviso de error o confirmación debajo del stepper |
| **Botones de navegación** | *Anterior* / *Siguiente* al pie del formulario |

![Ventana principal: barra superior con pestañas, stepper de 5 pasos y paso 1 vacío](capturas/01_paso1_vacio.png)

*Figura 1 — Ventana principal. Arriba las pestañas **Originación** y
**Expedientes**; el stepper muestra el paso 1 activo con el chip
`SIN EXPEDIENTE` a la derecha.*

### 3.1 Convención de campos

- Un `*` al final de la etiqueta → campo **obligatorio**.
- Borde **verde** → valor válido.
- Borde **rojo** + mensaje corto → valor inválido (corrija antes de continuar).
- Borde **azul** → campo con foco.
- Texto gris tenue (*watermark*) → ejemplo del formato esperado.

---

## 4. Paso 1 · Solicitante (validación KYC)

### 4.1 Identificación

Capture:

| Campo | Formato de ejemplo | Notas |
|---|---|---|
| **Nombre completo** `*` | `María López García` | nombre y apellidos tal como aparecen en la identificación oficial |
| **CURP** `*` | `GABS010188MDFRSL09` | 18 caracteres |
| **RFC** `*` | `GABS880101AB9` | 13 caracteres (persona física) |
| **NSS** `*` | `88010112345` | 11 dígitos del IMSS |

**Validación en línea:** al escribir, el campo se pinta de **verde** si es
válido o muestra un **borde rojo con un mensaje corto** (`CURP inválida`,
`NSS inválido`, …) si no lo es. La comprobación es local (inmediata, sin
esperar al servidor).

Si la fecha de nacimiento de la CURP no coincide con la del RFC aparecerá un
aviso ámbar: *«La fecha de nacimiento de la CURP no coincide con la del RFC.»*

**Estado inválido** (borde rojo + mensaje corto):

![CURP inválida: borde rojo y etiqueta "CURP inválida"](capturas/02_paso1_error.png)

*Figura 2 — Valor inválido: el borde rojo y la etiqueta corta indican qué
corregir antes de continuar.*

**Estado válido** (bordes verdes):

![Identificación válida: CURP, RFC y NSS con borde verde](capturas/03_paso1_valido.png)

*Figura 3 — Los cuatro campos con borde **verde**: la validación local es
correcta y el sello KYC puede emitirse.*

### 4.2 Validar KYC

Pulse **Validar KYC**. El sistema envía los identificadores al servicio KYC del
servidor y muestra, **justo debajo de la tarjeta de identificación**, la
tarjeta **Resultado de la validación KYC**:

```
┌ Resultado de la validación KYC ────────────────────────────────┐
│  [CURP válida]  [RFC válido]  [NSS válido]                      │
│                                                                 │
│  ✓ Identificadores correctos. Puede continuar con la captura…   │
└─────────────────────────────────────────────────────────────────┘
```

- Los tres indicadores se muestran en **verde** si son correctos o en **rojo**
  con el detalle del problema si no.
- Junto al botón aparece el chip de estado: `Sin validar` → `KYC validado`
  (verde) o `KYC con observaciones` (rojo).

![Resultado de la validación KYC con indicadores verdes](capturas/04_paso1_kyc.png)

*Figura 4 — Tarjeta **Resultado de la validación KYC** con los tres
indicadores en verde y el sello `KYC validado` junto al botón.*

> **Consejo:** si un indicador sale en rojo, el mensaje completo le dirá qué
> corregir (p. ej. «se esperan 18 caracteres…»). Corrija el campo —el borde
> cambiará a rojo en cuanto empiece a escribir— y pulse *Validar KYC* de nuevo.

> **Si la API está caída:** se aplica la validación local de respaldo y verá el
> aviso *«Sin conexión con la API: se aplicó la validación local de respaldo.»*
> El flujo no se bloquea.

### 4.3 Ingresos y domicilio

| Campo | Ejemplo | Notas |
|---|---|---|
| Tipo de ingreso | `ASALARIADO` | desplegable |
| Ingreso mensual (MXN) | `45,000` | base para la capacidad de pago (máx. 40 %) |
| Empresa / patrón · Puesto | `Empresa X` · `Analista` | |
| Fecha de ingreso · Antigüedad (años) | `2020-03-02` · `4` | la evaluación exige **≥ 2 años** |
| Domicilio del solicitante | `Av. Principal 123, Los Mochis, Sinaloa` | |
| Crédito mancomunado | ☐ | marque si aplica acta de matrimonio |
| Autorización para consulta a Buró | ☑ | **obligatoria**: sin ella la evaluación rechaza |
| Fecha del comprobante de domicilio | `2026-10-05` | debe tener **≤ 90 días** |

### 4.4 Continuar

El botón **Siguiente: Inmueble y documentos** se habilita **solo** cuando:

1. Nombre, CURP, RFC y NSS están completos y son sintácticamente correctos, **y**
2. La validación KYC se completó sin errores.

Si pulsa *Siguiente* con algo pendiente, verá el mensaje exacto del problema
(p. ej. *«Capture la CURP del solicitante.»*).

> **Importante:** si modifica cualquier identificador después de validar, el
> sello KYC se borra y debe pulsar *Validar KYC* otra vez.

![Paso 1 completo con el botón "Siguiente: Inmueble y documentos" habilitado](capturas/05_paso1_siguiente.png)

*Figura 5 — Con identificación válida y KYC sellado, el botón **Siguiente**
queda habilitado para pasar al paso 2.*

---

## 5. Paso 2 · Inmueble y documentos

### 5.1 Datos del inmueble

| Campo | Ejemplo |
|---|---|
| Domicilio del inmueble `*` | `Calle Robles 456, Los Mochis, Sinaloa` |
| Valor del inmueble (MXN) `*` | `1,800,000` |
| Tipo de inmueble | `NUEVO` / `USADO` |
| Tipo de crédito | `BANCARIO`, `INFONAVIT`, `FOVISSSTE`, `ISSFAM`, `COMBINADO` |

![Paso 2: captura del inmueble con valor y enganche calculado](capturas/07_paso2_inmueble.png)

*Figura 6 — Paso 2 con el domicilio y el valor del inmueble capturados; el
sistema muestra el enganche y el porcentaje en la tarjeta de referencia.*

### 5.2 Crear expediente

Pulse **Crear expediente**. El sistema:

- crea el expediente con estado **`CAPTURA`**;
- conserva los datos del solicitante capturados en el paso 1;
- desbloquea el **checklist documental**;
- actualiza el chip superior con el ID asignado (p. ej. `EXP-0003`).

> Los campos del inmueble son obligatorios: si faltan verá *«El valor del
> inmueble debe ser mayor a 0 y se requiere el domicilio.»*

![Checklist desbloqueado tras crear el expediente](capturas/08_paso2_expediente.png)

*Figura 7 — Expediente creado (`EXP-0004`): se desbloquea el **checklist
documental** y el chip superior muestra el ID y el estado `DOCUMENTACION`.*

### 5.3 Checklist documental

19 documentos en 4 bloques. Para cada uno marque:

- **Entregado** → el documento está en manos de la entidad.
- **Vigente** → no está vencido (al marcar *entregado* se marca *vigente* y se
  fecha con el día de hoy).

| Bloque | Contenido | ¿Obligatorio? |
|---|---|---|
| **1 · Solicitante** | Identificación oficial, acta de nacimiento, acta de matrimonio (si mancomunado), CURP, comprobante de domicilio, comprobantes de ingresos, autorización Buró | Sí |
| **2 · Inmueble** | Título de propiedad, libertad de gravamen, avalúo SHF, predial y agua, plano arquitectónico | Sí |
| **3 · Legal** | Solicitud de crédito, contrato de apertura, pólizas (vida, daños, desempleo), escritura notarial | Sí |
| **4 · Organismos** | Infonavit / FOVISSSTE / ISSFAM (según tipo de crédito) | **No** (mixto) |

- El resumen superior muestra cuántos obligatorios faltan.
- Los cambios se guardan automáticamente en el expediente.

![Checklist con el primer documento marcado como entregado](capturas/09_paso2_checklist.png)

*Figura 8 — Marque **Entregado** / **Vigente** en cada documento; el
contador `1/19` refleja el avance en tiempo real.*

![Checklist completo con los documentos de los 4 bloques](capturas/10_paso2_checklist_lleno.png)

*Figura 9 — Los 4 bloques del checklist (Solicitante, Inmueble, Legal y
Organismos) con sus indicadores de entregado/vigente.*

> Los documentos de los **bloques 1 a 3** son obligatorios para avanzar de
> `DOCUMENTACION` a `EVALUACION`; los del bloque 4 solo generan una *observación*
> en el dictamen.

![Botón "Guardar y avanzar a simulación" al pie del paso 2](capturas/11_paso2_avanzar.png)

*Figura 10 — Al concluir el checklist, el botón **Guardar y avanzar a
simulación** lleva al paso 3.*

---

## 6. Paso 3 · Simulación

Capture los parámetros:

| Campo | Ejemplo | Notas |
|---|---|---|
| Valor del inmueble | `1,800,000` | se hereda del paso 2 |
| Enganche | `360,000` | 20 % → activa la bonificación `ENGANCHE_20` |
| Plazo (años) | `20` | ≤ 15 años activa `PLAZO_CORTO` |
| Tasa anual (%) | `10.5` | |
| Tipo de tasa | `FIJA` / `VARIABLE` | la variable sube **+0.25 pts** a partir del año 2 |
| Ingreso mensual | `45,000` | para el indicador de capacidad de pago |

![Paso 3: tarjeta de parámetros de la simulación](capturas/12_paso3.png)

*Figura 11 — Paso 3 con los parámetros heredados del paso 2 (valor, enganche,
plazo, tasa) listos para ajustar.*

**Bonificaciones aplicadas:** el sistema calcula automáticamente las que
cumple (nómina en la entidad, seguro de vida, enganche ≥ 20 %, plazo ≤ 15 años,
cliente con antigüedad ≥ 2 años). La tasa final nunca baja de **6.0 %**.

![Bonificaciones marcadas: nómina, seguro de vida y enganche ≥ 20%](capturas/13_paso3_bonificaciones.png)

*Figura 12 — Cada bonificación marcada reduce la tasa; el total de descuento
se muestra en la tarjeta de resultado.*

**Resultado:**

- **Mensualidad** (sistema francés, pago constante).
- **Tasa final** = tasa − descuento total de bonificaciones.
- **CAP** (Costo Anual Total) calculado por búsqueda binaria del tasador.
- **Capacidad de pago** = mensualidad ÷ ingreso mensual (debe ser ≤ 40 %).
- **Ahorro** mensual y total frente a la tasa sin bonificar.
- **Tabla de amortización** completa (saldo, interés, abono a capital, pago).

Pulse **Simular** para obtener el resultado y **Guardar** para fijarlo en el
expediente (esto cambia el estado a `DOCUMENTACION`).

![Botón "Simular crédito" al pie del paso 3](capturas/14_paso3_simular.png)

*Figura 13 — El botón **Simular crédito** ejecuta el cálculo y avanza al
paso 4.*

---

## 7. Paso 4 · Resultado

Muestra el resumen de la simulación:

- indicadores principales (mensualidad, tasa final, CAP, monto, enganche);
- tabla de amortización completa;
- **dictamen preliminar** con los motivos detectados;
- botón **Siguiente a evaluación** para pasar al paso 5.

![Paso 4: indicadores de la simulación (mensualidad, CAP, tasa)](capturas/15_paso4_resultado.png)

*Figura 14 — Indicadores clave: **mensualidad $13,658.64**, **CAT 9.82 %**,
**tasa final 9.75 %** y el monto autorizado.*

![Tabla de amortización completa](capturas/16_paso4_tabla.png)

*Figura 15 — Tabla de amortización mes a mes: saldo, interés, abono a
capital y pago.*

---

## 8. Paso 5 · Evaluación (aprobación HITL)

### 8.1 Evaluar

Pulse **Evaluar**. El motor revisa:

1. identificadores KYC;
2. integración documental (bloques 1–3);
3. solvencia (capacidad ≤ 40 %, enganche ≥ 10 %, score Buró ≥ 600,
   antigüedad ≥ 2 años).

Resultado → **dictamen**:

| Dictamen | Significado | ¿Se puede aprobar? |
|---|---|---|
| **PRECALIFICADO** (verde) | Cumple todas las reglas | Sí |
| **OBSERVADO** (ámbar) | Tiene observaciones (p. ej. enganche 10–20 %, faltantes) | No — primero subsane |
| **RECHAZADO** (rojo) | Incumple una regla dura | No |

Cada dictamen lista sus **motivos** en lenguaje claro.

![Paso 5: tarjeta de evaluación antes de ejecutar el dictamen](capturas/17_paso5_evaluacion.png)

*Figura 16 — Paso 5 con los controles **Evaluar expediente** y las acciones
HITL a la espera de ejecutarse.*

![Dictamen OBSERVADO con motivos: KYC, documentación y solvencia](capturas/18_paso5_dictamen.png)

*Figura 17 — Resultado de la evaluación: dictamen **OBSERVADO** con el
detalle de KYC, integración documental y solvencia, más el botón
**Evaluar expediente** para repetir el cálculo.*

### 8.2 Transiciones HITL

Toda acción exige el **nombre del responsable humano** que la firma. Si el
campo está vacío, el sistema no avisa: bloquea la acción con
*«Principio HITL: se requiere el nombre de un responsable humano…»*.

| Botón | Acción | Desde → Hacia | Condición |
|---|---|---|---|
| **Avanzar** | `AVANZAR` | `CAPTURA → DOCUMENTACION` | — |
| | | `DOCUMENTACION → EVALUACION` | 0 faltantes en bloques 1–3 |
| | | `EVALUACION → APROBACION_HITL` | dictamen **PRECALIFICADO** |
| | | `APROBADO → FORMALIZACION → INSCRITO` | — |
| **Aprobar (HITL)** | `APROBAR_HITL` | `APROBACION_HITL → APROBADO` | solo en ese estado |
| **Rechazar** | `RECHAZAR` | `EVALUACION` o `APROBACION_HITL → RECHAZADO` | solo en esos estados |

**Historial:** cada transición queda registrada con fecha, acción, responsable
y comentario. El historial se muestra al pie del paso 5 y también en la
pestaña *Expedientes*.

> ⚠️ En `APROBACION_HITL`, *Avanzar* está deliberadamente bloqueado: la
> aprobación **solo** ocurre con *Aprobar (HITL)* y el nombre de un responsable.

---

## 9. Pestaña Expedientes

Desde la barra superior, **Expedientes** muestra:

- listado de todos los expedientes con estado y dictamen;
- detalle de uno seleccionado: solicitante, inmueble, documentos,
  simulación, evaluación e historial completo;
- posibilidad de marcar documentos y registrar transiciones sin repetir la
  captura.

![Pestaña Expedientes: listado con estados y dictámenes](capturas/16_expedientes.png)

*Figura 18 — Listado de expedientes con su estado (`APROBACION_HITL`,
`CAPTURA`, `EVALUACION`) y el último dictamen (`OBSERVADO`, `PRECALIFICADO`).*

![Detalle del expediente EXP-0004 con datos y checklist](capturas/17_expediente_detalle.png)

*Figura 19 — Detalle del expediente: datos del solicitante, del inmueble,
checklist documental y, al pie, la evaluación y el historial HITL.*

---

## 10. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| *«No se pudo conectar con la API en http://localhost:8081/api»* | La API no está corriendo o está en otro puerto | Ejecute `./scripts/arrancar-api.sh` y verifique que diga *Escuchando en http://localhost:8081/api* |
| *«Sin conexión con la API: se aplicó la validación local de respaldo.»* | La API se cayó durante *Validar KYC* | La validación local es válida; reinicie la API para confirmar contra el servidor |
| El campo se pinta rojo al escribir | El valor no cumple el formato | Corrija según el mensaje (`CURP inválida`, `NSS inválido`…) |
| *«La fecha de nacimiento de la CURP no coincide con la del RFC.»* | Los identificadores no pertenecen a la misma persona | Verifique CURP y RFC |
| *«Capture … antes de continuar»* al pulsar *Siguiente* | Falta un campo obligatorio o el KYC no se validó | Complete el campo y pulse **Validar KYC** |
| *«Pulse «Validar KYC» para confirmar CURP, RFC y NSS…»* | Aún no se ejecuta la validación | Pulse **Validar KYC** |
| *«Faltan documentos obligatorios: …»* (409) | Bloques 1–3 incompletos | Marque los documentos señalados en el paso 2 |
| *«El dictamen debe ser PRECALIFICADO para avanzar»* (409) | Dictamen OBSERVADO/RECHAZADO | Subsane los motivos listados y evalúe de nuevo |
| *«Se requiere aprobación HITL explícita…»* (409) | Se usó *Avanzar* en `APROBACION_HITL` | Pulse **Aprobar (HITL)** |
| *«Principio HITL: se requiere el nombre de un responsable humano»* (400) | Campo de responsable vacío | Escriba el nombre y vuelva a pulsar |
| Los expedientes de demostración desaparecieron | Se ejecutó `POST /sembrar` o la suite `pytest` | Restaure con `curl -X POST http://localhost:8081/api/sembrar` (borra los actuales) |
| El botón *Siguiente* está atenuado | La validación del paso no está completa | Revise los mensajes de la tarjeta de error |
| Puerto ocupado al arrancar la API | Otro proceso usa el 8081 | `sudo lsof -i :8081` y libere el puerto |

---

## 11. Preguntas frecuentes

**¿Puedo trabajar sin la API?**
Solo la captura con validación local de respaldo. Crear expedientes, guardar
documentos, simular, evaluar y aprobar requieren la API.

**¿Se pierden los datos al cerrar la aplicación?**
No. Todo lo guardado en el expediente persiste en `data/expedientes.json`.

**¿Cuántos expedientes puedo tener?**
Todos los que necesite; se listan en la pestaña *Expedientes*.

**¿Puedo modificar un identificador después de validar el KYC?**
Sí, pero el sello KYC se borra y deberá validar de nuevo (el botón *Siguiente*
se deshabilita hasta entonces).

**¿Por qué el enganche de 15 % permite avanzar pero el dictamen sale OBSERVADO?**
Porque 10 % es el mínimo legal (por debajo se rechaza), mientras que 20 % es la
recomendación Condusef: entre 10 % y 20 % el sistema avanza pero marca la
observación.

**¿Qué significa el estado `APROBACION_HITL`?**
Es la barrera de control humano: el expediente está listo y solo un responsable
puede aprobarlo explícitamente; *Avanzar* está bloqueado a propósito.

---

## 12. Referencias

- [`Documentacion-del-sistema.md`](Documentacion-del-sistema.md) — documentación técnica.
- [`API.md`](API.md) — contrato de integración REST.
- `README.md` — visión general del proyecto.
