"""Convierte manos de póker sin límite (formato PHH) al formato genérico (Docs/TFG_FORMATO.md).

    python adaptador_poker.py salida.jsonl.gz entrada [más entradas] [--jugadores 60] [--maximo 6000]

Cada entrada es un .phhs, una carpeta o un .zip con ellos. Base de datos: Juho Kim, "A Dataset of Poker Hand Histories",
https://doi.org/10.5281/zenodo.13997158 (CC BY 4.0). Se quedan los --jugadores con más decisiones.

Las cartas propias no se usan NUNCA, ni siquiera cuando la base las enseña: solo se ven si la mano llega al final, así que
saberlas sería saber también cómo acabó.
"""
import argparse
import ast
import re
import sys
import zipfile
from collections import Counter
from pathlib import Path

import formato

CALLES = {0: "preflop", 3: "flop", 4: "turn", 5: "river"}
# Apuestas, en proporción al bote, y subidas, en veces lo que hay que igualar: (desde, hasta, nombre).
APUESTAS = ((0, 0.4, "poca"), (0.4, 0.75, "media"), (0.75, 1.1, "bote"), (1.1, 1e9, "mas"))
SUBIDAS = ((0, 2.5, "x2"), (2.5, 3.5, "x3"), (3.5, 1e9, "x4mas"))
CENTIMO = 0.011
COMISION = 0.06   # como mucho; lo normal es un 5 %


class ManoRara(ValueError):
    pass


def manos(texto):
    """Las manos de un .phhs, cada una como un diccionario con sus campos sin interpretar."""
    for bloque in re.split(r"^\[\d+\]\s*$", texto, flags=re.M)[1:]:
        yield dict(linea.split(" = ", 1) for linea in bloque.strip().splitlines() if " = " in linea)


def tramo(tramos, valor):
    return next(nombre for desde, hasta, nombre in tramos if valor < hasta)


def textura(mesa):
    """Cómo son las cartas comunes: la más alta, si hay pareja, cuántas del mismo palo y cuántas cerca de escalera."""
    if not mesa:
        return {"mesa_alta": None, "mesa_pareja": None, "mesa_color": None, "mesa_escalera": None}
    valores = ["23456789TJQKA".index(c[0]) + 2 for c in mesa]
    distintos = set(valores) | ({1} if 14 in valores else set())
    return {"mesa_alta": max(valores), "mesa_pareja": len(set(valores)) < len(valores),
            "mesa_color": max(Counter(c[1] for c in mesa).values()),
            "mesa_escalera": max(sum(v in distintos for v in range(i, i + 5)) for i in range(1, 11))}


def posicion(i, n):
    """El 0 es la ciega pequeña y el último, el botón."""
    if i < 2:
        return ("ciega_pequena", "ciega_grande")[i]
    return {1: "boton", 2: "antes_del_boton"}.get(n - i, "primeras")


def decisiones_de(mano, sala, saltadas):
    """Rejuega la mano y devuelve sus decisiones como (id del jugador, decisión sin turno). Comprueba que el dinero cuadra."""
    v = {c: ast.literal_eval(mano[c]) for c in ("blinds_or_straddles", "starting_stacks", "actions", "players", "table")}
    ids, fichas, ciegas = v["players"], [float(x) for x in v["starting_stacks"]], [abs(float(x)) for x in v["blinds_or_straddles"]]
    # En negativo viene la ciega que pone quien acaba de sentarse: está apostada igual que las demás.
    n = len(ids)
    if mano["variant"].strip("'") != "NT" or n < 3:
        raise ManoRara("no es sin límite o solo hay dos jugadores")
    if any(float(x) for x in ast.literal_eval(mano["antes"])):
        raise ManoRara("con antes")

    grande = float(ast.literal_eval(mano["min_bet"]))
    en_calle = [min(c, f) for c, f in zip(ciegas, fichas)]
    queda = [f - c for f, c in zip(fichas, en_calle)]
    total = list(en_calle)
    vivos, mesa, historial, salida = set(range(n)), [], [], []
    maximo, ultima_subida, subidas, agresor = max(max(en_calle), grande), grande, 0, None

    def comprobar_ronda():
        """Nadie que siga y tenga fichas puede deber nada al acabar una ronda."""
        if len(vivos) > 1 and any(queda[k] > CENTIMO and en_calle[k] < max(en_calle) - CENTIMO for k in vivos):
            raise ManoRara("ronda sin cerrar")

    for accion in v["actions"]:
        partes = accion.split()
        if partes[:2] == ["d", "db"]:
            comprobar_ronda()
            mesa += re.findall("..", partes[2])
            if len(mesa) not in CALLES:
                raise ManoRara("cartas comunes raras")
            en_calle, maximo, ultima_subida, subidas = [0.0] * n, 0.0, grande, 0
            continue
        if partes[0] == "d" or partes[1] == "sm":
            continue

        i, calle = int(partes[0][1:]) - 1, CALLES[len(mesa)]
        if i not in vivos:
            raise ManoRara("habla alguien que ya no está")
        tope, pagar, bote = en_calle[i] + queda[i], min(maximo - en_calle[i], queda[i]), sum(total)
        gratis = pagar < CENTIMO
        otros = [k for k in vivos if k != i]
        verbo, tramos = ("apostar", APUESTAS) if maximo == 0 else ("subir", SUBIDAS)

        def nombre(hasta):
            if hasta >= tope - CENTIMO:
                return f"{verbo}_todo"
            return f"{verbo}_{tramo(tramos, hasta / (maximo or bote))}"

        legales = ["pasar"] if gratis else ["no_ir", "igualar"]
        if tope > maximo + CENTIMO and any(queda[k] > CENTIMO for k in otros):
            minimo = maximo + ultima_subida
            base = maximo or bote
            legales += [f"{verbo}_{t}" for desde, hasta, t in tramos if desde * base < tope - CENTIMO and hasta * base > minimo]
            legales.append(f"{verbo}_todo")

        if partes[1] == "f":
            hecha = "no_ir"
        elif partes[1] == "cc":
            hecha = "pasar" if gratis else "igualar"
        elif partes[1] == "cbr":
            hasta = float(partes[2])
            if hasta <= maximo or hasta > tope + CENTIMO:
                raise ManoRara("apuesta imposible")
            hecha = nombre(hasta)
        else:
            raise ManoRara("acción desconocida")

        if queda[i] <= CENTIMO:
            raise ManoRara("habla alguien sin fichas")
        if len(legales) < 2:
            saltadas["sin elección"] += 1
        elif hecha not in legales:
            saltadas["se va pudiendo pasar" if hecha == "no_ir" else "tamaño no permitido"] += 1
        else:
            if calle != "preflop":
                situacion = f"{calle}:{'abrir' if gratis else 'responder'}"
            else:
                situacion = "preflop:" + ("gratis" if gratis else ("sin_subir", "ante_subida", "ante_resubida")[min(subidas, 2)])
            salida.append((ids[i], {
                "v": formato.VERSION, "juego": "poker", "partida": f"{sala}-{v['table']}-{mano['day']}", "situacion": situacion,
                "estado": {
                    "posicion": posicion(i, n), "jugadores": n, "vivos": len(vivos),
                    "hablan_despues": sum(k > i and queda[k] > CENTIMO for k in vivos),
                    "bote_ciegas": round(bote / grande, 2), "a_pagar_ciegas": round(pagar / grande, 2),
                    "precio": round(pagar / (bote + pagar), 3),
                    "fichas_ciegas": round(queda[i] / grande, 1),
                    "fichas_rival_ciegas": round(max((queda[k] for k in otros), default=0) / grande, 1),
                    "subidas": subidas, "agresor": "nadie" if agresor is None else "yo" if agresor == i else "rival",
                    **textura(mesa),
                    "historial": [f"{'yo' if quien == i else 'rival'}:{que}" for quien, que in historial],
                },
                "legales": legales, "accion": hecha,
                "extra": {"mano": str(mano.get("hand", "")).strip("'"), "cantidad": float(partes[2]) if partes[1] == "cbr" else 0},
            }))

        if hecha == "no_ir":
            vivos.discard(i)
        else:
            hasta = float(partes[2]) if partes[1] == "cbr" else en_calle[i] + pagar
            puesto = hasta - en_calle[i]
            en_calle[i], queda[i], total[i] = hasta, queda[i] - puesto, total[i] + puesto
            historial.append((i, f"{calle}:{hecha}"))
            if partes[1] == "cbr":
                ultima_subida, maximo = max(ultima_subida, hasta - maximo), hasta
                subidas, agresor = subidas + 1, i

    comprobar_ronda()
    if len(vivos) > 1 and len(mesa) < 5:
        raise ManoRara("mano sin acabar")

    # Lo que nadie ha igualado se devuelve. Con eso tiene que salir lo que dice la base: las fichas finales, si las trae,
    # y si no, que lo repartido sea el bote menos la comisión de la sala. Muchas manos no dicen quién ganó (falta o pone
    # todo ceros): no se tiran, porque casi todas las que llegan al final son así y parecería que nadie iguala nunca.
    mayor, segundo = sorted(total, reverse=True)[:2]
    devuelto = [mayor - segundo if t == mayor else 0 for t in total]
    ganado, bote = ast.literal_eval(mano.get("winnings", "[]")), sum(total) - sum(devuelto)
    if not any(ganado):
        bien = True
    elif "finishing_stacks" in mano:
        final = ast.literal_eval(mano["finishing_stacks"])
        bien = all(abs(f - t + d + g - x) <= 2 * CENTIMO for f, t, d, g, x in zip(fichas, total, devuelto, ganado, final))
    else:
        bien = -2 * CENTIMO <= bote - sum(ganado) <= COMISION * bote + 2 * CENTIMO
    if not bien:
        raise ManoRara("el dinero no cuadra")
    return salida


def textos(entradas):
    """Va dando (nombre, contenido) de todos los .phhs, en orden."""
    for entrada in map(Path, entradas):
        if entrada.suffix == ".zip":
            with zipfile.ZipFile(entrada) as z:
                for nombre in sorted(n for n in z.namelist() if n.endswith(".phhs")):
                    yield nombre, z.read(nombre).decode("utf-8")
        elif entrada.is_dir():
            yield from textos(sorted(r for r in entrada.rglob("*") if r.suffix in (".phhs", ".zip")))
        elif entrada.is_file():
            yield str(entrada), entrada.read_text(encoding="utf-8")
        else:
            raise SystemExit(f"No existe: {entrada}")


def convertir_archivos(entradas, saltadas):
    """Va dando (id del jugador, decisión sin 'turno' ni 'jugador') de todas las manos, sin repetir manos."""
    vistas = set()
    for _, texto in textos(entradas):
        for mano in manos(texto):
            sala = mano.get("venue", "'sala'").strip("'").replace(" ", "")
            clave = (sala, mano.get("hand"))
            if clave[1] and clave in vistas:
                saltadas["mano repetida"] += 1
                continue
            vistas.add(clave)
            try:
                yield from decisiones_de(mano, sala, saltadas)
            except (ManoRara, KeyError) as e:
                saltadas[f"mano: {e}"] += 1


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("salida", type=Path)
    a.add_argument("entradas", nargs="+")
    a.add_argument("--jugadores", type=int, default=60, help="cuántos se guardan, los que más han jugado")
    a.add_argument("--maximo", type=int, default=6000, help="decisiones como mucho de cada uno")
    o = a.parse_args()
    o.salida.parent.mkdir(parents=True, exist_ok=True)

    cuantas = Counter(j for j, _ in convertir_archivos(o.entradas, Counter()))
    if not cuantas:
        raise SystemExit("No hay ninguna decisión en esas entradas.")
    nombres = {j: f"poker:{i:02d}" for i, (j, _) in enumerate(cuantas.most_common(o.jugadores), 1)}
    saltadas, guardadas, turnos, mesas = Counter(), Counter(), Counter(), {}

    def elegir():
        for j, d in convertir_archivos(o.entradas, saltadas):
            nombre = nombres.get(j)
            if nombre is None or guardadas[nombre] >= o.maximo:
                continue
            guardadas[nombre] += 1
            mesas.setdefault(nombre, set()).add(d["partida"])
            turno = turnos[d["partida"]]
            turnos[d["partida"]] += 1
            yield {**d, "jugador": nombre, "turno": turno}

    total = formato.escribir(o.salida, elegir())
    print(f"{sum(cuantas.values())} decisiones de {len(cuantas)} jugadores; se guardan {total} de {len(nombres)} -> {o.salida}")
    for nombre in sorted(guardadas):
        print(f"  {nombre}: {guardadas[nombre]} decisiones en {len(mesas[nombre])} mesas")
    for motivo, n in saltadas.most_common():
        print(f"  no usadas, {motivo}: {n}")


if __name__ == "__main__":
    main()
