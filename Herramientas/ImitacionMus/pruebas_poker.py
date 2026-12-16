"""Pruebas del adaptador de póker:  python pruebas_poker.py"""
import unittest
from collections import Counter

import adaptador_poker as ap
import formato

# Mano con el formato de la base (los nombres son inventados).
MANO = """[1]
variant = 'NT'
antes = [0, 0, 0, 0]
blinds_or_straddles = [2, 4, 0, 0]
min_bet = 4
starting_stacks = [394, 428.10, 374, 315.60]
actions = ['d dh p1 ????', 'd dh p2 ????', 'd dh p3 ????', 'd dh p4 ????', 'p3 f', 'p4 cbr 8', 'p1 f', 'p2 cc', 'd db 4d9cAs', 'p2 cc', 'p4 cbr 4', 'p2 cc', 'd db Qh', 'p2 cc', 'p4 cbr 4', 'p2 cc', 'd db 7h', 'p2 cc', 'p4 cc', 'p4 sm AhJd', 'p2 sm 9h5h']
venue = 'Sala Uno'
day = 24
hand = 'H1'
table = 'mesa'
players = ['ana', 'blas', 'cleo', 'dani']
finishing_stacks = [392, 412.1, 374, 331.9]
winnings = [0, 0, 0, 32.30]
"""


def convertir(texto):
    saltadas = Counter()
    mano, = ap.manos(texto)
    return ap.decisiones_de(mano, "sala", saltadas), saltadas


class Poker(unittest.TestCase):
    def test_mano_completa(self):
        ds, saltadas = convertir(MANO)
        self.assertEqual([(j, d["situacion"], d["accion"]) for j, d in ds], [
            ("cleo", "preflop:sin_subir", "no_ir"), ("dani", "preflop:sin_subir", "subir_x2"),
            ("ana", "preflop:ante_subida", "no_ir"), ("blas", "preflop:ante_subida", "igualar"),
            ("blas", "flop:abrir", "pasar"), ("dani", "flop:abrir", "apostar_poca"), ("blas", "flop:responder", "igualar"),
            ("blas", "turn:abrir", "pasar"), ("dani", "turn:abrir", "apostar_poca"), ("blas", "turn:responder", "igualar"),
            ("blas", "river:abrir", "pasar"), ("dani", "river:abrir", "pasar")])
        self.assertFalse(saltadas)
        for t, (j, d) in enumerate(ds):
            formato.validar({**d, "jugador": j, "turno": t})

    def test_estado(self):
        ds, _ = convertir(MANO)
        e = ds[6][1]["estado"]   # blas ante la apuesta del flop: bote 18 + 4, paga 4
        self.assertEqual((e["bote_ciegas"], e["a_pagar_ciegas"], e["precio"]), (5.5, 1.0, round(4 / 26, 3)))
        self.assertEqual((e["posicion"], e["vivos"], e["agresor"], e["mesa_alta"]), ("ciega_grande", 2, "rival", 14))
        self.assertEqual(e["historial"], ["rival:preflop:subir_x2", "yo:preflop:igualar", "yo:flop:pasar", "rival:flop:apostar_poca"])

    def test_no_se_cuelan_las_cartas_ni_el_final(self):
        otra = MANO.replace("AhJd", "2c2d").replace("9h5h", "KcKd").replace("????", "AcAd")
        self.assertEqual(convertir(MANO)[0], convertir(otra)[0])
        # Cambiar lo que pasa después no cambia lo que se sabía antes.
        corta = MANO.replace(", 'p4 cbr 4', 'p2 cc', 'd db 7h', 'p2 cc', 'p4 cc', 'p4 sm AhJd', 'p2 sm 9h5h']", ", 'p4 cbr 20', 'p2 f']")
        corta = corta.replace("412.1, 374, 331.9", "416.1, 374, 329.6").replace("32.30", "26")
        self.assertEqual([d for _, d in convertir(corta)[0][:8]], [d for _, d in convertir(MANO)[0][:8]])

    def test_dinero_que_no_cuadra(self):
        with self.assertRaises(ap.ManoRara):
            convertir(MANO.replace("331.9", "350"))

    def test_sin_ganador_apuntado(self):
        """En PokerStars muchas manos no dicen quién ganó. Valen, si las apuestas quedan cerradas."""
        sin = MANO.replace("finishing_stacks = [392, 412.1, 374, 331.9]\n", "").replace("32.30", "0")
        self.assertEqual(convertir(sin)[0], convertir(MANO)[0])
        with self.assertRaises(ap.ManoRara):
            convertir(sin.replace("'p1 f', 'p2 cc', 'd db 4", "'p1 f', 'd db 4"))

    def test_con_todo(self):
        texto = MANO.split("actions")[0] + """actions = ['p3 f', 'p4 cbr 315.6', 'p1 f', 'p2 cc', 'd db 4d9cAs', 'd db Qh', 'd db 7h']
day = 24
table = 'mesa'
players = ['ana', 'blas', 'cleo', 'dani']
finishing_stacks = [392, 112.5, 374, 631]
winnings = [0, 0, 0, 631]
"""
        ds, _ = convertir(texto)
        self.assertEqual([d["accion"] for _, d in ds], ["no_ir", "subir_todo", "no_ir", "igualar"])
        self.assertEqual(ds[-1][1]["legales"], ["no_ir", "igualar"])   # nadie más puede poner fichas


if __name__ == "__main__":
    unittest.main()
