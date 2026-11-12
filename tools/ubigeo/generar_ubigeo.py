"""Genera Catalogs/Data/ubigeo.tsv a partir de ubigeo_distrito.csv (ver README.md de esta carpeta)."""
import csv
import pathlib
import sys

origen = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "ubigeo_distrito.csv")
destino = pathlib.Path(__file__).resolve().parents[2] / "InvoiceSystemPE.Common" / "Catalogs" / "Data" / "ubigeo.tsv"

with origen.open(encoding="utf-8") as archivo:
    filas = sorted(csv.DictReader(archivo), key=lambda f: f["inei"])

lineas = ["codigo\tdepartamento\tprovincia\tdistrito"]
lineas += ["\t".join([f["inei"], f["departamento"].strip(), f["provincia"].strip(), f["distrito"].strip()]) for f in filas]
destino.write_text("\n".join(lineas) + "\n", encoding="utf-8", newline="\n")
print(f"{len(filas)} distritos → {destino}")
