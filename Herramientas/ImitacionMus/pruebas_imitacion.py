"""Pruebas del entrenamiento y las métricas, con un juego inventado que no es el mus (tarda unos segundos):

    .venv/Scripts/python pruebas_imitacion.py
"""
import unittest

import numpy as np

import datos as dt
import imitar
import metricas as mt
from modelos import Azar, Frecuente, Politica


def partidas_falsas(jugador, umbral, n, azar, prefijo):
    """Juego de una carta del 0 al 9: apuesta si la carta llega a su umbral. Con carta 0 no se puede apostar."""
    for p in range(n):
        for t in range(10):
            carta = int(azar.integers(10))
            yield {"v": 1, "juego": "carta", "partida": f"{prefijo}{p}", "turno": t, "jugador": jugador,
                   "situacion": "sin_apostar" if carta == 0 else "normal",
                   "estado": {"carta": carta, "historial": ["rival:pasa"] if t % 2 else []},
                   "legales": ["pasar", "rendirse"] if carta == 0 else ["pasar", "rendirse", "apostar"],
                   "accion": "apostar" if carta and carta >= umbral else "pasar"}


class Datos(unittest.TestCase):
    def setUp(self):
        self.decisiones = list(partidas_falsas("ana", 5, 50, np.random.default_rng(0), "a"))

    def test_las_partidas_no_se_parten(self):
        partidas = dt.por_partidas(self.decisiones, np.random.default_rng(0))
        entreno, val = dt.entrenar_y_validar(dt.recortar(partidas, 200))
        a, b = {d["partida"] for d in entreno}, {d["partida"] for d in val}
        self.assertFalse(a & b)
        self.assertEqual((len(entreno) + len(val), len(a) + len(b)), (200, 20))

    def test_la_division_es_fija_y_de_la_proporcion_pedida(self):
        ids = [f"p{i}" for i in range(5000)]
        self.assertEqual([dt.en_prueba(i, 1) for i in ids], [dt.en_prueba(i, 1) for i in ids])
        self.assertAlmostEqual(np.mean([dt.en_prueba(i, 1) for i in ids]), 0.2, delta=0.02)
        self.assertNotEqual([dt.en_prueba(i, 1) for i in ids], [dt.en_prueba(i, 2) for i in ids])

    def test_lo_que_no_se_ha_visto_no_rompe_el_codificador(self):
        cod = dt.Codificador(self.decisiones)
        rara = {**self.decisiones[0], "estado": {"carta": 3, "historial": ["algo nuevo"], "otra_cosa": 7, "mas": None}}
        self.assertTrue(np.isfinite(cod.codificar([rara]).x).all())


class Modelos(unittest.TestCase):
    def test_solo_acciones_legales_y_suman_uno(self):
        ds = list(partidas_falsas("ana", 5, 20, np.random.default_rng(0), "a"))
        cod = dt.Codificador(ds)
        datos = cod.codificar(ds)
        for modelo in (Azar(), Frecuente(datos), Politica(cod.entradas, len(cod.acciones), 1)):
            p = modelo.probabilidades(datos)
            np.testing.assert_allclose(p.sum(1), 1, atol=1e-6)
            self.assertEqual(p[~datos.legales].max(), 0)


class Metricas(unittest.TestCase):
    def test_jensen_shannon(self):
        a, b = np.array([1.0, 0.0]), np.array([0.0, 1.0])
        self.assertEqual(mt.jensen_shannon(a, a), 0)
        self.assertEqual(mt.jensen_shannon(a, b), 1)

    def test_diferencia(self):
        partida = np.repeat(np.arange(40), 5)
        ruido = np.random.default_rng(0).normal(size=200)
        media, bajo, alto = mt.diferencia(ruido - 1, ruido, partida, 1)
        self.assertAlmostEqual(media, -1)
        self.assertTrue(bajo <= -0.999 and alto >= -1.001 and alto < 0)
        _, bajo, alto = mt.diferencia(ruido, np.zeros(200), partida, 1)
        self.assertTrue(bajo < 0 < alto)


class Experimento(unittest.TestCase):
    def test_distingue_a_tres_jugadores(self):
        azar = np.random.default_rng(0)
        ds = [d for nombre, umbral in (("ana", 2), ("beñat", 5), ("carla", 8))
              for d in partidas_falsas(nombre, umbral, 150, azar, nombre)]
        r = imitar.experimento(ds, [200, None], 1, 10000, 50, ["apostar", "no_existe"], avisar=lambda _: None)
        for j, v in r["jugadores"].items():
            m = v["presupuestos"][-1]["modelos"]
            self.assertLess(m["ajustado"]["nll"], m["general"]["nll"], j)
            self.assertLess(m["ajustado"]["nll"], m["frecuente"]["nll"], j)
            self.assertGreater(m["individual"]["aciertos"], 0.95, j)
            self.assertEqual(min(r["cruzada"], key=lambda k: r["cruzada"][k][j]), j)
        texto = imitar.informe(r, ["apostar", "no_existe"])
        self.assertIn("en 3 de 3", texto)
        self.assertNotIn("no_existe", texto)


if __name__ == "__main__":
    unittest.main()
