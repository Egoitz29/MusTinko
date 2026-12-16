"""Quita de los archivos del estudio a quien lo pida (Docs/TFG_DATOS.md).

    python borrar_jugador.py j3f09c2a1b7d4 archivo_o_carpeta [más]

Vale para .jsonl y .jsonl.gz, tanto registros del juego como datos ya convertidos. Borra enteras las partidas en las que
jugó, porque sus jugadas también salen en el historial de las líneas de los demás. Después hay que volver a entrenar.
"""
import json
import os
import re
import sys
from pathlib import Path

import adaptador_mus
import formato


def leer(linea):
    try:
        return json.loads(linea)
    except json.JSONDecodeError:
        return {}   # línea cortada: se juzga por su texto


def borrar(ruta, jugador):
    """Devuelve cuántas líneas ha quitado."""
    with formato.abrir(ruta, "r") as f:
        lineas = f.readlines()
    datos = [leer(l) for l in lineas]
    partidas = {d.get("partida") for d, l in zip(datos, lineas) if jugador in l} - {None}
    quedan = [l for d, l in zip(datos, lineas) if jugador not in l and d.get("partida") not in partidas]
    if len(quedan) < len(lineas):
        temporal = Path(ruta).with_name("tmp_" + Path(ruta).name)
        with formato.abrir(temporal, "w") as f:
            f.writelines(quedan)
        os.replace(temporal, ruta)
    return len(lineas) - len(quedan)


def main(argumentos):
    sys.stdout.reconfigure(encoding="utf-8")
    if len(argumentos) < 2 or not re.fullmatch("j[0-9a-f]{12}", argumentos[0]):
        raise SystemExit(__doc__)
    for ruta in adaptador_mus.archivos(argumentos[1:]):
        n = borrar(ruta, argumentos[0])
        if n:
            print(f"{ruta}: {n} líneas borradas")


if __name__ == "__main__":
    main(sys.argv[1:])
