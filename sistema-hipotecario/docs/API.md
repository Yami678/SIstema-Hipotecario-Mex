# Contrato API — Sistema Hipotecario

Base: `http://localhost:8081/api` · JSON en todas las respuestas · UTF-8.

## Catálogos (constantes del dominio)

**Estados del expediente (flujo con HITL):**
`CAPTURA` → `DOCUMENTACION` → `EVALUACION` → `APROBACION_HITL` → `APROBADO` → `FORMALIZACION` → `INSCRITO`
Ramas: `RECHAZADO` (desde `EVALUACION` o `APROBACION_HITL`).

**Bloques de documentación:**
`1_SOLICITANTE`, `2_INMUEBLE`, `3_LEGAL`, `4_ORGANISMOS` (el 4 es opcional/mixto).

**tipoCredito:** `BANCARIO`, `INFONAVIT`, `FOVISSSTE`, `ISSFAM`, `COMBINADO`.

**tipoTasa:** `FIJA` | `VARIABLE`.

**Bonificaciones de simulación:**

| clave | nombre | descuento tasa (puntos) |
|---|---|---|
| `NOMINA` | Nómina en la entidad | 0.25 |
| `SEGURO_VIDA` | Contrata seguro de vida | 0.20 |
| `ENGANCHE_20` | Enganche ≥ 20% | 0.30 |
| `PLAZO_CORTO` | Plazo ≤ 15 años | 0.15 |
| `CLIENTE_EXISTENTE` | Cliente con antigüedad ≥ 2 años | 0.10 |

Piso de tasa: 6.0% anual. El descuento total es la suma de las aplicadas.

---

## Endpoints

### GET `/saludo`
```json
{ "mensaje": "API Sistema Hipotecario", "version": "1.0" }
```

### POST `/kyc/validar` — validación sintáctica de identificadores
```json
// request
{ "curp": "GABS010188MDFRSL09", "rfc": "GABS880101AB9", "nss": "88010112345" }
// response
{
  "curpValida": true, "rfcValido": true, "nssValido": true,
  "errores": ["CURP inválida: ..."], "advertencias": []
}
```

### POST `/simulacion`
```json
// request
{
  "valorInmueble": 1800000, "enganche": 360000, "plazoMeses": 240,
  "tasaAnual": 10.5, "tipoTasa": "FIJA",
  "ingresoMensual": 45000,
  "bonificaciones": ["NOMINA", "ENGANCHE_20"]
}
// response
{
  "montoCredito": 1440000, "enganchePct": 20.0,
  "tasaBase": 10.5, "tasaBonificada": 9.95, "descuentoTasa": 0.55,
  "mensualidad": 13602.44, "mensualidadSinBonificacion": 13986.10,
  "ahorroMensual": 383.66, "ahorroTotal": 92078.4,
  "totalIntereses": 1824585.6, "cat": 10.87,
  "capacidadPagoPct": 30.2, "cumpleCapacidad40": true,
  "bonificacionesAplicadas": [
    { "clave": "NOMINA", "nombre": "Nómina en la entidad", "descuentoTasa": 0.25 }
  ],
  "tablaAmortizacion": [
    { "numero": 1, "fecha": "2026-12-01", "saldoInicial": 1440000,
      "pago": 13602.44, "interes": 11900.0, "abonoCapital": 1702.44, "saldoFinal": 1438297.56 }
  ],
  "errores": []
}
```
- Amortización **francés** (pago mensual constante).
- Además de los campos anteriores, la respuesta incluye los datos de contexto
  `valorInmueble`, `enganche`, `plazoMeses`, `tipoTasa` y `fechaGeneracion`.
- `cat` = costo anual total aproximado en % (tasa bonificada + comisión apertura 0.5% + gastos estimados 1.5%).
- `mensualidadSinBonificacion` se calcula con la tasa base; `ahorroTotal = ahorroMensual * plazoMeses`.
- `tipoTasa == "VARIABLE"`: esquema simulado — año 1 con la tasa base, año 2 +0.25 puntos, años siguientes se mantiene. La tabla usa tasa variable por periodo (el pago se recalcula al inicio de cada año con el saldo pendiente). La UI debe etiquetar "Tasa variable referenciada".
- Si `valorInmueble <= 0`, `enganche >= valorInmueble`, `plazoMeses` fuera de 12–360 o tasa fuera de 5–30: `errores: ["..."]` y campos numéricos en 0.

### GET `/expedientes` — lista resumida
```json
[
  { "id": "EXP-0001", "estado": "EVALUACION",
    "solicitanteNombre": "María López García", "curp": "GABS010188MDFRSL09",
    "valorInmueble": 1800000, "fechaCreacion": "2026-11-09T10:00:00",
    "documentosCompletos": false, "dictamen": "OBSERVADO" }
]
```
`dictamen` puede ser `null`.

### POST `/expedientes` — crear (estado inicial `CAPTURA`)
```json
// request
{
  "solicitante": {
    "nombre": "María López García",
    "curp": "GABS010188MDFRSL09", "rfc": "GABS880101AB9", "nss": "88010112345",
    "tipoIngreso": "ASALARIADO",          // ASALARIADO | INDEPENDIENTE
    "ingresoMensual": 45000, "empresa": "Empresa X", "puesto": "Analista",
    "fechaIngreso": "2022-03-01", "antiguedadAnios": 4,
    "domicilio": "Av. Principal 123, Los Mochis, Sinaloa",
    "mancomunado": false,
    "autorizacionBuro": true,
    "comprobanteDomicilioFecha": "2026-09-15"
  },
  "inmueble": {
    "domicilio": "Calle Robles 456, Los Mochis, Sinaloa",
    "valor": 1800000, "tipo": "NUEVO",    // NUEVO | USADO | CONSTRUCCION
    "tipoCredito": "BANCARIO"
  }
}
// response: expediente completo (ver GET /expedientes/{id})
```
Validación: `nombre`, `curp`, `rfc` y `nss` obligatorios; `valor > 0`. Si no, `400`.

### GET `/expedientes/{id}` — expediente completo
```json
{
  "id": "EXP-0001", "estado": "EVALUACION",
  "fechaCreacion": "2026-11-09T10:00:00",
  "solicitante": { "...campos del request...", "riesgoBuro": "BAJO", "scoreBuro": 742 },
  "inmueble": { "...campos del request..." },
  "documentos": [
    { "bloque": "1_SOLICITANTE", "clave": "IDENTIFICACION_OFICIAL",
      "nombre": "Identificación oficial vigente (INE, pasaporte o cédula)",
      "obligatorio": true, "entregado": true, "vigente": true,
      "fechaEntrega": "2026-11-09", "observaciones": "" }
  ],
  "credito": { "...misma forma que la respuesta de /simulacion..." },
  "evaluacion": { "...misma forma que POST /evaluar..." },
  "historial": [
    { "fecha": "2026-11-09T10:05:00", "estado": "CAPTURA",
      "accion": "CREACION", "responsable": "Capturista", "comentario": "" }
  ]
}
```
`credito` y `evaluacion` pueden ser `null`.

### PATCH `/expedientes/{id}/documentos/{clave}` — marcar documento
```json
// request (todos opcionales)
{ "entregado": true, "vigente": true, "fechaEntrega": "2026-11-09", "observaciones": "" }
// response: expediente completo actualizado
```

### POST `/expedientes/{id}/credito` — fijar simulación en el expediente
```json
// request: idéntico al de POST /simulacion
{ "valorInmueble": 1800000, "enganche": 360000, "plazoMeses": 240,
  "tasaAnual": 10.5, "tipoTasa": "FIJA", "ingresoMensual": 45000,
  "bonificaciones": ["NOMINA"] }
// response: expediente completo con "credito" poblado
```
Si la simulación tiene `errores` → `400`. Si el estado era `CAPTURA` → pasa a `DOCUMENTACION`
(registra en `historial` con `accion = "CREDITO_SIMULADO"`).

### POST `/expedientes/{id}/evaluar` — validación KYC + dictamen
```json
// response
{
  "kyc": { "curpValida": true, "rfcValido": true, "nssValido": true,
           "errores": [], "advertencias": ["Comprobante de domicilio con 60 días de antigüedad"] },
  "documentacion": { "obligatorios": 14, "entregados": 11,
                     "faltantes": ["AVALUO_SHF", "..."], "completo": false },
  "solvencia": { "capacidadPagoPct": 30.2, "cumpleCapacidad40": true,
                 "enganchePct": 20.0, "cumpleEnganche": true,
                 "scoreBuro": 742, "riesgoBuro": "BAJO",
                 "cumpleAntiguedad": true, "minAntiguedadAnios": 2 },
  "dictamen": "PRECALIFICADO",   // PRECALIFICADO | OBSERVADO | RECHAZADO
  "motivos": ["Faltan 3 documentos obligatorios"]
}
```
Reglas de dictamen:
- `RECHAZADO` si: KYC inválido, `autorizacionBuro == false`, capacidad > 40%, enganche < 10% o score < 600.
- `OBSERVADO` si: faltan documentos obligatorios de bloques 1–3, enganche < 20%, antigüedad laboral < 2 años o hay advertencias KYC.
- `PRECALIFICADO` en caso contrario.
- `scoreBuro`: determinista a partir del hash de la CURP en rango 550–850; sin autorización → 0.
- El endpoint guarda la evaluación en el expediente; si el estado era `CAPTURA` o `DOCUMENTACION`, lo mueve a `EVALUACION` (registra en `historial` con `accion = "EVALUACION"`).

### POST `/expedientes/{id}/transiciones` — flujo HITL
```json
// request
{ "accion": "AVANZAR",            // AVANZAR | RECHAZAR | APROBAR_HITL
  "responsable": "Lic. Ramírez",  // obligatorio: humano que firma
  "comentario": "Expediente validado" }
// response: expediente completo
```
Reglas:
- Flujo lineal: `CAPTURA→DOCUMENTACION→EVALUACION→APROBACION_HITL→APROBADO→FORMALIZACION→INSCRITO`.
- `AVANZAR`: avanza un paso; exige `responsable` no vacío → si no, `400`.
- `APROBAR_HITL`: solo desde `APROBACION_HITL` → `APROBADO`; sin `responsable` → `400` (principio HITL: nada se aprueba sin firma humana).
- `RECHAZAR`: solo desde `EVALUACION` o `APROBACION_HITL`.
- Transición inválida → `409`.
- Cada transición agrega registro al `historial` (`accion` = la recibida).

### POST `/sembrar` — reinicia datos de demo
Response: `{ "expedientes": <n> }`. El backend también siembra 2 expedientes al arrancar.

---

## Manejo de errores
```json
{ "error": "Mensaje claro", "status": 400 }
```
Códigos: `400` validación · `404` no encontrado · `409` transición inválida · `500` interno.
