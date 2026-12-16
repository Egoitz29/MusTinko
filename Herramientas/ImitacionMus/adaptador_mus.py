"""Convierte el registro de MusTinko (RegistroExperienciasMus) al formato genérico (Docs/TFG_FORMATO.md).

    python adaptador_mus.py salida.jsonl.gz entrada1 [entrada2 ...]

Cada entrada es un .jsonl, un .jsonl.gz o una carpeta con ellos. Sirve igual para decisiones_online.jsonl
(personas) que para los lotes de Entrenamiento/BaseDatos (bots).
"""
import hashlib
import json
import sys
from collections import Counter
from pathlib import Path

import formato

# Tramos de los envites: (mínimo, máximo, nombre). El valor exacto queda en "extra".
TRAMOS = ((2, 2, "2"), (3, 5, "3a5"), (6, 10, "6a10"), (11, 10 ** 6, "11mas"))

SIMPLES = {"Mus": "mus", "NoHayMus": "no_hay_mus", "Pedrete": "pedrete", "Pasar": "pasar",
           "Quiero": "quiero", "NoQuiero": "no_quiero", "Ordago": "ordago"}
ENVITES = {"Envidar": "envidar", "Reenvidar": "subir"}
QUIEN = ("yo", "rival_siguiente", "companero", "rival_anterior")   # por orden de turno desde el que decide
LANCES = {"Grande": "grande", "Chica": "chica", "Pares": "pares", "JuegoPunto": "juego"}
TEXTOS = {"MUS": "mus", "NO HAY MUS": "no_hay_mus", "PEDRETE": "pedrete", "PASO": "pasar",
          "QUIERO": "quiero", "NO QUIERO": "no_quiero", "ORDAGO": "ordago"}


def tramo(tantos):
    return next(nombre for minimo, maximo, nombre in TRAMOS if minimo <= tantos <= maximo)


def accion(tipo, valor):
    return SIMPLES[tipo] if tipo in SIMPLES else f"{ENVITES[tipo]}_{tramo(valor)}"


def acciones_legales(d):
    """El registro solo lista el envite de 2, pero el motor acepta cualquier cantidad hasta el límite
    (PartidaMus.MaximoEnvidar y MaximoReenvidar): aquí se abren todos los tramos posibles."""
    legales = []
    for texto in d["legales"]:
        tipo = texto.split(":")[0]
        if tipo in SIMPLES:
            legales.append(SIMPLES[tipo])
            continue
        maximo = max(2, d["limite"] - 1) if tipo == "Envidar" else d["limite"] - 1 - d["tantosApostados"]
        legales += [f"{ENVITES[tipo]}_{nombre}" for minimo, _, nombre in TRAMOS if minimo <= maximo]
    return legales


def historial(eventos, jugador):
    """'J2 ENVIDO 5' -> 'companero:grande:envidar_3a5', con los jugadores vistos desde el que decide.
    El lance no viene en el texto: se deduce de los que ya se han cerrado."""
    orden = list(LANCES.values())
    cerrados, salida = 0, []
    for evento in eventos:
        if evento.endswith(" cerrado"):
            cerrados = orden.index(LANCES[evento[:-len(" cerrado")]]) + 1
            continue
        puesto, texto = evento.split(" ", 1)
        quien = QUIEN[(int(puesto[1:]) - jugador) % 4]
        partes = texto.split()
        if partes[0] in ("PARES", "JUEGO"):
            cerrados = orden.index(partes[0].lower())
            salida.append(f"{quien}:{partes[0].lower()}:{'tiene' if partes[1] == 'SI' else 'no_tiene'}")
        elif partes[0] == "DESCARTA":
            salida.append(f"{quien}:descarte:{partes[1]}")
        elif partes[0] == "ENVIDO":
            verbo = "subir" if partes[-1] == "MAS" else "envidar"
            salida.append(f"{quien}:{orden[cerrados]}:{verbo}_{tramo(int(partes[1]))}")
        else:
            donde = "mus" if texto in ("MUS", "NO HAY MUS", "PEDRETE") else orden[cerrados]
            salida.append(f"{quien}:{donde}:{TEXTOS[texto]}")
    return salida


def situacion(d):
    if d["fase"] == "Mus":
        return "mus"
    lance = LANCES[d["fase"]]
    if lance == "juego" and not any(e.endswith("JUEGO SI") for e in d["historial"]):
        lance = "punto"
    tipos = {a.split(":")[0] for a in d["legales"]}
    if "Pasar" in tipos:
        return lance + ":abrir"
    return lance + (":responder_ordago" if "Ordago" in d["estadoEnvite"] else ":responder")


def convertir(d, turno):
    """Una línea del registro -> una decisión genérica."""
    online = "tipo" in d
    yo = d["jugador"]
    descartes = d["descartesJugadores"]
    estado = {
        "posicion": str(d["posicion"]),
        "carta1": d["rangos"][0], "carta2": d["rangos"][1], "carta3": d["rangos"][2], "carta4": d["rangos"][3],
        "pares": d["pares"],
        "puntos_juego": d["puntosJuego"],
        "tantos_propios": d["puntosPropios"],
        "tantos_rivales": d["puntosRivales"],
        "limite": d["limite"],
        "tantos_apostados": d["tantosApostados"],
        "envida": {-1: "nadie", 0: "rivales", 1: "nosotros"}[d["envidaPropia"]],
        "mus_corrido": d["musCorrido"],
        "ronda_mus": d["rondaMus"],
        "senas_companero": d["senalesRecibidas"],
        "historial": historial(d["historial"], yo),
    }
    for i, quien in enumerate(QUIEN):
        estado["descartes_" + quien] = descartes[(yo + i) % 4]

    return {
        "v": formato.VERSION,
        "juego": "mus",
        "partida": f"{'online' if online else 'bots'}-{d['partida']}",
        "turno": turno,
        "jugador": d["idJugador"] if online else "bot:" + d["bot"],
        "situacion": situacion(d),
        "estado": estado,
        "legales": acciones_legales(d),
        "accion": accion(d["accionTipo"], d["accionValor"]),
        "extra": {"mano": d["mano"], "valor": d["accionValor"]},
    }


def motivo_para_saltar(d):
    if d.get("tipo", "decision") != "decision":
        return "cabecera de envío" if d["tipo"] == "envio" else "fin de partida"
    if "limite" not in d or "legales" not in d:
        return "registro antiguo (sin límite de tantos)"
    if "tipo" in d and not d.get("idJugador"):
        # Bots de la mesa, jugadas elegidas por tiempo y partidas de antes de pedir permiso.
        return "online sin id de jugador"
    if d["fase"] == "Descarte":
        return "descarte (fuera del estudio)"
    if len(d["legales"]) < 2:
        return "sin elección (una sola jugada legal)"
    return None


def convertir_archivos(rutas, saltadas):
    """Va dando las decisiones genéricas de todos los archivos. Cuenta en 'saltadas' las que no valen."""
    vistas = set()      # el mismo archivo puede llegar dos veces, o en una versión más larga
    turnos = Counter()
    for ruta in rutas:
        with formato.abrir(ruta, "r") as f:
            for n, linea in enumerate(f, 1):
                linea = linea.strip()
                if not linea:
                    continue
                try:
                    d = json.loads(linea)
                except json.JSONDecodeError:
                    saltadas["línea cortada"] += 1   # el juego se cerró mientras escribía
                    continue
                motivo = motivo_para_saltar(d)
                if motivo is None:
                    huella = hashlib.blake2b(linea.encode("utf-8"), digest_size=12).digest()
                    if huella in vistas:
                        motivo = "repetida"
                    vistas.add(huella)
                if motivo:
                    saltadas[motivo] += 1
                    continue
                clave = ("tipo" in d, d["partida"])
                try:
                    yield formato.validar(convertir(d, turnos[clave]))
                except (KeyError, ValueError, IndexError, StopIteration) as e:
                    raise formato.FormatoInvalido(f"{ruta}, línea {n}: {e!r}") from e
                turnos[clave] += 1


def archivos(entradas):
    rutas = []
    for entrada in map(Path, entradas):
        if entrada.is_dir():
            rutas += sorted(p for p in entrada.iterdir() if p.name.endswith((".jsonl", ".jsonl.gz")))
        elif entrada.is_file():
            rutas.append(entrada)
        else:
            raise SystemExit(f"No existe: {entrada}")
    return rutas


def main(argumentos):
    sys.stdout.reconfigure(encoding="utf-8")
    if len(argumentos) < 2:
        raise SystemExit(__doc__)
    salida, rutas = Path(argumentos[0]), archivos(argumentos[1:])
    if salida.resolve() in {r.resolve() for r in rutas}:
        raise SystemExit("La salida no puede ser uno de los archivos de entrada.")
    salida.parent.mkdir(parents=True, exist_ok=True)

    saltadas, decisiones, partidas = Counter(), Counter(), {}

    def contar():
        for d in convertir_archivos(rutas, saltadas):
            decisiones[d["jugador"]] += 1
            partidas.setdefault(d["jugador"], set()).add(d["partida"])
            yield d

    total = formato.escribir(salida, contar())
    print(f"{total} decisiones de {len(rutas)} archivo(s) -> {salida}")
    for jugador, n in decisiones.most_common():
        print(f"  {jugador}: {n} decisiones en {len(partidas[jugador])} partidas")
    for motivo, n in saltadas.most_common():
        print(f"  no usadas, {motivo}: {n}")


if __name__ == "__main__":
    main(sys.argv[1:])
