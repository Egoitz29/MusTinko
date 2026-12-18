"""Deja listos los audios grabados por musica.py y ambiente.py para Unity.

Uso:  python3 postproceso.py <carpeta_wav> <carpeta_ogg_temporal> <duraciones.json de musica.py>
- Bucles (menu, mesa): se corta en el compas exacto y la cola de reverberacion se suma al principio,
  asi el empalme no se nota.
- Sintonias y efectos: se quita el silencio del principio (tienen que sonar al momento) y del final.
- Todo se iguala en sonoridad (LUFS) para que los volumenes del juego signifiquen algo, sin pasar de -1 dB.
"""
import json
import os
import subprocess
import sys

import numpy as np
import pyloudnorm as pyln
import soundfile as sf

# nombre: (tipo, LUFS objetivo, mono)
PIEZAS = {
    'menu': ('bucle', -17.0, False),
    'mesa': ('bucle', -19.0, False),
    'ambiente': ('ambiente', -21.0, False),
    'victoria': ('sintonia', -15.0, False),
    'derrota': ('sintonia', -17.0, False),
    'ordago': ('sintonia', -14.0, False),
    'turno': ('efecto', -18.0, True),
    'reloj': ('efecto', -22.0, True),
}
CALIDAD = {'bucle': 4, 'ambiente': 3, 'sintonia': 5, 'efecto': 5}


def limitar(x, techo_db=-1.0):
    techo = 10 ** (techo_db / 20)
    pico = np.abs(x).max()
    if pico <= techo:
        return x
    # compresion suave solo de lo que pasa del 70 % del techo
    umbral = techo * 0.7
    s = np.sign(x)
    a = np.abs(x)
    encima = a > umbral
    a[encima] = umbral + (techo - umbral) * np.tanh((a[encima] - umbral) / (techo - umbral))
    return s * a


def recortar(x, sr, umbral_db=-58, cola_ms=60, quitar_inicio=True):
    nivel = np.abs(x).max(axis=1) if x.ndim == 2 else np.abs(x)
    umbral = 10 ** (umbral_db / 20) * nivel.max()
    activos = np.where(nivel > umbral)[0]
    ini = max(0, activos[0] - int(0.002 * sr)) if quitar_inicio else 0
    fin = min(len(x), activos[-1] + int(cola_ms / 1000 * sr))
    y = x[ini:fin].copy()
    f = min(len(y), int(0.05 * sr))
    y[-f:] *= np.linspace(1, 0, f)[:, None] if y.ndim == 2 else np.linspace(1, 0, f)
    return y


def main(origen, destino, ruta_duraciones):
    os.makedirs(destino, exist_ok=True)
    with open(ruta_duraciones) as j:
        duraciones = json.load(j)
    for nombre, (tipo, lufs, mono) in PIEZAS.items():
        x, sr = sf.read(os.path.join(origen, nombre + '.wav'), always_2d=True)
        if tipo == 'bucle':
            n = int(round(duraciones[nombre] * sr))
            cuerpo = x[:n].copy()
            cola = x[n:]
            cuerpo[:len(cola)] += cola[:n]
            x = cuerpo
        elif tipo in ('sintonia', 'efecto'):
            x = recortar(x, sr)
        if mono:
            x = x.mean(axis=1, keepdims=True)
        medidor = pyln.Meter(sr, block_size=0.4 if len(x) > 0.5 * sr else 0.1)
        try:
            actual = medidor.integrated_loudness(x)
        except ValueError:
            actual = 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-12)
        x = x * 10 ** ((lufs - actual) / 20)
        x = limitar(x)
        wav = os.path.join(destino, nombre + '.wav')
        sf.write(wav, x.astype(np.float32), sr, subtype='PCM_16')
        ogg = os.path.join(destino, nombre + '.ogg')
        subprocess.run(['oggenc', '-Q', '-q', str(CALIDAD[tipo]), '-o', ogg, wav], check=True)
        os.remove(wav)
        print('%-9s %6.2f s  %5.1f LUFS -> %5.1f  pico %5.1f dB  %4d KB' % (
            nombre, len(x) / sr, actual, lufs, 20 * np.log10(np.abs(x).max()), os.path.getsize(ogg) // 1024))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3])
