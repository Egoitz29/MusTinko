"""Pruebas del formato genérico y del adaptador del mus:  python pruebas.py"""
import copy
import json
import tempfile
import unittest
from collections import Counter
from pathlib import Path

import adaptador_mus as mus
import formato

# Otro juego distinto, para comprobar que el formato no depende del mus.
POKER = {"v": 1, "juego": "poker", "partida": "p1", "turno": 0, "jugador": "ana", "situacion": "river",
         "estado": {"bote": 12.5, "pareja": True, "palo": "picas", "rival": None, "historial": ["rival:sube"]},
         "legales": ["ir", "no_ir"], "accion": "ir"}

# J3 responde en grande a un envite de 5 de J2. Copiada de una partida real entre bots.
LINEA = {"partida": 5000, "mano": 2, "jugador": 3, "bot": "Prudente", "pareja": 1, "fase": "Grande", "posicion": 1,
         "musCorrido": False, "rondaMus": 1, "cartas": [23, 20, 36, 34], "rangos": [1, 2, 3, 5], "pares": "SinPares",
         "puntosJuego": 17, "puntosPropios": 0, "puntosRivales": 19, "estadoEnvite": "PendienteRespuesta",
         "tantosApostados": 5, "envidaPropia": 0, "descartesJugadores": [0, 1, 2, 3], "senalesRecibidas": [],
         "historial": ["J2 NO HAY MUS", "J2 ENVIDO 5"],
         "legales": ["Quiero:0", "NoQuiero:0", "Reenvidar:2", "Ordago:0"],
         "accionTipo": "NoQuiero", "accionValor": 0, "limite": 40}


def online(**cambios):
    return {**LINEA, "tipo": "decision", "bot": "HUMANO_3", "idJugador": "j0123456789ab", **cambios}


class Formato(unittest.TestCase):
    def test_vale_para_otro_juego(self):
        with tempfile.TemporaryDirectory() as carpeta:
            for nombre in ("a.jsonl", "a.jsonl.gz"):
                ruta = Path(carpeta) / nombre
                self.assertEqual(formato.escribir(ruta, [POKER]), 1)
                self.assertEqual(list(formato.leer(ruta)), [POKER])

    def test_rechaza_lo_que_no_cumple(self):
        for cambio in ({"accion": "subir"}, {"legales": ["ir"]}, {"legales": ["ir", "ir"]}, {"v": 2}, {"turno": -1},
                       {"estado": {}}, {"estado": {"x": [1, 2]}}, {"jugador": ""}, {"resultado": 1}):
            with self.subTest(cambio), self.assertRaises(formato.FormatoInvalido):
                formato.validar({**copy.deepcopy(POKER), **cambio})

    def test_si_falla_no_deja_el_archivo_a_medias(self):
        with tempfile.TemporaryDirectory() as carpeta:
            ruta = Path(carpeta) / "a.jsonl"
            with self.assertRaises(formato.FormatoInvalido):
                formato.escribir(ruta, [POKER, {}])
            self.assertFalse(ruta.exists())


class Adaptador(unittest.TestCase):
    def convertir(self, *lineas):
        with tempfile.TemporaryDirectory() as carpeta:
            ruta = Path(carpeta) / "r.jsonl"
            ruta.write_text("\n".join(x if isinstance(x, str) else json.dumps(x) for x in lineas), encoding="utf-8")
            saltadas = Counter()
            return list(mus.convertir_archivos([ruta], saltadas)), saltadas

    def test_linea_de_bot(self):
        d = mus.convertir(LINEA, 0)
        self.assertEqual((d["jugador"], d["partida"], d["situacion"], d["accion"]),
                         ("bot:Prudente", "bots-5000", "grande:responder", "no_quiero"))
        self.assertEqual(d["estado"]["historial"], ["rival_anterior:mus:no_hay_mus", "rival_anterior:grande:envidar_3a5"])
        self.assertEqual([d["estado"]["descartes_" + q] for q in mus.QUIEN], [3, 0, 1, 2])

    def test_envites_por_tramos_hasta_el_limite(self):
        self.assertEqual(mus.acciones_legales(LINEA),
                         ["quiero", "no_quiero", "subir_2", "subir_3a5", "subir_6a10", "subir_11mas", "ordago"])
        self.assertEqual(mus.acciones_legales({**LINEA, "tantosApostados": 34}),
                         ["quiero", "no_quiero", "subir_2", "subir_3a5", "ordago"])
        self.assertEqual([mus.tramo(n) for n in (2, 3, 5, 6, 10, 11, 39)],
                         ["2", "3a5", "3a5", "6a10", "6a10", "11mas", "11mas"])

    def test_historial_por_lances(self):
        self.assertEqual(
            mus.historial(["J0 MUS", "J0 DESCARTA 2", "J0 PASO", "Grande cerrado", "J1 ORDAGO", "Chica cerrado",
                           "J2 PARES SI", "J3 ENVIDO 11 MAS", "Pares cerrado", "J0 JUEGO NO", "J0 PASO"], 0),
            ["yo:mus:mus", "yo:descarte:2", "yo:grande:pasar", "rival_siguiente:chica:ordago", "companero:pares:tiene",
             "rival_anterior:pares:subir_11mas", "yo:juego:no_tiene", "yo:juego:pasar"])

    def test_online_solo_personas_con_id(self):
        sin_id = online()
        del sin_id["idJugador"]
        decisiones, saltadas = self.convertir(online(), sin_id, {"tipo": "finPartida", "partida": 5000}, '{"tipo":"dec')
        self.assertEqual([d["jugador"] for d in decisiones], ["j0123456789ab"])
        self.assertEqual(saltadas, {"online sin id de jugador": 1, "fin de partida": 1, "línea cortada": 1})

    def test_repetidas_descartes_y_jugadas_forzadas(self):
        decisiones, saltadas = self.convertir(LINEA, LINEA, {**LINEA, "fase": "Descarte"},
                                              {**LINEA, "fase": "Mus", "legales": ["NoHayMus:0"]}, {**LINEA, "mano": 3})
        self.assertEqual([d["turno"] for d in decisiones], [0, 1])
        self.assertEqual(sum(saltadas.values()), 3)

    def test_registro_antiguo(self):
        antigua = {k: v for k, v in LINEA.items() if k not in ("limite", "legales")}
        self.assertEqual(self.convertir(antigua), ([], {"registro antiguo (sin límite de tantos)": 1}))


if __name__ == "__main__":
    unittest.main()
