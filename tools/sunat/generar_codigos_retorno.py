#!/usr/bin/env python3
"""
Genera la lista de códigos de retorno de SUNAT (errores, observaciones y excepciones) que se incrusta en
InvoiceSystemPE.Sunat para traducir las respuestas a mensajes en español.

Entrada: "Reglas de validación - actualizado al DD.MM.AAAA.xlsx" (hoja "CódigosRetorno"), que está en
docs/sunat/fuentes. Se descarga de https://cpe.sunat.gob.pe/guias-y-manuales.

Uso:
  python3 tools/sunat/generar_codigos_retorno.py "docs/sunat/fuentes/Reglas de validacion - actualizado al 26.08.2026.xlsx"

Salida: InvoiceSystemPE.Sunat/Errores/Data/codigos-retorno.tsv (código <TAB> descripción oficial).
Requiere: pip install openpyxl
"""
import sys
from pathlib import Path

import openpyxl

DESTINO = Path(__file__).resolve().parents[2] / "InvoiceSystemPE.Sunat" / "Errores" / "Data" / "codigos-retorno.tsv"


def main():
    if len(sys.argv) != 2:
        print(__doc__)
        sys.exit(1)

    libro = openpyxl.load_workbook(sys.argv[1], read_only=True, data_only=True)
    filas = []
    for codigo, descripcion, *_ in libro["CódigosRetorno"].iter_rows(min_row=2, values_only=True):
        codigo = "" if codigo is None else str(codigo).strip()
        if not codigo.isdigit():
            continue
        texto = " ".join(str(descripcion or "").split())
        filas.append(f"{codigo.zfill(4)}\t{texto}")

    filas = sorted(set(filas))
    DESTINO.parent.mkdir(parents=True, exist_ok=True)
    DESTINO.write_text("\n".join(filas) + "\n", encoding="utf-8")
    print(f"{len(filas)} códigos -> {DESTINO}")


if __name__ == "__main__":
    main()
