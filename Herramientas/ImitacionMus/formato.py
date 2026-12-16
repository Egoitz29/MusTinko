"""Formato genérico de decisiones para aprender estilos de juego (Docs/TFG_FORMATO.md).

No sabe nada del mus: cada juego tiene su adaptador, que convierte su registro a este formato.
"""
import gzip
import json
from pathlib import Path

VERSION = 1
OBLIGATORIOS = ("v", "juego", "partida", "turno", "jugador", "situacion", "estado", "legales", "accion")
OPCIONALES = ("extra",)


class FormatoInvalido(ValueError):
    pass


def validar(d):
    """Lanza FormatoInvalido si la decisión no cumple el formato. Devuelve la misma decisión."""
    def exigir(condicion, mensaje):
        if not condicion:
            raise FormatoInvalido(mensaje)

    exigir(isinstance(d, dict), "cada línea es un objeto")
    for campo in OBLIGATORIOS:
        exigir(campo in d, f"falta el campo '{campo}'")
    sobran = set(d) - set(OBLIGATORIOS) - set(OPCIONALES)
    exigir(not sobran, f"campos desconocidos: {sorted(sobran)}")
    exigir(d["v"] == VERSION, f"versión {d['v']} (se esperaba {VERSION})")

    for campo in ("juego", "partida", "jugador", "situacion", "accion"):
        exigir(isinstance(d[campo], str) and d[campo], f"'{campo}' es un texto no vacío")
    exigir(type(d["turno"]) is int and d["turno"] >= 0, "'turno' es un entero desde 0")

    exigir(isinstance(d["estado"], dict) and d["estado"], "'estado' es un objeto no vacío")
    for nombre, valor in d["estado"].items():
        lista = isinstance(valor, list) and all(isinstance(x, str) for x in valor)
        exigir(valor is None or isinstance(valor, (bool, int, float, str)) or lista,
               f"estado.{nombre}: solo número, sí/no, texto, null o lista de textos")

    legales = d["legales"]
    exigir(isinstance(legales, list) and all(isinstance(a, str) for a in legales), "'legales' es una lista de textos")
    exigir(len(legales) >= 2, "con menos de 2 acciones legales no hay decisión")
    exigir(len(set(legales)) == len(legales), "acciones legales repetidas")
    exigir(d["accion"] in legales, f"la acción '{d['accion']}' no está entre las legales")
    exigir(isinstance(d.get("extra", {}), dict), "'extra' es un objeto")
    return d


def abrir(ruta, modo):
    """Abre un .jsonl o un .jsonl.gz como texto ('r' o 'w')."""
    ruta = str(ruta)
    if ruta.endswith(".gz"):
        return gzip.open(ruta, modo + "t", encoding="utf-8", newline="\n")
    return open(ruta, modo, encoding="utf-8", newline="\n")


def leer(ruta):
    """Va dando las decisiones de un archivo, ya validadas."""
    with abrir(ruta, "r") as f:
        for n, linea in enumerate(f, 1):
            if not linea.strip():
                continue
            try:
                yield validar(json.loads(linea))
            except ValueError as e:   # FormatoInvalido y JSONDecodeError
                raise FormatoInvalido(f"{ruta}, línea {n}: {e}") from e


def escribir(ruta, decisiones):
    """Valida y escribe las decisiones. Devuelve cuántas. Si algo falla, no deja el archivo a medias."""
    total = 0
    try:
        with abrir(ruta, "w") as f:
            for d in decisiones:
                f.write(json.dumps(validar(d), ensure_ascii=False, separators=(",", ":")) + "\n")
                total += 1
    except BaseException:
        Path(ruta).unlink(missing_ok=True)
        raise
    return total
