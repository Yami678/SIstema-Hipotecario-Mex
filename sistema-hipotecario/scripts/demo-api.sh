#!/usr/bin/env bash
# Demuestra los endpoints principales de la API con curl.
set -e
B=http://localhost:8081/api

echo "1) Saludo:"
curl -s $B/saludo; echo

echo "2) Validación KYC:"
curl -s -X POST $B/kyc/validar -H 'Content-Type: application/json' \
  -d '{"curp":"GABS010188MDFRSL09","rfc":"GABS880101AB9","nss":"88010112345"}'; echo

echo "3) Simulación con bonificaciones:"
curl -s -X POST $B/simulacion -H 'Content-Type: application/json' \
  -d '{"valorInmueble":1800000,"enganche":360000,"plazoMeses":240,"tasaAnual":10.5,"tipoTasa":"FIJA","ingresoMensual":45000,"bonificaciones":["NOMINA","ENGANCHE_20"]}' \
  | python3 -c "import json,sys; d=json.load(sys.stdin); print('  tasa:',d['tasaBase'],'->',d['tasaBonificada'],'| mensualidad:',d['mensualidad'],'| CAT:',d['cat'],'| ahorro/mes:',d['ahorroMensual'])"

echo "4) Listado de expedientes:"
curl -s $B/expedientes; echo

echo "5) Evaluación del expediente EXP-0001:"
curl -s -X POST $B/expedientes/EXP-0001/evaluar \
  | python3 -c "import json,sys; d=json.load(sys.stdin); print('  dictamen:',d['dictamen'],'| score:',d['solvencia']['scoreBuro'])"

echo "6) Aprobación HITL sin responsable (debe fallar):"
curl -s -X POST $B/expedientes/EXP-0001/transiciones -H 'Content-Type: application/json' \
  -d '{"accion":"APROBAR_HITL","responsable":""}'; echo

echo "7) Reinicia datos de demostración:"
curl -s -X POST $B/sembrar; echo
