"""Ambiente de taberna de MusTinko, sintetizado (sin grabaciones de terceros).

Uso:  python3 ambiente.py <salida.wav> [segundos]
Mezcla: murmullo de gente al fondo (voces sintetizadas con las cinco vocales del castellano), vasos que
chocan de vez en cuando, algun golpe de jarra en la barra y el fuego de la chimenea.
Todo se calcula en un bufer circular, asi que el bucle no tiene corte: el final empalma con el principio.
"""
import sys

import numpy as np
import soundfile as sf
from scipy import signal

SR = 44100
rng = np.random.default_rng(29)

VOCALES = {  # F1, F2, F3 (Hz) y anchos de banda
    'a': (800, 1250, 2600), 'e': (450, 1900, 2600), 'i': (300, 2250, 3000),
    'o': (500, 900, 2450), 'u': (330, 780, 2300),
}
ANCHOS = (90, 120, 160)


def resonador(f, ancho):
    r = np.exp(-np.pi * ancho / SR)
    th = 2 * np.pi * f / SR
    b = [1 - r]
    a = [1, -2 * r * np.cos(th), r * r]
    return b, a


def suma_circular(destino, x, inicio):
    n = len(destino)
    inicio %= n
    fin = inicio + len(x)
    if fin <= n:
        destino[inicio:fin] += x
    else:
        corte = n - inicio
        destino[inicio:] += x[:corte]
        suma_circular(destino, x[corte:], 0)


def filtro_circular(x, b, a):
    """Filtra como si la senal se repitiera: se pasa dos veces y se queda la segunda."""
    doble = np.concatenate([x, x], axis=0)
    return signal.lfilter(b, a, doble, axis=0)[len(x):]


def silaba(f0, dur, vocal, inicio_ruido):
    n = int(dur * SR)
    t = np.arange(n) / SR
    # tono que baja un poco al final de cada silaba, con algo de temblor
    tono = f0 * (1 + 0.06 * np.sin(2 * np.pi * rng.uniform(3, 6) * t) - 0.08 * t / dur)
    fase = np.cumsum(tono) / SR
    fuente = (fase % 1.0) * 2 - 1                      # diente de sierra = pulsos de la glotis, aproximados
    fuente = signal.lfilter([1, -0.95], [1], fuente)   # menos graves
    fuente += 0.08 * rng.standard_normal(n)            # aire
    salida = np.zeros(n)
    for f, an, g in zip(VOCALES[vocal], ANCHOS, (1.0, 0.6, 0.3)):
        b, a = resonador(f * rng.uniform(0.93, 1.07), an)
        salida += g * signal.lfilter(b, a, fuente)
    env = np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 1.5
    salida *= env
    if inicio_ruido:   # consonante: un soplo corto al empezar
        m = min(n, int(0.04 * SR))
        ruido = rng.standard_normal(m) * np.hanning(m * 2)[:m][::-1] * 0.25
        b, a = signal.butter(2, [2500 / (SR / 2), 6000 / (SR / 2)], 'band')
        salida[:m] += signal.lfilter(b, a, ruido)
    return salida


def hablante(largo, mujer):
    x = np.zeros(largo)
    f0 = rng.uniform(175, 235) if mujer else rng.uniform(92, 140)
    t = rng.uniform(0, largo / SR)
    total = 0.0
    while total < largo / SR:
        frase = rng.uniform(1.2, 4.5)
        fin = t + frase
        while t < fin:
            d = rng.uniform(0.11, 0.26)
            v = rng.choice(list(VOCALES), p=[0.3, 0.27, 0.13, 0.22, 0.08])
            alto = f0 * rng.uniform(0.9, 1.15)
            suma_circular(x, silaba(alto, d, v, rng.random() < 0.55) * rng.uniform(0.6, 1.0), int(t * SR))
            t += d * rng.uniform(0.85, 1.05)
        pausa = rng.uniform(0.5, 2.8)
        t += pausa
        total += frase + pausa
    return x


def vaso(largo_s=1.2):
    n = int(largo_s * SR)
    t = np.arange(n) / SR
    base = rng.uniform(2100, 3300)
    x = np.zeros(n)
    for k, (rel, dec, g) in enumerate([(1, 7, 1), (2.32, 11, 0.6), (3.9, 16, 0.35), (5.6, 22, 0.2)]):
        x += g * np.sin(2 * np.pi * base * rel * rng.uniform(0.99, 1.01) * t + rng.uniform(0, 6)) * np.exp(-dec * t)
    golpe = int(0.004 * SR)
    x[:golpe] += rng.standard_normal(golpe) * 0.5 * np.linspace(1, 0, golpe)
    return x


def jarra():
    n = int(0.35 * SR)
    t = np.arange(n) / SR
    ruido = rng.standard_normal(n) * np.exp(-28 * t)
    b, a = signal.butter(2, [90 / (SR / 2), 420 / (SR / 2)], 'band')
    cuerpo = signal.lfilter(b, a, ruido) * 3
    return cuerpo + 0.4 * np.sin(2 * np.pi * rng.uniform(140, 190) * t) * np.exp(-20 * t)


def chasquido():
    n = int(rng.uniform(0.002, 0.012) * SR)
    x = rng.standard_normal(n) * np.exp(-np.linspace(0, 6, n))
    return x


def sala(largo, rt60=1.1):
    """Respuesta de una sala de madera mediana (ruido que se apaga), una por canal."""
    n = int(rt60 * 1.3 * SR)
    t = np.arange(n) / SR
    ir = rng.standard_normal((n, 2)) * np.exp(-6.9 * t / rt60)[:, None]
    b, a = signal.butter(2, 3800 / (SR / 2))
    ir = signal.lfilter(b, a, ir, axis=0)
    ir[: int(0.012 * SR)] *= np.linspace(0, 1, int(0.012 * SR))[:, None]
    ir /= np.sqrt((ir ** 2).sum(axis=0))
    return ir


def convolucion_circular(x, ir):
    n = len(x)
    salida = np.zeros((n, 2))
    for c in range(2):
        X = np.fft.rfft(x[:, c] if x.ndim == 2 else x, n)
        H = np.fft.rfft(ir[:, c], n) if len(ir) <= n else None
        salida[:, c] = np.fft.irfft(X * H, n)
    return salida


def panear(x, pan):
    a = (pan + 1) * np.pi / 4
    return np.stack([x * np.cos(a), x * np.sin(a)], axis=1)


def main(ruta, segundos=64):
    largo = int(segundos * SR)

    # --- murmullo: 14 personas a distintas distancias
    gente = np.zeros((largo, 2))
    for i in range(14):
        voz = hablante(largo, mujer=i % 3 == 0)
        voz /= np.sqrt(np.mean(voz ** 2)) + 1e-9
        gente += panear(voz * rng.uniform(0.35, 1.0), rng.uniform(-0.85, 0.85))
    b, a = signal.butter(2, 2600 / (SR / 2))   # de lejos se pierden los agudos
    gente = filtro_circular(gente, b, a)
    gente = 0.35 * gente + convolucion_circular(gente, sala(largo))
    gente /= np.sqrt(np.mean(gente ** 2))

    # --- vasos que chocan y jarras en la barra
    cosas = np.zeros((largo, 2))
    t = rng.uniform(1, 4)
    while t < segundos:
        pan = rng.uniform(-0.8, 0.8)
        g = rng.uniform(0.25, 0.7)
        suma_circular_estereo(cosas, panear(vaso() * g, pan), int(t * SR))
        if rng.random() < 0.45:   # brindis: segundo choque casi a la vez
            suma_circular_estereo(cosas, panear(vaso() * g * 0.8, pan + 0.05), int((t + rng.uniform(0.05, 0.12)) * SR))
        t += rng.uniform(3.5, 9)
    t = rng.uniform(2, 6)
    while t < segundos:
        suma_circular_estereo(cosas, panear(jarra() * rng.uniform(0.5, 1), rng.uniform(-0.7, 0.7)), int(t * SR))
        t += rng.uniform(6, 14)
    cosas = 0.5 * cosas + convolucion_circular(cosas, sala(largo, 0.9))

    # --- chimenea a un lado: rumor grave y chasquidos sueltos
    fuego = np.zeros(largo)
    rumor = rng.standard_normal(largo)
    b, a = signal.butter(2, 160 / (SR / 2))
    rumor = filtro_circular(rumor, b, a)
    lento = filtro_circular(rng.standard_normal(largo), *signal.butter(1, 0.6 / (SR / 2)))
    rumor *= 1 + 0.5 * lento / (np.abs(lento).max() + 1e-9)
    fuego += rumor / np.sqrt(np.mean(rumor ** 2)) * 0.5
    t = 0.0
    while t < segundos:
        if rng.random() < 0.15:   # rafaga de chasquidos
            for _ in range(rng.integers(3, 9)):
                suma_circular(fuego, chasquido() * rng.uniform(1, 4), int((t + rng.uniform(0, 0.25)) * SR))
        else:
            suma_circular(fuego, chasquido() * rng.uniform(0.6, 3), int(t * SR))
        t += rng.exponential(0.35)
    b, a = signal.butter(1, 6000 / (SR / 2))
    fuego = filtro_circular(fuego, b, a)
    fuego = panear(fuego, -0.55)
    fuego = 0.6 * fuego + convolucion_circular(fuego, sala(largo, 0.6))

    # --- tono de la sala: ruido rosa muy bajo para que nunca haya silencio digital
    rosa = filtro_circular(rng.standard_normal((largo, 2)), [0.049922, -0.095993, 0.050613, -0.004408],
                           [1, -2.494956, 2.017265, -0.522189])
    rosa /= np.sqrt(np.mean(rosa ** 2))

    mezcla = 1.0 * gente + 0.55 * cosas / (np.sqrt(np.mean(cosas ** 2)) * 6 + 1e-9) + 0.22 * fuego / np.sqrt(np.mean(fuego ** 2)) + 0.05 * rosa
    mezcla /= np.abs(mezcla).max() * 1.12
    sf.write(ruta, mezcla.astype(np.float32), SR, subtype='FLOAT')


def suma_circular_estereo(destino, x, inicio):
    for c in range(2):
        col = destino[:, c]
        suma_circular(col, x[:, c], inicio)
        destino[:, c] = col


if __name__ == '__main__':
    main(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 64)
