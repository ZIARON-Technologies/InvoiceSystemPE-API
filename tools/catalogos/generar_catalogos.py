#!/usr/bin/env python3
"""
Genera los datos de catálogos SUNAT que se incrustan en InvoiceSystemPE.Common.

Entradas (se descargan de https://cpe.sunat.gob.pe/guias-y-manuales, no se guardan en el repo):
  1. "Reglas de validación - actualizado al DD.MM.AAAA.xlsx"  -> hoja "Catálogos" (Anexo N.° 8)
  2. "CCNU_MOD_2.xlsm" (catálogo 25, código de producto SUNAT, UNSPSC v14)  [opcional]

Uso:
  python3 tools/catalogos/generar_catalogos.py "<reglas.xlsx>" "<fuente>" ["<CCNU_MOD_2.xlsm>"]

Requiere: pip install openpyxl
"""
import gzip
import json
import sys
from pathlib import Path

import openpyxl

DESTINO = Path(__file__).resolve().parents[2] / "InvoiceSystemPE.Common" / "Catalogs" / "Data"

# Códigos con fecha de inicio o fin de vigencia futura, según la hoja "Control de Cambios".
VIGENCIAS = {
    ("10", "13"): {"vigenteDesde": "2027-01-01"},
    ("11", "06"): {"vigenteDesde": "2027-01-01"},
    ("11", "07"): {"vigenteDesde": "2027-01-01"},
    ("11", "08"): {"vigenteDesde": "2027-01-01"},
    ("11", "09"): {"vigenteDesde": "2027-01-01"},
    ("11", "05"): {"vigenteHasta": "2026-12-31"},
}


def texto(celda):
    return "" if celda is None else " ".join(str(celda).split())


def leer_anexo8(ruta):
    libro = openpyxl.load_workbook(ruta, read_only=True, data_only=True)
    catalogos, actual = [], None
    for fila in libro["Catálogos"].iter_rows(values_only=True, max_col=6):
        f = [texto(c) for c in fila]
        while f and f[-1] == "":
            f.pop()
        if not f:
            continue
        if f[0] == "No.":
            actual = {"numero": f[1], "nombre": "", "columnas": None, "items": []}
            catalogos.append(actual)
        elif actual is None:
            continue
        elif f[0] == "Catálogo" and not actual["nombre"]:
            actual["nombre"] = f[1] if len(f) > 1 else ""
        elif f[0] == "Código" and actual["columnas"] is None:
            actual["columnas"] = f
        elif actual["columnas"] and len(f) >= 2 and f[0] and f[1]:
            item = {"codigo": f[0], "descripcion": f[1]}
            extras = {actual["columnas"][i]: f[i] for i in range(2, min(len(f), len(actual["columnas"]))) if f[i]}
            if extras:
                item["extras"] = extras
            item.update(VIGENCIAS.get((actual["numero"], f[0]), {}))
            actual["items"].append(item)
    # Solo los catálogos con estructura Código/Descripción y con contenido propio
    # (02, 03, 04, 13 y 25 remiten a listas externas: ISO, UN/ECE, UBIGEO, UNSPSC).
    return [c for c in catalogos if c["columnas"] and c["items"]]


def leer_catalogo25(ruta):
    libro = openpyxl.load_workbook(ruta, read_only=True, data_only=True)
    codigos = {}
    for i, fila in enumerate(libro["Bienes y Servicios"].iter_rows(values_only=True, max_col=8)):
        if i < 4 or fila[6] is None:
            continue
        clase, nombre_clase, producto, nombre_producto = texto(fila[4]), texto(fila[5]), texto(fila[6]), texto(fila[7])
        if len(clase) == 8 and clase.isdigit():
            codigos.setdefault(clase, nombre_clase)
        if len(producto) == 8 and producto.isdigit():
            codigos[producto] = nombre_producto
    return codigos


def main():
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    DESTINO.mkdir(parents=True, exist_ok=True)

    catalogos = leer_anexo8(sys.argv[1])
    salida = {"fuente": sys.argv[2], "catalogos": catalogos}
    (DESTINO / "anexo8.json").write_text(json.dumps(salida, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"anexo8.json: {len(catalogos)} catálogos, {sum(len(c['items']) for c in catalogos)} códigos")

    if len(sys.argv) > 3:
        codigos = leer_catalogo25(sys.argv[3])
        lineas = "".join(f"{c}\t{n}\n" for c, n in sorted(codigos.items()))
        with gzip.GzipFile(DESTINO / "catalogo25.tsv.gz", "wb", mtime=0) as archivo:
            archivo.write(lineas.encode("utf-8"))
        print(f"catalogo25.tsv.gz: {len(codigos)} códigos")


if __name__ == "__main__":
    main()
