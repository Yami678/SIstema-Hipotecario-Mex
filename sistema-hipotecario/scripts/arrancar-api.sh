#!/usr/bin/env bash
# Compila (si hace falta) y arranca la API del sistema hipotecario en :8081.
set -e
cd "$(dirname "$0")/.."

if [ ! -f backend/bin/sistema/Main.class ] || [ -n "$(find backend/src -name '*.java' -newer backend/bin/sistema/Main.class 2>/dev/null)" ]; then
  ./scripts/compilar.sh
fi

echo "Iniciando API en http://localhost:8081/api  (Ctrl+C para detener)"
exec java -cp backend/bin sistema.Main
