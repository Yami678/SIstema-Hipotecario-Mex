"""
Configuración común de la suite de pruebas del Sistema Hipotecario.

Las pruebas son de integración: se ejecutan contra la API REST viva en
http://localhost:8081/api (puerto configurable con la variable de entorno
SISTEMA_API). Antes de cada grupo se reinician los datos de demostración
con POST /sembrar para garantizar resultados deterministas.
"""
import os

import pytest
import requests

BASE = os.environ.get("SISTEMA_API", "http://localhost:8081/api").rstrip("/")

# Identificadores de demostración (validados por el motor KYC del backend)
CURP_OK = "GABS010188MDFRSL09"
RFC_OK = "GABS880101AB9"
NSS_OK = "88010112345"
# CURP con score de Buró 571 (< 600) para forzar rechazo por score insuficiente
CURP_BAJO = "CMDL010188MMCCSW76"
RFC_BAJO = "CMDL880101SW7"


@pytest.fixture(autouse=True)
def api_disponible():
    """Verifica que la API esté arriba antes de cada prueba."""
    try:
        r = requests.get(f"{BASE}/saludo", timeout=5)
        assert r.status_code == 200, "La API no responde en /saludo"
    except requests.ConnectionError:
        pytest.fail(f"No hay API en {BASE}. Ejecuta ./scripts/arrancar-api.sh")


@pytest.fixture
def api():
    """Cliente HTTP con base URL fija."""
    return BASE


@pytest.fixture
def limpiar():
    """Reinicia los datos de demostración antes de la prueba."""
    r = requests.post(f"{BASE}/sembrar", timeout=10)
    assert r.status_code == 200
    return r.json()


def crear_expediente(api, **overrides):
    """Crea un expediente válido; permite sobrescribir campos para los casos de prueba."""
    base = {
        "solicitante": {
            "nombre": "Prueba QA Automatizada",
            "curp": CURP_OK,
            "rfc": RFC_OK,
            "nss": NSS_OK,
            "tipoIngreso": "ASALARIADO",
            "ingresoMensual": 45000,
            "empresa": "Empresa de Pruebas S.A.",
            "puesto": "Analista",
            "fechaIngreso": "2022-03-01",
            "antiguedadAnios": 4,
            "domicilio": "Av. Prueba 123, Los Mochis, Sinaloa",
            "mancomunado": False,
            "autorizacionBuro": True,
            "comprobanteDomicilioFecha": "2026-09-15",
        },
        "inmueble": {
            "domicilio": "Calle Prueba 456, Los Mochis, Sinaloa",
            "valor": 1800000,
            "tipo": "NUEVO",
            "tipoCredito": "BANCARIO",
        },
    }
    for k, v in overrides.items():
        if k == "solicitante":
            base["solicitante"].update(v)
        elif k == "inmueble":
            base["inmueble"].update(v)
        else:
            base[k] = v
    r = requests.post(f"{api}/expedientes", json=base, timeout=10)
    return r
