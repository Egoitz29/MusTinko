"""Descarga una parte de la base de póker de Zenodo, sin bajar los 1,9 GB enteros.

    python descargar_poker.py ../../Entrenamiento/Imitacion/poker [carpeta]

"carpeta" es una sala y un nivel de apuestas (por defecto, PokerStars NL400: 57 MB). Guarda un .zip con esos archivos.

Base: Juho Kim, "A Dataset of Poker Hand Histories", https://doi.org/10.5281/zenodo.13997158, licencia CC BY 4.0.
"""
import io
import sys
import time
import urllib.request
import zipfile
from pathlib import Path

REGISTRO = "13997158"
ARCHIVO = "poker-hand-histories.zip"
CARPETA = "PS-2009-07-01_2009-07-23_400NLH_OBFU"


class Remoto(io.RawIOBase):
    """Un archivo de internet que se lee a trozos, para que zipfile solo pida lo que necesita."""

    def __init__(self, url):
        self.url, self.sitio = url, 0
        with self._pedir("bytes=0-0") as r:
            self.total = int(r.headers["Content-Range"].split("/")[1])

    def _pedir(self, rango):
        for intento in range(5):
            try:
                r = urllib.request.urlopen(urllib.request.Request(self.url, headers={"Range": rango}), timeout=90)
                if r.status != 206:
                    raise OSError("el servidor no deja descargar por partes")
                return r
            except OSError:
                if intento == 4:
                    raise
                time.sleep(5 * (intento + 1))

    def readable(self):
        return True

    def seekable(self):
        return True

    def tell(self):
        return self.sitio

    def seek(self, salto, desde=0):
        self.sitio = salto + (0, self.sitio, self.total)[desde]
        return self.sitio

    def readinto(self, b):
        if self.sitio >= self.total:
            return 0
        with self._pedir(f"bytes={self.sitio}-{min(self.total, self.sitio + len(b)) - 1}") as r:
            datos = r.read()
        b[:len(datos)] = datos
        self.sitio += len(datos)
        return len(datos)


def main(argumentos):
    sys.stdout.reconfigure(encoding="utf-8")
    if not 1 <= len(argumentos) <= 2:
        raise SystemExit(__doc__)
    carpeta = argumentos[1] if len(argumentos) == 2 else CARPETA
    destino = Path(argumentos[0]) / f"{carpeta}.zip"
    destino.parent.mkdir(parents=True, exist_ok=True)
    if destino.exists():
        raise SystemExit(f"Ya está descargado: {destino}")

    url = f"https://zenodo.org/api/records/{REGISTRO}/files/{ARCHIVO}/content"
    origen = zipfile.ZipFile(io.BufferedReader(Remoto(url), 1 << 22))
    archivos = [i for i in origen.infolist() if f"/{carpeta}/" in i.filename and i.filename.endswith(".phhs")]
    if not archivos:
        salas = {i.filename.split("/")[2] for i in origen.infolist() if i.filename.endswith(".phhs")}
        raise SystemExit("No existe esa carpeta. Hay: " + ", ".join(sorted(salas)))

    temporal = destino.with_suffix(".parte")
    with zipfile.ZipFile(temporal, "w", zipfile.ZIP_DEFLATED) as z:
        for i in sorted(archivos, key=lambda i: i.header_offset):
            z.writestr(i.filename, origen.read(i))   # read comprueba el CRC
    temporal.replace(destino)
    print(f"{len(archivos)} archivos, {destino.stat().st_size / 1e6:.0f} MB -> {destino}")


if __name__ == "__main__":
    main(sys.argv[1:])
