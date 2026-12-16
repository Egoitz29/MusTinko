"""Entrena con todo lo que hay de un jugador y guarda la red para BotImitadorMus (C#).

    python exportar_mus.py modelo.txt "bot:Agresivo" datos.jsonl.gz [más datos] [--decisiones 2000]

Prueba la red general ajustada y la individual desde cero, y se queda con la que mejor predice sus partidas de validación.
"""
import argparse
import sys
from collections import Counter
from pathlib import Path

import numpy as np
from torch import nn

import datos as dt
from imitar import juntar
from modelos import Politica

VERSION = 1


def entrenar(decisiones, jugador, maximo=None, semilla=1, maximo_general=10000):
    """Devuelve el codificador, la política, cómo ha ido ({nombre: NLL en validación}) y las decisiones del jugador usadas."""
    azar = np.random.default_rng(semilla)
    grupos = {}
    for d in decisiones:
        grupos.setdefault(d["jugador"], []).append(d)
    if jugador not in grupos:
        raise SystemExit(f"No hay decisiones de {jugador}. Hay de: " + ", ".join(sorted(grupos)))

    propias = dt.recortar(dt.por_partidas(grupos.pop(jugador), azar), maximo)
    cod = dt.Codificador([d for g in propias for d in g] + [d for ds in grupos.values() for d in ds])
    nueva = lambda: Politica(cod.entradas, len(cod.acciones), semilla)
    entreno, val = (cod.codificar(x) for x in dt.entrenar_y_validar(propias))
    redes = {"individual": nueva().entrenar(entreno, val)}

    otros = [dt.por_partidas(grupos[j], azar) for j in sorted(grupos)]
    otros = [[cod.codificar(x) for x in dt.entrenar_y_validar(dt.recortar(p, maximo_general))] for p in otros if len(p) > 1]
    if otros:
        general = nueva().entrenar(juntar([a for a, _ in otros]), juntar([v for _, v in otros]))
        redes["ajustado"] = general.ajustar(entreno, val)
    notas = {nombre: red._nll(val) for nombre, red in redes.items()}
    return cod, redes[min(notas, key=notas.get)], notas, [d for g in propias for d in g]


def cantidades(decisiones):
    """Cuántas veces ha envidado cada cantidad exacta, por tramo."""
    return Counter((d["accion"], d["extra"]["valor"]) for d in decisiones
                   if d["accion"].startswith(("envidar", "subir")))


def guardar(ruta, cod, politica, jugador, usadas):
    unir = lambda v: " ".join(repr(float(str(x))) for x in v)   # la forma más corta que da el mismo float32
    lineas = ["# Imitador de Mus TINKO. Hecho con Herramientas/ImitacionMus/exportar_mus.py",
              f"imitador\t{VERSION}", f"jugador\t{jugador}"]
    lineas += [f"numero\t{c}\t{media!r}\t{desviacion!r}" for c, (_, media, desviacion) in cod.numeros.items()]
    lineas += [f"texto\t{clave}\t{valor}" for clave, valor in cod.textos]
    lineas += [f"accion\t{a}" for a in cod.acciones]
    lineas += [f"cantidad\t{a}\t{valor}\t{n}" for (a, valor), n in sorted(usadas.items())]
    for capa in politica.red:
        if isinstance(capa, nn.Linear):
            w, b = capa.weight.detach().numpy(), capa.bias.detach().numpy()
            lineas.append(f"capa\t{w.shape[1]}\t{w.shape[0]}\t{unir(w.ravel())}\t{unir(b)}")
    Path(ruta).parent.mkdir(parents=True, exist_ok=True)
    Path(ruta).write_text("\n".join(lineas) + "\n", encoding="utf-8", newline="\n")


class ModeloGuardado:
    """Lee el archivo y calcula con él, para comprobar que C# da lo mismo."""

    def __init__(self, ruta):
        self.cod = dt.Codificador([])
        self.capas, textos = [], []
        for linea in Path(ruta).read_text(encoding="utf-8").splitlines():
            p = linea.split("\t")
            if p[0] == "numero":
                self.cod.numeros[p[1]] = (len(self.cod.numeros), float(p[2]), float(p[3]))
            elif p[0] == "texto":
                textos.append((p[1], p[2]))
            elif p[0] == "accion":
                self.cod.acciones[p[1]] = len(self.cod.acciones)
            elif p[0] == "capa":
                w, b = (np.array(t.split(), dtype=np.float32) for t in p[3:5])
                self.capas.append((w.reshape(int(p[2]), int(p[1])), b))
        base = len(self.cod.numeros)
        self.cod.textos = {t: base + i for i, t in enumerate(textos)}
        self.cod.entradas = base + len(textos)

    def probabilidades(self, datos):
        x = datos.x
        for i, (w, b) in enumerate(self.capas):
            x = x @ w.T + b
            if i + 1 < len(self.capas):
                x = np.maximum(x, 0)
        x = np.where(datos.legales, x.astype(np.float64), -np.inf)
        p = np.exp(x - x.max(1, keepdims=True))
        return p / p.sum(1, keepdims=True)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("modelo")
    a.add_argument("jugador")
    a.add_argument("datos", nargs="+")
    a.add_argument("--decisiones", type=int, help="usar solo unas cuantas decisiones del jugador (normalmente, todas)")
    o = a.parse_args()
    cod, politica, notas, usadas = entrenar(dt.cargar(o.datos), o.jugador, o.decisiones)
    guardar(o.modelo, cod, politica, o.jugador, cantidades(usadas))
    print(f"{o.jugador}, {len(usadas)} decisiones: " + ", ".join(f"{n} {v:.3f}" for n, v in notas.items()) +
          f" (NLL en validación). Guardado el {min(notas, key=notas.get)} en {o.modelo}")


if __name__ == "__main__":
    main()
