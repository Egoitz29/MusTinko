"""Experimento del TFG: ¿un modelo entrenado con una persona la predice mejor que uno general?

    python imitar.py resultados datos.jsonl.gz [más datos] [--decisiones 500 2000 5000] [--semilla 1]

Los datos van en el formato genérico (Docs/TFG_FORMATO.md). Escribe resultados/resultados.json e informe.md.
Para cada jugador compara, con partidas que ningún modelo ha visto:
    azar        todas las acciones legales por igual
    frecuente   lo que esa persona suele hacer en cada situación
    general     red entrenada con todos los demás jugadores
    individual  red entrenada desde cero solo con esa persona
    ajustado    la general, afinada con esa persona
"""
import argparse
import json
import sys
import time
from pathlib import Path

import numpy as np

import datos as dt
import metricas as mt
from modelos import Azar, Frecuente, Politica

MODELOS = ("azar", "frecuente", "general", "individual", "ajustado")


def experimento(decisiones, presupuestos, semilla, maximo_general, minimo_prueba, prefijos, avisar=print, evaluar_a=None):
    prueba, resto = {}, {}
    for d in decisiones:
        grupo = prueba if dt.en_prueba(d["partida"], semilla) else resto
        grupo.setdefault(d["jugador"], []).append(d)

    azar = np.random.default_rng(semilla)
    partidas = {j: dt.por_partidas(resto[j], azar) for j in sorted(resto)}
    jugadores = [j for j in sorted(partidas) if len(prueba.get(j, [])) >= minimo_prueba and len(partidas[j]) >= 10]
    if evaluar_a is not None:   # los que más han jugado; los demás solo enseñan al general
        jugadores = sorted(sorted(jugadores, key=lambda j: -sum(map(len, partidas[j])))[:evaluar_a])
    fuera = sorted((set(prueba) | set(resto)) - set(jugadores))
    if fuera:
        avisar("No se evalúan, pero enseñan al general: " + ", ".join(fuera))
    if len(partidas) < 2 or not jugadores:
        raise SystemExit("Hacen falta al menos 2 jugadores, y alguno con datos suficientes.")

    # Solo entrenamiento. Las acciones de la prueba también tienen que tener nombre, aunque no se hayan visto.
    cod = dt.Codificador([d for p in partidas.values() for g in p for d in g])
    nuevas = {a for ds in prueba.values() for d in ds for a in d["legales"]} - set(cod.acciones)
    cod.acciones.update({a: len(cod.acciones) + i for i, a in enumerate(sorted(nuevas))})
    acciones = list(cod.acciones)
    pruebas = {j: cod.codificar(prueba[j]) for j in jugadores}
    nueva_red = lambda: Politica(cod.entradas, len(acciones), semilla)

    # Cada jugador pone como mucho 'maximo_general' decisiones, para que no mande el que más ha jugado.
    aporte = {}
    for j, p in partidas.items():
        if len(p) >= 2:
            entreno, val = dt.entrenar_y_validar(dt.recortar(p, maximo_general))
            aporte[j] = cod.codificar(entreno), cod.codificar(val)

    resultados, cruzada = {}, {}
    for j in jugadores:
        inicio = time.time()
        otros = [aporte[k] for k in aporte if k != j]
        general = nueva_red().entrenar(juntar([a for a, _ in otros]), juntar([v for _, v in otros]))
        fijos = {"azar": Azar(), "general": general}
        resultados[j] = {"decisiones_prueba": len(pruebas[j]), "partidas_prueba": len(set(pruebas[j].partida)),
                         "presupuestos": []}
        hechos = set()
        for maximo in presupuestos:
            grupo = dt.recortar(partidas[j], maximo)
            usadas = sum(map(len, grupo))
            if usadas in hechos or len(grupo) < 2:
                continue
            hechos.add(usadas)
            entreno, val = (cod.codificar(x) for x in dt.entrenar_y_validar(grupo))
            modelos = {**fijos, "frecuente": Frecuente(juntar([entreno, val])),
                       "individual": nueva_red().entrenar(entreno, val), "ajustado": general.ajustar(entreno, val)}
            resultados[j]["presupuestos"].append(
                {"pedidas": maximo, "decisiones": usadas, "partidas": len(grupo),
                 **evaluar({m: modelos[m] for m in MODELOS}, pruebas[j], acciones, prefijos, semilla)})
        # La última vuelta es la de más datos: con ese modelo se predice a todos los demás.
        cruzada[j] = {k: mt.nll(modelos["ajustado"].probabilidades(pruebas[k]), pruebas[k]) for k in jugadores}
        avisar(f"{j}: listo en {time.time() - inicio:.0f} s")
    return {"semilla": semilla, "jugadores": resultados, "cruzada": cruzada, "entradas": cod.entradas, "acciones": acciones}


def juntar(partes):
    campos = ("x", "legales", "y", "situacion", "partida")
    return dt.Datos(*(np.concatenate([getattr(p, c) for p in partes]) for c in campos))


def evaluar(modelos, prueba, acciones, prefijos, semilla):
    p = {nombre: m.probabilidades(prueba) for nombre, m in modelos.items()}
    perdidas = {nombre: mt.perdidas(q, prueba) for nombre, q in p.items()}
    return {
        "modelos": {n: {"nll": mt.nll(q, prueba), "aciertos": mt.aciertos(q, prueba),
                        "js": mt.js_situaciones(q, prueba),
                        "tendencias": {t: mt.tendencia(q, prueba, acciones, t) for t in prefijos}} for n, q in p.items()},
        "individual_menos_general": mt.diferencia(perdidas["individual"], perdidas["general"], prueba.partida, semilla),
        "ajustado_menos_general": mt.diferencia(perdidas["ajustado"], perdidas["general"], prueba.partida, semilla),
        "situaciones": {s: {"n": n, "persona": redondear(real, acciones), "ajustado": redondear(modelo, acciones)}
                        for s, (n, real, modelo) in mt.reparto(p["ajustado"], prueba).items()},
    }


def redondear(proporciones, acciones):
    return {a: round(float(v), 4) for a, v in zip(acciones, proporciones) if v >= 0.00005}


def coma(numero, decimales=3):
    return f"{numero:.{decimales}f}".replace(".", ",")


def informe(r, prefijos):
    """El resumen en Markdown."""
    lineas = ["# Resultados de imitación", "",
              f"Semilla {r['semilla']}. Partidas de prueba que ningún modelo ha visto. "
              "NLL: cuanto más baja, mejor predice. Datos = decisiones de esa persona para entrenar y validar.", "",
              "## NLL según cuántas decisiones hay de cada persona", "",
              "| Jugador | Datos | " + " | ".join(MODELOS) + " | ajustado − general (95 %) |",
              "|---|---:|" + "---:|" * len(MODELOS) + "---|"]
    for j, v in r["jugadores"].items():
        for b in v["presupuestos"]:
            d, bajo, alto = b["ajustado_menos_general"]
            lineas.append(f"| {j} | {b['decisiones']} | " + " | ".join(coma(b["modelos"][m]["nll"]) for m in MODELOS) +
                          f" | {coma(d)} [{coma(bajo)}, {coma(alto)}] |")

    ultimos = {j: v["presupuestos"][-1] for j, v in r["jugadores"].items()}
    for titulo, medida in (("Aciertos (%)", "aciertos"), ("Jensen-Shannon por situación (0 = igual)", "js")):
        lineas += ["", f"## {titulo}, con todos los datos", "", "| Jugador | " + " | ".join(MODELOS) + " |",
                   "|---|" + "---:|" * len(MODELOS)]
        for j, b in ultimos.items():
            valores = [b["modelos"][m][medida] for m in MODELOS]
            lineas.append(f"| {j} | " + " | ".join(coma(100 * x, 1) if medida == "aciertos" else coma(x, 4) for x in valores) + " |")

    for t in prefijos:
        filas = [(j, b) for j, b in ultimos.items() if b["modelos"]["general"]["tendencias"][t]]
        if filas:
            lineas += ["", f"## Cuánto elige «{t}» cuando puede (%)", "", "| Jugador | persona | general | individual | ajustado |",
                       "|---|---:|---:|---:|---:|"]
            for j, b in filas:
                persona = b["modelos"]["general"]["tendencias"][t][0]
                lineas.append(f"| {j} | {coma(100 * persona, 1)} | " + " | ".join(
                    coma(100 * b["modelos"][m]["tendencias"][t][1], 1) for m in ("general", "individual", "ajustado")) + " |")

    nombres = list(r["cruzada"])
    mejores = sum(min(nombres, key=lambda m: r["cruzada"][m][j]) == j for j in nombres)
    lineas += ["", "## Modelo de A (fila) prediciendo a B (columna), NLL", "",
               "| | " + " | ".join(nombres) + " |", "|---|" + "---:|" * len(nombres)]
    for a in nombres:
        celdas = []
        for b in nombres:
            mejor = a == min(nombres, key=lambda m: r["cruzada"][m][b])
            celdas.append(f"**{coma(r['cruzada'][a][b])}**" if mejor else coma(r["cruzada"][a][b]))
        lineas.append(f"| {a} | " + " | ".join(celdas) + " |")
    lineas += ["", f"En negrita, el modelo que mejor predice a cada jugador. Acierta de quién es en {mejores} de {len(nombres)}.", ""]
    return "\n".join(lineas)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("salida", type=Path)
    a.add_argument("datos", nargs="+")
    a.add_argument("--decisiones", type=int, nargs="+", default=[500, 1000, 2000, 5000],
                   help="cuántas decisiones de cada persona se usan; siempre se prueba también con todas")
    a.add_argument("--semilla", type=int, default=1)
    a.add_argument("--maximo-general", type=int, default=10000, help="decisiones que pone cada jugador al general")
    a.add_argument("--minimo-prueba", type=int, default=200, help="decisiones de prueba para evaluar a un jugador")
    a.add_argument("--evaluar", type=int, help="evaluar solo a los que más han jugado; los demás enseñan al general")
    a.add_argument("--tendencias", nargs="+", default=["envidar", "subir", "ordago", "no_quiero"],
                   help="comienzos de acción cuya frecuencia se compara")
    o = a.parse_args()
    o.salida.mkdir(parents=True, exist_ok=True)
    r = experimento(dt.cargar(o.datos), sorted(set(o.decisiones)) + [None], o.semilla, o.maximo_general,
                    o.minimo_prueba, o.tendencias, evaluar_a=o.evaluar)
    (o.salida / "resultados.json").write_text(json.dumps(r, ensure_ascii=False, indent=1), encoding="utf-8")
    texto = informe(r, o.tendencias)
    (o.salida / "informe.md").write_text(texto, encoding="utf-8")
    print(texto)


if __name__ == "__main__":
    main()
