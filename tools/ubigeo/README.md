# Ubigeo (INEI)

`InvoiceSystemPE.Common/Catalogs/Data/ubigeo.tsv` tiene los 1 893 distritos del Perú con su código de
ubigeo del INEI (el que pide SUNAT en el domicilio fiscal, catálogo N.° 13) y los nombres de departamento,
provincia y distrito en mayúsculas.

Origen: `ubigeo_distrito.csv` del repositorio público
[jmcastagnetto/ubigeo-peru-aumentado](https://github.com/jmcastagnetto/ubigeo-peru-aumentado)
(datos del INEI). Se tomaron las columnas `inei`, `departamento`, `provincia` y `distrito`.

Para regenerarlo:

```bash
curl -sSO https://raw.githubusercontent.com/jmcastagnetto/ubigeo-peru-aumentado/main/ubigeo_distrito.csv
python3 tools/ubigeo/generar_ubigeo.py ubigeo_distrito.csv
```

Si INEI crea distritos nuevos, se agregan aquí; la carga inicial solo inserta los códigos que faltan.
