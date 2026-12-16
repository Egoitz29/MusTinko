"""Referencias sencillas y la política que imita (behavioural cloning). Todos dan la probabilidad de cada acción legal."""
import copy

import numpy as np
import torch
from torch import nn


class Azar:
    """Todas las acciones legales igual de probables."""

    def probabilidades(self, datos):
        return datos.legales / datos.legales.sum(1, keepdims=True)


class Frecuente:
    """Lo que el jugador suele hacer en cada situación, sin mirar las cartas ni el marcador."""

    def __init__(self, datos, suavizado=1.0):
        self.general = np.full(datos.legales.shape[1], suavizado)
        np.add.at(self.general, datos.y, 1.0)
        self.general /= self.general.sum()
        self.tablas = {}
        for s in np.unique(datos.situacion):
            cuenta = self.general * suavizado * len(self.general)
            np.add.at(cuenta, datos.y[datos.situacion == s], 1.0)
            self.tablas[s] = cuenta

    def probabilidades(self, datos):
        p = np.stack([self.tablas.get(s, self.general) for s in datos.situacion]) * datos.legales
        return p / p.sum(1, keepdims=True)


class Politica:
    """Red pequeña: estado -> softmax sobre las acciones legales, con entropía cruzada sobre lo que hizo la persona."""

    def __init__(self, entradas, acciones, semilla, neuronas=128, descarte=0.1):
        torch.manual_seed(semilla)
        self.semilla = semilla
        self.red = nn.Sequential(nn.Linear(entradas, neuronas), nn.ReLU(), nn.Dropout(descarte),
                                 nn.Linear(neuronas, neuronas), nn.ReLU(), nn.Dropout(descarte),
                                 nn.Linear(neuronas, acciones))

    def _logaritmos(self, x, legales):
        return self.red(x).masked_fill(~legales, float("-inf")).log_softmax(1)

    def _nll(self, datos):
        self.red.eval()
        with torch.no_grad():
            lp = self._logaritmos(torch.from_numpy(datos.x), torch.from_numpy(datos.legales))
            return nn.functional.nll_loss(lp, torch.from_numpy(datos.y)).item()

    def entrenar(self, datos, validacion, ritmo=1e-3, epocas=60, paciencia=5, lote=256):
        """Para cuando la validación deja de mejorar y se queda con la mejor época (la 0 es 'sin entrenar')."""
        x, legales, y = (torch.from_numpy(a) for a in (datos.x, datos.legales, datos.y))
        azar = torch.Generator().manual_seed(self.semilla)
        torch.manual_seed(self.semilla)
        optimizador = torch.optim.AdamW(self.red.parameters(), lr=ritmo, weight_decay=1e-2)
        mejor, pesos, sin_mejorar = self._nll(validacion), copy.deepcopy(self.red.state_dict()), 0
        for _ in range(epocas):
            self.red.train()
            for i in torch.randperm(len(y), generator=azar).split(lote):
                optimizador.zero_grad()
                nn.functional.nll_loss(self._logaritmos(x[i], legales[i]), y[i]).backward()
                optimizador.step()
            actual = self._nll(validacion)
            if actual < mejor - 1e-4:
                mejor, pesos, sin_mejorar = actual, copy.deepcopy(self.red.state_dict()), 0
            else:
                sin_mejorar += 1
                if sin_mejorar >= paciencia:
                    break
        self.red.load_state_dict(pesos)
        return self

    def ajustar(self, datos, validacion):
        """Copia de esta política afinada con los datos de una sola persona."""
        otra = copy.deepcopy(self)
        return otra.entrenar(datos, validacion, ritmo=3e-4, lote=64)

    def probabilidades(self, datos):
        self.red.eval()
        with torch.no_grad():
            return self._logaritmos(torch.from_numpy(datos.x), torch.from_numpy(datos.legales)).exp().double().numpy()
