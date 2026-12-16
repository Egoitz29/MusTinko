"""División por partidas y paso de las decisiones a números. No sabe nada del mus."""
import hashlib
from collections import Counter

import numpy as np

import formato


def cargar(rutas):
    return [d for ruta in rutas for d in formato.leer(ruta)]


def en_prueba(partida, semilla, proporcion=0.2):
    """La partida entera va a entrenamiento o a prueba. Sale de su id, así que añadir datos no cambia a las demás."""
    huella = hashlib.blake2b(f"{semilla}:{partida}".encode(), digest_size=8).digest()
    return int.from_bytes(huella, "big") / 2 ** 64 < proporcion


def por_partidas(decisiones, azar):
    """Las decisiones agrupadas en partidas enteras, en orden al azar."""
    grupos = {}
    for d in decisiones:
        grupos.setdefault(d["partida"], []).append(d)
    claves = sorted(grupos)
    return [grupos[claves[i]] for i in azar.permutation(len(claves))]


def recortar(partidas, maximo):
    """Partidas enteras hasta llegar a 'maximo' decisiones (None = todas)."""
    elegidas, total = [], 0
    for partida in partidas:
        if maximo is not None and total >= maximo:
            break
        elegidas.append(partida)
        total += len(partida)
    return elegidas


def entrenar_y_validar(partidas, proporcion=0.2):
    """Separa partidas enteras para validar (parar a tiempo). Devuelve dos listas de decisiones."""
    n = max(1, round(len(partidas) * proporcion))
    if len(partidas) < 2:
        raise ValueError("hacen falta al menos 2 partidas para entrenar y validar")
    plano = lambda grupos: [d for g in grupos for d in g]
    return plano(partidas[n:]), plano(partidas[:n])


class Codificador:
    """Pasa 'situacion' y 'estado' a un vector. Aprende categorías, medias y desviaciones solo del entrenamiento."""

    MINIMO = 5   # un texto que sale menos veces no tiene entrada propia

    def __init__(self, decisiones):
        numeros, textos, acciones = {}, Counter(), set()
        for d in decisiones:
            acciones.update(d["legales"])
            for clave, valor in self._partes(d):
                if isinstance(valor, str):
                    textos[clave, valor] += 1
                else:
                    numeros.setdefault(clave, []).append(valor)

        self.acciones = {a: i for i, a in enumerate(sorted(acciones))}
        self.numeros = {}
        for clave in sorted(numeros):
            v = np.asarray(numeros[clave], dtype=np.float64)
            self.numeros[clave] = (len(self.numeros), float(v.mean()), float(v.std()) or 1.0)
        base = len(self.numeros)
        conocidos = sorted(c for c, n in textos.items() if n >= self.MINIMO)
        self.textos = {c: base + i for i, c in enumerate(conocidos)}
        self.entradas = base + len(conocidos)

    @staticmethod
    def _partes(d):
        yield "situacion", d["situacion"]
        for nombre, valor in d["estado"].items():
            if valor is None:
                yield nombre, "(no se sabe)"
            elif isinstance(valor, list):
                for x in valor:
                    yield nombre, x
            elif isinstance(valor, str):
                yield nombre, valor
            else:
                yield nombre, float(valor)

    def codificar(self, decisiones):
        x = np.zeros((len(decisiones), self.entradas), dtype=np.float32)
        legales = np.zeros((len(decisiones), len(self.acciones)), dtype=bool)
        y = np.zeros(len(decisiones), dtype=np.int64)
        for i, d in enumerate(decisiones):
            for clave, valor in self._partes(d):
                if isinstance(valor, str):
                    k = self.textos.get((clave, valor))
                    if k is not None:
                        x[i, k] = 1.0
                elif clave in self.numeros:
                    k, media, desviacion = self.numeros[clave]
                    x[i, k] = (valor - media) / desviacion
            legales[i, [self.acciones[a] for a in d["legales"]]] = True
            y[i] = self.acciones[d["accion"]]
        return Datos(x, legales, y, np.array([d["situacion"] for d in decisiones]),
                     np.array([d["partida"] for d in decisiones]))


class Datos:
    def __init__(self, x, legales, y, situacion, partida):
        self.x, self.legales, self.y, self.situacion, self.partida = x, legales, y, situacion, partida

    def __len__(self):
        return len(self.y)
