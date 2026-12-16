"""Compara a un bot con su imitador jugando partidas enteras. Antes hay que jugarlas con el simulador:

    dotnet run -c Release -- imitador 2000 modelo.txt Agresivo carpeta      (en Herramientas/SimuladorMus)
    python comparar_mus.py modelo.txt carpeta

1. Comprueba que C# y Python dan las mismas probabilidades en cada decisión.
2. Mide si el imitador se comporta como el original. "OtraVez" es el original en otras partidas: lo mínimo alcanzable.
3. Mide si sus errores se acumulan (Ross et al.): si predice al original igual de bien en las situaciones a las que
   llega el imitador jugando que en las del propio original.
"""
import sys
from collections import Counter
from pathlib import Path

import numpy as np

import adaptador_mus
import metricas as mt
from exportar_mus import ModeloGuardado

TENDENCIAS = ("mus", "envidar", "subir", "ordago", "quiero", "no_quiero")


def decisiones(carpeta, nombre):
    return [d for d in adaptador_mus.convertir_archivos([Path(carpeta) / f"{nombre}.jsonl"], Counter())
            if d["jugador"] == "bot:" + nombre]


def mayor_diferencia(modelo, ds, ruta):
    """La mayor diferencia entre las probabilidades de C# y las de Python, y la NLL de lo que habría hecho el original."""
    datos = modelo.cod.codificar(ds)
    p = modelo.probabilidades(datos)
    lineas = Path(ruta).read_text(encoding="utf-8").splitlines()
    if len(lineas) != len(ds):
        raise SystemExit(f"C# tomó {len(lineas)} decisiones con la red y el registro tiene {len(ds)}")
    peor, nll = 0.0, []
    for i, (linea, d) in enumerate(zip(lineas, ds)):
        habria_hecho, linea = linea.split("\t")
        de_c = {a: float(v) for a, v in (t.split("=") for t in linea.split())}
        nll.append(-np.log(max(de_c[habria_hecho], 1e-12)))
        if list(de_c) != d["legales"]:
            raise SystemExit(f"decisión {i}: acciones distintas\n{list(de_c)}\n{d['legales']}")
        peor = max(peor, max(abs(v - p[i, modelo.cod.acciones[a]]) for a, v in de_c.items()))
    return peor, float(np.mean(nll))


def repartos(ds):
    salida = {}
    for d in ds:
        salida.setdefault(d["situacion"], Counter())[d["accion"]] += 1
    return salida


def distancia(a, b):
    """Jensen-Shannon por situación, según lo frecuente que es cada una en 'a'."""
    ra, rb = repartos(a), repartos(b)
    total = 0.0
    for s, ca in ra.items():
        cb = rb.get(s, Counter())
        claves = sorted(set(ca) | set(cb))
        u, v = (np.array([c[k] for k in claves], float) for c in (ca, cb))
        total += ca.total() * (mt.jensen_shannon(u / u.sum(), v / v.sum()) if v.sum() else 1.0)
    return total / len(a)


def frecuencia(ds, tipo):
    """% de veces que elige ese tipo de acción cuando puede."""
    es = lambda a: a == tipo or a.startswith(tipo + "_")
    puede = [d for d in ds if any(map(es, d["legales"]))]
    return 100 * sum(es(d["accion"]) for d in puede) / max(1, len(puede))


def main(argumentos):
    sys.stdout.reconfigure(encoding="utf-8")
    if len(argumentos) != 2:
        raise SystemExit(__doc__)
    modelo, carpeta = ModeloGuardado(argumentos[0]), argumentos[1]
    original, imitador, otra = (decisiones(carpeta, n) for n in ("Original", "Imitador", "OtraVez"))
    peor, nll_imitador = mayor_diferencia(modelo, imitador, Path(carpeta) / "probabilidades.txt")
    print(f"C# y Python: mayor diferencia de probabilidad {peor:.1e} en {len(imitador)} decisiones")
    if peor > 1e-3:
        raise SystemExit("ERROR: C# y Python no calculan lo mismo")
    datos = modelo.cod.codificar(original)
    print(f"Predice al original con NLL {mt.nll(modelo.probabilidades(datos), datos):.3f} donde llega el original "
          f"y {nll_imitador:.3f} donde llega el imitador")
    print(f"Jensen-Shannon con el original: imitador {distancia(original, imitador):.4f}, "
          f"el propio original otra vez {distancia(original, otra):.4f}")
    print("cuando puede (%)".ljust(18) + "".join(t.rjust(11) for t in TENDENCIAS))
    for nombre, ds in (("original", original), ("imitador", imitador), ("original otra vez", otra)):
        print(nombre.ljust(18) + "".join(f"{frecuencia(ds, t):11.1f}" for t in TENDENCIAS))


if __name__ == "__main__":
    main(sys.argv[1:])
