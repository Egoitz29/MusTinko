"""Medidas de imitación. 'p' son las probabilidades de cada acción, una fila por decisión."""
import numpy as np


def perdidas(p, datos):
    """-log de la probabilidad que se le dio a lo que hizo la persona, decisión a decisión."""
    return -np.log(np.maximum(p[np.arange(len(datos)), datos.y], 1e-12))


def nll(p, datos):
    return float(perdidas(p, datos).mean())


def aciertos(p, datos):
    return float((p.argmax(1) == datos.y).mean())


def jensen_shannon(a, b):
    """Divergencia en bits: 0 = iguales, 1 = no tienen nada en común."""
    m = (a + b) / 2
    kl = lambda u: float(np.sum(u[u > 0] * np.log2(u[u > 0] / m[u > 0])))
    return (kl(a) + kl(b)) / 2


def reparto(p, datos):
    """Por situación: cuántas decisiones, qué hizo la persona y qué haría el modelo, en proporciones."""
    salida = {}
    for s in np.unique(datos.situacion):
        i = datos.situacion == s
        real = np.bincount(datos.y[i], minlength=p.shape[1]) / i.sum()
        salida[str(s)] = (int(i.sum()), real, p[i].mean(0))
    return salida


def js_situaciones(p, datos):
    """Media de Jensen-Shannon entre lo que hace la persona y el modelo, según lo frecuente que es cada situación."""
    partes = reparto(p, datos).values()
    return sum(n * jensen_shannon(real, modelo) for n, real, modelo in partes) / len(datos)


def tendencia(p, datos, acciones, prefijos):
    """Con qué frecuencia elige acciones de ese tipo cuando puede: (persona, modelo)."""
    elegidas = np.array([a.startswith(prefijos) for a in acciones])
    puede = datos.legales[:, elegidas].any(1)
    if not puede.any():
        return None
    return float(elegidas[datos.y[puede]].mean()), float(p[puede][:, elegidas].sum(1).mean())


def diferencia(perdidas_a, perdidas_b, partida, semilla, repeticiones=1000):
    """NLL de A menos NLL de B e intervalo del 95 %. Remuestrea partidas enteras, porque las decisiones
    de una misma partida no son independientes. Negativo = A predice mejor."""
    _, grupo = np.unique(partida, return_inverse=True)
    suma = np.bincount(grupo, perdidas_a - perdidas_b)
    cuantas = np.bincount(grupo)
    azar = np.random.default_rng(semilla)
    i = azar.integers(0, len(suma), (repeticiones, len(suma)))
    medias = suma[i].sum(1) / cuantas[i].sum(1)
    bajo, alto = np.percentile(medias, [2.5, 97.5])
    return float(suma.sum() / cuantas.sum()), float(bajo), float(alto)
