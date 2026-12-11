#!/usr/bin/env python3
"""Convierte los Markdown de docs/ a DOCX con python-docx.

Uso:
    python3 scripts/md_a_docx.py docs/Manual-de-usuario.md [más.md ...]

Genera junto a cada .md un .docx con el mismo nombre (títulos, listas,
tablas, citas, bloques de código, imágenes con pie de figura).

El PDF se obtiene después con:
    soffice --headless --convert-to pdf --outdir docs docs/*.docx
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor

ANCHO_UTIL = Inches(6.3)          # ancho de imagen / tabla
FUENTE_CODIGO = "Courier New"
COLOR_TENUE = RGBColor(0x60, 0x60, 0x60)
COLOR_TITULO = RGBColor(0x1F, 0x38, 0x64)
COLOR_ENLACE = RGBColor(0x1A, 0x5F, 0xB4)
COLOR_CODIGO = RGBColor(0xA6, 0x26, 0x44)

_DOC = None                       # Document en curso (para insertar imágenes)
_MD_DIR = None                    # directorio del .md (rutas de imagen)

# imagen > enlace > negrita > código > cursiva
TOKEN = re.compile(
    r"!\[([^\]]*)\]\(([^)\s]+)\)"      # 1,2  imagen
    r"|\[([^\]]+)\]\(([^)\s]+)\)"      # 3,4  enlace
    r"|\*\*([^*]+)\*\*"                # 5    negrita
    r"|`([^`]+)`"                      # 6    código
    r"|\*([^*\n]+)\*"                  # 7    cursiva
)

RE_LISTA = re.compile(r"^(\s*)([-*+]|\d+[.)])\s+(.*)$")
RE_REGLA = re.compile(r"(-{3,}|\*{3,}|_{3,})")
RE_TABLA_SEP = re.compile(r":?-{3,}:?")


# ------------------------------------------------------------ utilidades ----
def _fondo_gris(parrafo) -> None:
    """Sombra de fondo para los bloques de código."""
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:fill"), "F2F2F2")
    parrafo._p.get_or_add_pPr().append(shd)


def _linea_horizontal(parrafo) -> None:
    """Separador `---` como línea horizontal fina."""
    pBdr = OxmlElement("w:pBdr")
    borde = OxmlElement("w:bottom")
    borde.set(qn("w:val"), "single")
    borde.set(qn("w:sz"), "6")
    borde.set(qn("w:space"), "1")
    borde.set(qn("w:color"), "BFBFBF")
    pBdr.append(borde)
    parrafo._p.get_or_add_pPr().append(pBdr)


def _es_tabla(linea: str) -> bool:
    s = linea.strip()
    return s.startswith("|") and s.endswith("|") and len(s) > 1


def _celdas(linea: str) -> list[str]:
    return [c.strip() for c in linea.strip().strip("|").split("|")]


def _es_separador_tabla(linea: str) -> bool:
    return _es_tabla(linea) and all(
        RE_TABLA_SEP.fullmatch(c) for c in _celdas(linea)
    )


def _abre_bloque(linea: str) -> bool:
    """¿Esta línea inicia un bloque que interrumpe un párrafo de prosa?"""
    s = linea.strip()
    if not s:
        return True
    if s.startswith(("```", "#", ">", "![")):
        return True
    if _es_tabla(s):
        return True
    if RE_REGLA.fullmatch(s):
        return True
    return bool(RE_LISTA.match(linea))


# ----------------------------------------------------------------- inline ---
def _run(par, texto: str, cursiva: bool) -> None:
    if not texto:
        return
    r = par.add_run(texto)
    if cursiva:
        r.italic = True


def agregar_inline(par, texto: str, *, cursiva: bool = False) -> None:
    """Añade `texto` a `par` interpretando **negrita**, *cursiva*, `código`,
    [enlaces](url) e imágenes ![alt](ruta)."""
    pos = 0
    for m in TOKEN.finditer(texto):
        if m.start() > pos:
            _run(par, texto[pos:m.start()], cursiva)
        if m.group(1) is not None:                      # imagen
            _imagen(par, m.group(2), m.group(1))
        elif m.group(3) is not None:                    # enlace
            r = par.add_run(m.group(3))
            r.font.color.rgb = COLOR_ENLACE
            r.font.underline = True
            if cursiva:
                r.italic = True
        elif m.group(5) is not None:                    # negrita
            r = par.add_run(m.group(5))
            r.bold = True
            if cursiva:
                r.italic = True
        elif m.group(6) is not None:                    # código
            r = par.add_run(m.group(6))
            r.font.name = FUENTE_CODIGO
            r.font.size = Pt(9.5)
            r.font.color.rgb = COLOR_CODIGO
        elif m.group(7) is not None:                    # cursiva
            agregar_inline(par, m.group(7), cursiva=True)
        pos = m.end()
    if pos < len(texto):
        _run(par, texto[pos:], cursiva)


def _imagen(par, ruta: str, alt: str) -> None:
    """Sustituye el párrafo vacío por la imagen (con su leyenda)."""
    destino = Path(ruta)
    if not destino.is_absolute():
        destino = _MD_DIR / ruta
    par._p.getparent().remove(par._p)
    if not destino.exists():
        p = _DOC.add_paragraph()
        p.add_run(f"[imagen no encontrada: {ruta}]").italic = True
        return
    fig = _DOC.add_paragraph()
    fig.alignment = WD_ALIGN_PARAGRAPH.CENTER
    fig.paragraph_format.keep_together = True      # no cortar la imagen
    fig.paragraph_format.keep_with_next = True     # que el pie la siga
    fig.add_run().add_picture(str(destino), width=ANCHO_UTIL)
    if alt:
        leyenda = _DOC.add_paragraph()
        leyenda.alignment = WD_ALIGN_PARAGRAPH.CENTER
        leyenda.paragraph_format.keep_together = True
        r = leyenda.add_run(alt)
        r.italic = True
        r.font.size = Pt(9)
        r.font.color.rgb = COLOR_TENUE


# --------------------------------------------------------------- bloques ----
def _codigo(doc, bloque: list[str]) -> None:
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(10)
    p.paragraph_format.space_before = Pt(4)
    _fondo_gris(p)
    # ~94 caracteres caben en 6.7" con Courier a 8.5 pt: si el bloque es más
    # ancho (p. ej. los diagramas ASCII) se reduce la fuente para no cortarlo.
    max_len = max((len(l) for l in bloque), default=0)
    tam = 8.5 if max_len <= 90 else max(6.0, 8.5 * 90 / max_len)
    for k, ln in enumerate(bloque):
        r = p.add_run(ln if ln else " ")
        r.font.name = FUENTE_CODIGO
        r.font.size = Pt(tam)
        if k < len(bloque) - 1:
            r.add_break()


def _tabla(doc, filas: list[list[str]]) -> None:
    if not filas:
        return
    ancho_col = int(ANCHO_UTIL / max(len(filas[0]), 1))
    t = doc.add_table(rows=len(filas), cols=len(filas[0]))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    for ri, fila in enumerate(filas):
        for ci, celda in enumerate(fila):
            c = t.cell(ri, ci)
            c.text = ""
            p = c.paragraphs[0]
            p.paragraph_format.space_after = Pt(2)
            agregar_inline(p, celda)
            for r in p.runs:
                r.font.size = Pt(9.5)
                if ri == 0:
                    r.bold = True
            c.width = ancho_col
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def _encabezado(doc, nivel: int, texto: str) -> None:
    if nivel == 1:
        h = doc.add_heading("", level=0)
    else:
        h = doc.add_heading("", level=nivel - 1)
    agregar_inline(h, texto)
    for r in h.runs:
        r.font.color.rgb = COLOR_TITULO


def _cita(doc, lineas: list[str]) -> None:
    p = doc.add_paragraph(style="Quote")
    p.paragraph_format.space_after = Pt(8)
    agregar_inline(p, " ".join(x for x in lineas if x))
    for r in p.runs:
        r.font.size = Pt(9.5)


def _lista(doc, linea: str, resto: list[str], i: int) -> int:
    """Convierte la viñeta de `linea` y sus líneas de continuación.

    Las listas **ordenadas** se escriben con su número literal (el estilo
    `List Number` de Word continuaría la numeración de la lista anterior).
    """
    m = RE_LISTA.match(linea)
    nivel = 1 if len(m.group(1)) < 2 else 2
    ordenada = m.group(2)[0].isdigit()
    if ordenada:
        p = doc.add_paragraph()
        p.paragraph_format.left_indent = Inches(0.3 * nivel)
        p.paragraph_format.space_after = Pt(2)
        agregar_inline(p, f"{m.group(2)} {m.group(3)}")
    else:
        estilo = "List Bullet" + (" 2" if nivel == 2 else "")
        p = doc.add_paragraph(style=estilo)
        p.paragraph_format.space_after = Pt(2)
        agregar_inline(p, m.group(3))
    j = i + 1                      # la propia viñeta ya está consumida
    while j < len(resto) and not _abre_bloque(resto[j]) \
            and len(resto[j]) - len(resto[j].lstrip()) > len(m.group(1)):
        agregar_inline(p, " " + resto[j].strip())
        j += 1
    return j


def _prosa(doc, lineas: list[str], i: int, n: int) -> int:
    """Une las líneas de prosa consecutivas y crea el párrafo."""
    inicio = i
    while i < n and not _abre_bloque(lineas[i]):
        i += 1
    texto = " ".join(l.strip() for l in lineas[inicio:i] if l.strip())
    if not texto:
        return i
    if texto.startswith("*Figura"):
        # pie de figura: quita la envoltura *...* exterior
        cuerpo = texto
        if cuerpo.endswith("*") and not cuerpo.endswith("**"):
            cuerpo = cuerpo[:-1]
        if cuerpo.startswith("*"):
            cuerpo = cuerpo[1:]
        p = doc.add_paragraph(style="Caption")
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.keep_together = True
        agregar_inline(p, cuerpo)
        for r in p.runs:
            r.font.size = Pt(9)
            r.font.color.rgb = COLOR_TENUE
    else:
        p = doc.add_paragraph()
        agregar_inline(p, texto)
    return i


# ------------------------------------------------------------ conversión ----
def convertir(md: Path, docx: Path) -> None:
    global _DOC, _MD_DIR
    lineas = md.read_text(encoding="utf-8").splitlines()
    doc = Document()
    _DOC, _MD_DIR = doc, md.parent

    sec = doc.sections[0]
    sec.left_margin = sec.right_margin = Inches(0.9)
    normal = doc.styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(10.5)
    normal.paragraph_format.space_after = Pt(6)
    normal.paragraph_format.line_spacing = 1.15

    i, n = 0, len(lineas)
    while i < n:
        linea = lineas[i]
        sin = linea.strip()

        # bloque de código cercado
        if sin.startswith("```"):
            i += 1
            bloque = []
            while i < n and not lineas[i].strip().startswith("```"):
                bloque.append(lineas[i])
                i += 1
            i += 1
            _codigo(doc, bloque)
            continue

        # tabla
        if _es_tabla(sin):
            filas = []
            while i < n and _es_tabla(lineas[i].strip()):
                if not _es_separador_tabla(lineas[i]):
                    filas.append(_celdas(lineas[i]))
                i += 1
            _tabla(doc, filas)
            continue

        # encabezado
        m = re.match(r"^(#{1,6})\s+(.*)$", sin)
        if m:
            _encabezado(doc, len(m.group(1)), m.group(2).strip())
            i += 1
            continue

        # regla horizontal
        if RE_REGLA.fullmatch(sin):
            p = doc.add_paragraph()
            p.paragraph_format.space_before = Pt(2)
            p.paragraph_format.space_after = Pt(8)
            _linea_horizontal(p)
            i += 1
            continue

        # línea vacía
        if not sin:
            i += 1
            continue

        # imagen suelta
        if sin.startswith("!["):
            p = doc.add_paragraph()
            agregar_inline(p, sin)
            i += 1
            continue

        # cita
        if sin.startswith(">"):
            cita = []
            while i < n and lineas[i].strip().startswith(">"):
                cita.append(lineas[i].strip().lstrip(">").strip())
                i += 1
            _cita(doc, cita)
            continue

        # lista
        if RE_LISTA.match(linea):
            i = _lista(doc, linea, lineas, i)
            continue

        # prosa
        i = _prosa(doc, lineas, i, n)

    doc.save(docx)
    print(f"DOCX → {docx}")


def main(rutas: list[str]) -> int:
    for ruta in rutas:
        md = Path(ruta).resolve()
        if not md.exists():
            print(f"no existe: {md}", file=sys.stderr)
            return 1
        convertir(md, md.with_suffix(".docx"))
    return 0


if __name__ == "__main__":
    args = sys.argv[1:] or [
        "docs/Manual-de-usuario.md",
        "docs/Documentacion-del-sistema.md",
    ]
    sys.exit(main(args))
