"""Musica original de MusTinko: se compone aqui en MIDI y se graba con el banco FluidR3 (MIT).

Uso:  python3 musica.py <carpeta_salida>
Saca un .mid y un .wav por pieza (menu, mesa, victoria, derrota, ordago, turno, reloj).
Lo llama todo `generar.sh`, que ademas deja los bucles sin corte y los pasa a OGG.
"""
import json
import os
import random
import sys

import mido

TPB = 480                 # ticks por negra
OCT = TPB // 2            # corchea
NOTAS = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}

# Programas General MIDI (empezando en 0)
ACORDEON, GUITARRA, CONTRABAJO, VIOLIN, PIZZICATO, CLARINETE, CUERDAS, TIMBAL, CUERDAS_TREMOLO, TROMPAS = 21, 24, 32, 40, 45, 71, 48, 47, 44, 60
BATERIA = 9
PANDERO, MARACAS, TOM_GRAVE, TOM_MEDIO, BLOQUE_AGUDO, BLOQUE_GRAVE, CLAVES, PLATO, BOMBO, TRIANGULO = 54, 70, 45, 47, 76, 77, 75, 49, 35, 81

ACORDES = {
    'G': ['G2', 'G3', 'B3', 'D4', 'G4'], 'C': ['C3', 'G3', 'C4', 'E4', 'G4'], 'D': ['D3', 'A3', 'D4', 'F#4', 'A4'],
    'Em': ['E2', 'G3', 'B3', 'E4', 'G4'], 'Am': ['A2', 'A3', 'C4', 'E4', 'A4'], 'Bm': ['B2', 'B3', 'D4', 'F#4', 'B4'],
    'F#m': ['F#2', 'A3', 'C#4', 'F#4', 'A4'], 'A': ['A2', 'A3', 'C#4', 'E4', 'A4'], 'A7': ['A2', 'G3', 'C#4', 'E4', 'A4'],
    'D7': ['D3', 'A3', 'C4', 'F#4', 'A4'], 'E': ['E2', 'G#3', 'B3', 'E4', 'G#4'], 'B7': ['B2', 'A3', 'D#4', 'F#4', 'B4'],
}
BAJO = {'G': 'G2', 'C': 'C2', 'D': 'D2', 'Em': 'E2', 'Am': 'A2', 'Bm': 'B1', 'F#m': 'F#2', 'A': 'A1', 'A7': 'A1',
        'D7': 'D2', 'E': 'E2', 'B7': 'B1'}
QUINTA = {'G': 'D2', 'C': 'G2', 'D': 'A2', 'Em': 'B2', 'Am': 'E2', 'Bm': 'F#2', 'F#m': 'C#3', 'A': 'E2', 'A7': 'E2',
          'D7': 'A2', 'E': 'B2', 'B7': 'F#2'}


def midi(nombre):
    if nombre is None or nombre == '-':
        return None
    n = NOTAS[nombre[0]]
    i = 1
    while i < len(nombre) and nombre[i] in '#b':
        n += 1 if nombre[i] == '#' else -1
        i += 1
    return n + 12 * (int(nombre[i:]) + 1)


class Pieza:
    def __init__(self, bpm, compas=4, semilla=1):
        self.bpm = bpm
        self.compas = compas
        self.ev = {}        # canal -> lista de (tick, prioridad, mensaje)
        self.rnd = random.Random(semilla)

    def tick_compas(self, c):
        return c * self.compas * TPB

    def ms(self, ms):
        return int(ms / 1000 * self.bpm / 60 * TPB)

    def _add(self, canal, tick, msg, pri):
        self.ev.setdefault(canal, []).append((max(0, int(tick)), pri, msg))

    def instrumento(self, canal, programa, vol=100, pan=64, reverb=50, chorus=0):
        for cc, v in ((7, vol), (10, pan), (91, reverb), (93, chorus), (11, 127)):
            self._add(canal, 0, mido.Message('control_change', channel=canal, control=cc, value=v), 0)
        if canal != BATERIA:
            self._add(canal, 0, mido.Message('program_change', channel=canal, program=programa), 0)

    def cc(self, canal, tick, control, valor):
        self._add(canal, tick, mido.Message('control_change', channel=canal, control=control, value=int(valor)), 1)

    def nota(self, canal, tick, nota, dur, vel, humano=True, legato=0.92):
        if isinstance(nota, str):
            nota = midi(nota)
        if nota is None:
            return
        if humano:
            tick += self.rnd.randint(-self.ms(7), self.ms(7))
            vel += self.rnd.randint(-6, 6)
        vel = max(1, min(127, int(vel)))
        self._add(canal, tick, mido.Message('note_on', channel=canal, note=nota, velocity=vel), 2)
        self._add(canal, tick + max(10, int(dur * legato)), mido.Message('note_off', channel=canal, note=nota, velocity=0), 1)

    def melodia(self, canal, compas, frase, vel=92, transp=0, legato=0.92, acentos=True):
        """frase: lista de (nota, corcheas). Devuelve el compas en el que acaba."""
        t = self.tick_compas(compas)
        for nota, dur in frase:
            d = int(dur * OCT)
            n = midi(nota)
            if n is not None:
                tiempo_fuerte = acentos and (t % TPB == 0)
                self.nota(canal, t, n + transp, d, vel + (8 if tiempo_fuerte else 0), legato=legato)
            t += d
        return t

    def rasgueo(self, canal, tick, acorde, dur, vel, abajo=True, separacion=14, desde=1):
        notas = [midi(n) for n in ACORDES[acorde][desde:]]
        if not abajo:
            notas = notas[::-1]
        for i, n in enumerate(notas):
            self.nota(canal, tick + self.ms(i * separacion), n, dur, vel - i * 3, humano=(i == 0))

    def guardar(self, ruta, final_compas, cola_seg=0.0):
        mid = mido.MidiFile(ticks_per_beat=TPB)
        meta = mido.MidiTrack()
        meta.append(mido.MetaMessage('set_tempo', tempo=mido.bpm2tempo(self.bpm), time=0))
        meta.append(mido.MetaMessage('time_signature', numerator=self.compas, denominator=4, time=0))
        mid.tracks.append(meta)
        fin = self.tick_compas(final_compas) + self.ms(cola_seg * 1000)
        for canal, lista in sorted(self.ev.items()):
            pista = mido.MidiTrack()
            lista.sort(key=lambda e: (e[0], e[1]))
            ahora = 0
            for tick, _, msg in lista:
                pista.append(msg.copy(time=tick - ahora))
                ahora = tick
            pista.append(mido.MetaMessage('end_of_track', time=max(0, fin - ahora)))
            mid.tracks.append(pista)
        mid.save(ruta)
        return self.tick_compas(final_compas) / TPB * 60 / self.bpm   # segundos del bucle


# ------------------------------------------------------------------ MENU: "Kaixo, taberna" (Sol mayor, 4/4)
# Trikitixa (acordeon diatonico) con la melodia y su segunda voz en terceras, guitarra rasgueada,
# contrabajo de uno-y-tres y pandero. Forma: intro, A, A', B, A'' con todo, y vuelta a la intro.

MENU_A = [
    [('B4', 1), ('C5', 1), ('D5', 2), ('G5', 2), ('D5', 2)],
    [('E5', 2), ('D5', 1), ('C5', 1), ('E5', 2), ('C5', 2)],
    [('D5', 1), ('C5', 1), ('B4', 1), ('A4', 1), ('F#4', 2), ('A4', 2)],
    [('G4', 2), ('B4', 2), ('D5', 4)],
    [('E5', 1), ('F#5', 1), ('G5', 2), ('E5', 2), ('B4', 2)],
    [('C5', 1), ('D5', 1), ('E5', 2), ('G5', 2), ('E5', 2)],
    [('D5', 2), ('F#5', 1), ('E5', 1), ('D5', 1), ('C5', 1), ('A4', 2)],
]
MENU_A_FIN1 = [('G4', 4), ('-', 2), ('D5', 1), ('C5', 1)]
MENU_A_FIN2 = [('G4', 2), ('D4', 1), ('G4', 1), ('B4', 4)]
MENU_ACORDES_A = ['G', 'C', 'D', 'G', 'Em', 'C', 'D', 'G']

MENU_B = [
    [('G5', 2), ('F#5', 1), ('E5', 1), ('B4', 2), ('E5', 2)],
    [('E5', 2), ('D5', 1), ('C5', 1), ('G4', 2), ('C5', 2)],
    [('D5', 1), ('E5', 1), ('D5', 1), ('B4', 1), ('G4', 2), ('B4', 2)],
    [('A4', 2), ('B4', 1), ('C5', 1), ('D5', 4)],
    [('E5', 1), ('F#5', 1), ('G5', 1), ('A5', 1), ('B5', 2), ('G5', 2)],
    [('A5', 1), ('G5', 1), ('E5', 2), ('C5', 2), ('E5', 2)],
    [('C5', 1), ('B4', 1), ('A4', 2), ('D5', 1), ('C5', 1), ('B4', 1), ('A4', 1)],
    [('F#4', 2), ('A4', 2), ('D5', 2), ('C5', 2)],
]
MENU_ACORDES_B = ['Em', 'C', 'G', 'D', 'Em', 'C', 'Am', 'D']

ESCALA_SOL = [midi(n) for n in ['G3', 'A3', 'B3', 'C4', 'D4', 'E4', 'F#4', 'G4', 'A4', 'B4', 'C5', 'D5', 'E5', 'F#5', 'G5', 'A5', 'B5', 'C6']]


def tercera_debajo(n, escala):
    """Segunda voz de trikitixa: la nota de la escala dos grados por debajo (una tercera)."""
    if n is None:
        return None
    for i, e in enumerate(escala):
        if e == n and i >= 2:
            return escala[i - 2]
    return None


def con_terceras(frase, escala):
    salida = []
    for nota, dur in frase:
        n = midi(nota)
        t = tercera_debajo(n, escala)
        salida.append((None if t is None else t, dur))
    return salida


def melodia_midi(p, canal, compas, frase_midi, vel, legato=0.9):
    t = p.tick_compas(compas)
    for n, dur in frase_midi:
        d = int(dur * OCT)
        if n is not None:
            p.nota(canal, t, n, d, vel, legato=legato)
        t += d


def adornar(frase):
    """Variacion para la ultima vuelta: algunas negras se convierten en un mordente rapido (tipico del acordeon)."""
    salida = []
    for i, (nota, dur) in enumerate(frase):
        n = midi(nota)
        if n is not None and dur == 2 and i % 3 == 1:
            arriba = next((e for e in ESCALA_SOL if e > n), n + 2)
            salida += [(nota, 0.5), (mido_nombre(arriba), 0.5), (nota, 1)]
        else:
            salida.append((nota, dur))
    return salida


def mido_nombre(n):
    nombres = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B']
    return nombres[n % 12] + str(n // 12 - 1)


def acompanamiento_44(p, compas, acordes, guitarra=True, bajo=True, pandero=0, vel_g=64):
    for i, a in enumerate(acordes):
        t = p.tick_compas(compas + i)
        if bajo:
            p.nota(3, t, BAJO[a], TPB * 0.95, 92)
            p.nota(3, t + 2 * TPB, QUINTA[a], TPB * 0.95, 84)
            if i == len(acordes) - 1 or (i % 4 == 3):
                # paso hacia el siguiente acorde en la ultima corchea
                p.nota(3, t + 3 * TPB + OCT, midi(QUINTA[a]) - 2, OCT, 70)
        if guitarra:
            # "chun-chacha": rasgueo abajo en 2 y 4, y un arriba suave en la corchea de despues
            for b in (1, 3):
                p.rasgueo(2, t + b * TPB, a, OCT * 0.9, vel_g)
                p.rasgueo(2, t + b * TPB + OCT, a, OCT * 0.7, vel_g - 18, abajo=False, separacion=9)
            p.rasgueo(2, t, a, OCT * 0.8, vel_g - 10, desde=2)
        if pandero:
            for b in range(4):
                p.nota(BATERIA, t + b * TPB, MARACAS, OCT, 34 + (10 if b % 2 else 0))
                p.nota(BATERIA, t + b * TPB + OCT, MARACAS, OCT, 26)
                if b % 2 == 1:
                    p.nota(BATERIA, t + b * TPB, PANDERO, TPB, 58 if pandero > 1 else 44)
            if pandero > 1:
                p.nota(BATERIA, t, TOM_GRAVE, TPB, 52)
                p.nota(BATERIA, t + 2 * TPB, TOM_GRAVE, TPB, 40)


def menu(salida):
    p = Pieza(bpm=104, compas=4, semilla=7)
    p.instrumento(0, ACORDEON, vol=96, pan=58, reverb=52, chorus=20)
    p.instrumento(1, ACORDEON, vol=70, pan=70, reverb=52, chorus=20)
    p.instrumento(2, GUITARRA, vol=92, pan=40, reverb=45)
    p.instrumento(3, CONTRABAJO, vol=104, pan=64, reverb=30)
    p.instrumento(4, VIOLIN, vol=72, pan=88, reverb=70)
    p.instrumento(BATERIA, 0, vol=80, pan=76, reverb=40)
    c = 0

    # Intro: guitarra y bajo, el acordeon solo marca la entrada.
    acompanamiento_44(p, c, ['G', 'C', 'D', 'G'], pandero=0)
    p.melodia(0, c + 3, [('-', 4), ('D4', 1), ('G4', 1), ('A4', 1), ('B4', 1)] , vel=80)
    c += 4

    # A: acordeon solo
    acompanamiento_44(p, c, MENU_ACORDES_A, pandero=1)
    for i, f in enumerate(MENU_A + [MENU_A_FIN1]):
        p.melodia(0, c + i, f, vel=94)
    c += 8

    # A': con la segunda voz en terceras
    acompanamiento_44(p, c, MENU_ACORDES_A, pandero=1)
    for i, f in enumerate(MENU_A + [MENU_A_FIN2]):
        p.melodia(0, c + i, f, vel=94)
        melodia_midi(p, 1, c + i, con_terceras(f, ESCALA_SOL), 78)
    c += 8

    # B: el violin canta notas largas por encima
    acompanamiento_44(p, c, MENU_ACORDES_B, pandero=1, vel_g=60)
    largas = ['B5', 'G5', 'G5', 'F#5', 'B5', 'C6', 'A5', 'F#5']
    for i, f in enumerate(MENU_B):
        p.melodia(0, c + i, f, vel=92)
        p.nota(4, p.tick_compas(c + i), largas[i], 4 * TPB, 62, legato=0.98)
    c += 8

    # A'': todo, con adornos y el pandero fuerte
    acompanamiento_44(p, c, MENU_ACORDES_A, pandero=2, vel_g=70)
    for i, f in enumerate(MENU_A + [MENU_A_FIN1]):
        g = adornar(f) if i in (0, 2, 4, 6) else f
        p.melodia(0, c + i, g, vel=98)
        melodia_midi(p, 1, c + i, con_terceras(f, ESCALA_SOL), 80)
    for i in range(8):
        p.nota(4, p.tick_compas(c + i), largas[i % 4] if i < 7 else 'G5', 4 * TPB, 54, legato=0.98)
    c += 8

    # Coda corta que vuelve a la intro (el bucle empieza otra vez en el compas 0).
    acompanamiento_44(p, c, ['C', 'D'], pandero=1)
    p.melodia(0, c, [('E5', 2), ('D5', 2), ('C5', 2), ('B4', 2)], vel=86)
    p.melodia(0, c + 1, [('A4', 2), ('B4', 1), ('C5', 1), ('D5', 2), ('F#4', 2)], vel=84)
    c += 2
    return p.guardar(os.path.join(salida, 'menu.mid'), c, cola_seg=4)


# ------------------------------------------------------------------ MESA: "Envido" (Re mayor, 3/4, tranquilo)
# Debajo de la partida: no tiene que molestar ni tapar los sonidos. Guitarra arpegiada, acordeon de colchon
# muy bajito, y la melodia pasa del clarinete al acordeon y luego al violin.

MESA_ACORDES = ['D', 'Bm', 'G', 'A', 'D', 'F#m', 'G', 'A', 'Bm', 'G', 'D', 'A', 'G', 'A7', 'D', 'D']
MESA_MELODIA = [
    [('A4', 2), ('D5', 2), ('F#5', 2)],
    [('F#5', 3), ('E5', 1), ('D5', 2)],
    [('B4', 4), ('D5', 2)],
    [('E5', 3), ('D5', 1), ('C#5', 2)],
    [('D5', 2), ('F#5', 2), ('A5', 2)],
    [('A5', 3), ('G5', 1), ('F#5', 2)],
    [('G5', 2), ('E5', 2), ('B4', 2)],
    [('C#5', 6)],
    [('B4', 2), ('D5', 2), ('F#5', 2)],
    [('G5', 3), ('F#5', 1), ('E5', 2)],
    [('F#5', 2), ('D5', 2), ('A4', 2)],
    [('E5', 4), ('C#5', 2)],
    [('D5', 2), ('E5', 2), ('G5', 2)],
    [('F#5', 3), ('E5', 1), ('C#5', 2)],
    [('D5', 6)],
    [('-', 6)],
]
ARPEGIO = [0, 2, 3, 4, 3, 2]   # indices dentro de ACORDES: bajo, y luego sube y baja


def mesa(salida):
    p = Pieza(bpm=84, compas=3, semilla=11)
    p.instrumento(0, CLARINETE, vol=82, pan=52, reverb=68)
    p.instrumento(1, ACORDEON, vol=52, pan=76, reverb=70, chorus=30)
    p.instrumento(2, GUITARRA, vol=96, pan=58, reverb=55)
    p.instrumento(3, CONTRABAJO, vol=88, pan=64, reverb=35)
    p.instrumento(4, VIOLIN, vol=70, pan=84, reverb=75)
    p.instrumento(5, ACORDEON, vol=78, pan=46, reverb=60, chorus=20)
    p.instrumento(BATERIA, 0, vol=50, pan=80, reverb=50)
    vueltas = 3
    for v in range(vueltas):
        base = v * 16
        for i, a in enumerate(MESA_ACORDES):
            t = p.tick_compas(base + i)
            notas = ACORDES[a]
            for k, idx in enumerate(ARPEGIO):
                n = midi(notas[idx]) + (12 if idx == 0 and v == 2 else 0)
                p.nota(2, t + k * OCT, n, OCT * 2.2, 58 if k else 66, legato=1.0)
            p.nota(3, t, BAJO[a], TPB * 2.6, 70)
            # colchon de acordeon, muy bajito, solo a partir de la segunda vuelta
            if v >= 1:
                for n in ACORDES[a][2:5]:
                    p.nota(1, t, n, 3 * TPB, 40, humano=False, legato=0.99)
            # escobilla en el pandero: apenas se oye, solo marca el vals
            if v >= 1:
                p.nota(BATERIA, t + TPB, MARACAS, OCT, 24)
                p.nota(BATERIA, t + 2 * TPB, MARACAS, OCT, 22)
        canal = [0, 5, 4][v]
        for i, f in enumerate(MESA_MELODIA):
            p.melodia(canal, base + i, f, vel=[70, 74, 64][v], legato=0.97, acentos=False)
            if v == 2:
                melodia_midi(p, 5, base + i, con_terceras(f, ESCALA_RE), 52, legato=0.95)
    return p.guardar(os.path.join(salida, 'mesa.mid'), vueltas * 16, cola_seg=4)


ESCALA_RE = [midi(n) for n in ['D3', 'E3', 'F#3', 'G3', 'A3', 'B3', 'C#4', 'D4', 'E4', 'F#4', 'G4', 'A4', 'B4', 'C#5', 'D5', 'E5', 'F#5', 'G5', 'A5', 'B5']]


# ------------------------------------------------------------------ SINTONIAS CORTAS

def victoria(salida):
    p = Pieza(bpm=132, compas=4, semilla=3)
    p.instrumento(0, ACORDEON, vol=104, pan=58, reverb=60, chorus=20)
    p.instrumento(1, ACORDEON, vol=84, pan=70, reverb=60, chorus=20)
    p.instrumento(2, GUITARRA, vol=100, pan=40, reverb=55)
    p.instrumento(3, CONTRABAJO, vol=104)
    p.instrumento(4, VIOLIN, vol=80, pan=88, reverb=75)
    p.instrumento(BATERIA, 0, vol=96, pan=72, reverb=55)
    sube = [('D4', 0.5), ('G4', 0.5), ('B4', 0.5), ('D5', 0.5), ('G5', 1), ('F#5', 0.5), ('G5', 0.5)]
    p.melodia(0, 0, sube + [('A5', 1), ('B5', 3)], vel=100)
    melodia_midi(p, 1, 0, con_terceras(sube + [('A5', 1), ('B5', 3)], ESCALA_SOL), 84)
    p.melodia(0, 1, [('D6', 2), ('B5', 1), ('C6', 1), ('D6', 4)], vel=104)
    p.melodia(1, 1, [('B5', 2), ('G5', 1), ('A5', 1), ('B5', 4)], vel=86)
    for i, a in enumerate(['G', 'D', 'G']):
        t = p.tick_compas(i)
        if i < 2:
            for b in range(4):
                p.rasgueo(2, t + b * TPB, a if b < 3 or i == 1 else 'D', OCT, 74)
                p.nota(BATERIA, t + b * TPB, PANDERO, TPB, 60 + 8 * (b % 2))
            p.nota(3, t, BAJO[a], 2 * TPB, 96)
            p.nota(3, t + 2 * TPB, QUINTA[a], 2 * TPB, 90)
    # acorde final largo, con temblor de acordeon y el pandero sacudido
    t = p.tick_compas(2)
    for n in ['G4', 'B4', 'D5', 'G5']:
        p.nota(0, t, n, 6 * TPB, 98, legato=1.0)
    p.rasgueo(2, t, 'G', 6 * TPB, 86, separacion=22, desde=0)
    p.nota(3, t, 'G1', 6 * TPB, 100, legato=1.0)
    p.nota(4, t, 'G6', 6 * TPB, 66, legato=1.0)
    for k in range(10):
        p.nota(BATERIA, t + k * OCT // 2, PANDERO, OCT // 2, 70 - k * 5, humano=False)
    p.nota(BATERIA, t, PLATO, 4 * TPB, 70)
    p.nota(BATERIA, t, BOMBO, TPB, 90)
    return p.guardar(os.path.join(salida, 'victoria.mid'), 2, cola_seg=3.2)


def derrota(salida):
    p = Pieza(bpm=92, compas=4, semilla=5)
    p.instrumento(0, ACORDEON, vol=96, pan=58, reverb=70, chorus=20)
    p.instrumento(2, GUITARRA, vol=92, pan=40, reverb=60)
    p.instrumento(3, CONTRABAJO, vol=100)
    p.instrumento(5, PIZZICATO, vol=84, pan=80, reverb=60)
    # baja con un poco de guasa (no es un drama: es la taberna)
    frase = [('B4', 1), ('A4', 1), ('G4', 1), ('F#4', 1), ('E4', 2), ('-', 1), ('G4', 0.5), ('F#4', 0.5)]
    p.melodia(0, 0, frase, vel=88)
    p.melodia(0, 1, [('E4', 2), ('D#4', 2), ('E4', 4)], vel=84, legato=0.98)
    for i, a in enumerate(['Em', 'B7']):
        t = p.tick_compas(0) + i * 2 * TPB
        p.rasgueo(2, t, a, 2 * TPB, 62, separacion=30, desde=0)
        p.nota(3, t, BAJO[a], 2 * TPB, 88)
    t = p.tick_compas(1)
    p.rasgueo(2, t, 'Am', 2 * TPB, 58, separacion=34, desde=0)
    p.nota(3, t, 'A1', 2 * TPB, 84)
    p.rasgueo(2, t + 2 * TPB, 'Em', 4 * TPB, 56, separacion=40, desde=0)
    p.nota(3, t + 2 * TPB, 'E1', 4 * TPB, 86, legato=1.0)
    for k, n in enumerate(['E5', 'B4', 'G4', 'E4']):
        p.nota(5, t + 2 * TPB + k * OCT, n, OCT, 70 - k * 6)
    return p.guardar(os.path.join(salida, 'derrota.mid'), 2, cola_seg=2.6)


def ordago(salida):
    p = Pieza(bpm=120, compas=4, semilla=9)
    p.instrumento(0, CUERDAS_TREMOLO, vol=100, reverb=70)
    p.instrumento(1, TROMPAS, vol=96, pan=50, reverb=70)
    p.instrumento(3, CONTRABAJO, vol=110)
    p.instrumento(6, TIMBAL, vol=118, reverb=60)
    p.instrumento(BATERIA, 0, vol=110, reverb=70)
    # redoble de timbal que crece, cuerdas en tremolo que suben de media en media...
    for k in range(16):
        p.nota(6, k * TPB // 4, 'D2', TPB // 4, 40 + k * 5, humano=False)
    p.cc(0, 0, 11, 40)
    for k in range(8):
        p.cc(0, k * TPB // 2, 11, 40 + k * 11)
    for n in ['D3', 'A3', 'D4']:
        p.nota(0, 0, n, 2 * TPB, 90, humano=False, legato=1.0)
    for n in ['D#3', 'A#3', 'D#4']:
        p.nota(0, 2 * TPB, n, 2 * TPB, 100, humano=False, legato=1.0)
    # ... y golpe en seco: todo a la vez, en re menor
    t = 4 * TPB
    p.cc(0, t, 11, 127)
    for n in ['D3', 'A3', 'D4', 'F4', 'A4']:
        p.nota(0, t, n, 3 * TPB, 118, humano=False)
    for n in ['D3', 'F3', 'A3', 'D4']:
        p.nota(1, t, n, 3 * TPB, 112, humano=False)
    p.nota(3, t, 'D1', 3 * TPB, 120, humano=False)
    p.nota(6, t, 'D2', 2 * TPB, 127, humano=False)
    p.nota(6, t, 'A1', 2 * TPB, 110, humano=False)
    p.nota(BATERIA, t, BOMBO, TPB, 127, humano=False)
    p.nota(BATERIA, t, PLATO, 4 * TPB, 100, humano=False)
    p.nota(BATERIA, t, TOM_GRAVE, TPB, 120, humano=False)
    return p.guardar(os.path.join(salida, 'ordago.mid'), 1, cola_seg=2.8)


def turno(salida):
    # "Toc, toc": te toca. Dos golpes de bloque de madera y un punteo de guitarra muy suave.
    p = Pieza(bpm=120, compas=4, semilla=2)
    p.instrumento(2, GUITARRA, vol=90, reverb=55)
    p.instrumento(BATERIA, 0, vol=100, reverb=35)
    p.nota(BATERIA, 0, BLOQUE_GRAVE, OCT, 96, humano=False)
    p.nota(BATERIA, OCT // 2 + OCT // 4, BLOQUE_AGUDO, OCT, 90, humano=False)
    p.nota(2, OCT // 2 + OCT // 4, 'D5', TPB * 2, 54, humano=False)
    p.nota(2, OCT // 2 + OCT // 4 + p.ms(25), 'G5', TPB * 2, 50, humano=False)
    return p.guardar(os.path.join(salida, 'turno.mid'), 0, cola_seg=1.1)


def reloj(salida):
    # Tic de los ultimos segundos: claves secas, sin reverberacion (se repite cada segundo).
    p = Pieza(bpm=120, compas=4, semilla=4)
    p.instrumento(BATERIA, 0, vol=100, reverb=8)
    p.nota(BATERIA, 0, CLAVES, OCT, 80, humano=False)
    return p.guardar(os.path.join(salida, 'reloj.mid'), 0, cola_seg=0.35)


if __name__ == '__main__':
    destino = sys.argv[1]
    os.makedirs(destino, exist_ok=True)
    duraciones = {}
    for f in (menu, mesa, victoria, derrota, ordago, turno, reloj):
        duraciones[f.__name__] = f(destino)
        print(f.__name__, round(duraciones[f.__name__], 3))
    with open(os.path.join(destino, 'duraciones.json'), 'w') as j:
        json.dump(duraciones, j)   # postproceso.py corta los bucles justo aqui
