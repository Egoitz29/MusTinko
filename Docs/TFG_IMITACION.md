# Imitación de estilos: método y primeros resultados

Cómo aprende la herramienta del TFG a jugar como una persona, cómo se mide y qué ha salido en la primera prueba, hecha con bots.
Los datos de entrada están explicados en `Docs/TFG_FORMATO.md`. El código está en `Herramientas/ImitacionMus`.

## Cómo se usa

Solo la primera vez:

```
cd Herramientas/ImitacionMus
python -m venv .venv
.venv/Scripts/python -m pip install -r requirements.txt
```

Para lanzar el experimento (unos 2 minutos con 228.000 decisiones, sin tarjeta gráfica):

```
.venv/Scripts/python imitar.py ../../Entrenamiento/Imitacion/resultados ../../Entrenamiento/Imitacion/personas.jsonl.gz
.venv/Scripts/python pruebas_imitacion.py
```

Escribe `informe.md`, con las tablas, y `resultados.json`, con todo, también el reparto de acciones en cada situación.
Opciones: `--decisiones` (cuántas por persona se prueban), `--semilla`, `--maximo-general`, `--minimo-prueba` y `--tendencias`.

## Método

**División.** Cada partida entera va a entrenamiento (80 %) o a prueba (20 %), según su id y la semilla. Ningún modelo ve las
partidas de prueba. De las de entrenamiento, una quinta parte se usa para validar, es decir, para saber cuándo parar.

**Modelos que se comparan**

| Modelo | Qué es |
|---|---|
| `azar` | Todas las acciones legales por igual |
| `frecuente` | Lo que esa persona suele hacer en cada situación, sin mirar las cartas ni el marcador |
| `general` | Red entrenada con **todos los demás jugadores**, sin la persona estudiada |
| `individual` | La misma red, desde cero y solo con los datos de esa persona |
| `ajustado` | La red general, afinada con los datos de esa persona |

La red tiene dos capas de 128 neuronas y termina en un softmax sobre las acciones legales. Se entrena con entropía cruzada sobre
lo que hizo la persona (*behavioural cloning*). Al general cada jugador aporta como mucho 10.000 decisiones, para que no mande el que más juega.

**Cuántos datos hacen falta.** Se repite todo con 500, 1.000, 2.000, 5.000 y todas las decisiones de cada persona.
La cifra incluye las de validar, así que es el total de decisiones que hay que pedirle a alguien, sin contar las de prueba.

**Medidas**
- **NLL:** cuánto se sorprende el modelo con lo que hizo la persona. Cuanto más baja, mejor. Es la medida principal.
- **Aciertos:** cuántas veces la acción más probable es la que hizo.
- **Jensen-Shannon por situación:** cuánto se parecen los repartos de acciones de la persona y del modelo. 0 es igual.
  Mide las frecuencias, no si acierta el momento: `frecuente` ya sale muy bien aquí, así que nunca se debe dar sola.
- **Tendencias:** cada cuánto envida, sube, echa un órdago o no quiere, cuando puede hacerlo.
- **Modelo de A prediciendo a B:** si el modelo de cada persona es el que mejor la predice a ella, ha aprendido su estilo.
- **Intervalos del 95 %:** remuestreando partidas enteras, porque las decisiones de una misma partida no son independientes.

## Primera prueba: bots como jugadores falsos

3.000 partidas entre los 8 tipos de bot del simulador (228.004 decisiones). Sirve para comprobar que el sistema distingue estilos,
**no dice cómo saldrá con personas**. Semilla 1, NLL:

| Jugador | frecuente (todas) | general | individual (500) | ajustado (500) | individual (2.000) | ajustado (2.000) | individual (todas) | ajustado (todas) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Agresivo | 0,748 | 0,554 | 0,681 | 0,399 | 0,497 | 0,301 | 0,252 | 0,212 |
| Aleatorio | 1,081 | 3,456 | 1,106 | 1,432 | 1,085 | 1,163 | 1,082 | 1,115 |
| Aprendido | 1,074 | 1,623 | 1,085 | 1,075 | 0,891 | 0,844 | 0,569 | 0,563 |
| Entrenado | 0,667 | 0,429 | 0,665 | 0,331 | 0,524 | 0,305 | 0,246 | 0,210 |
| Equilibrado | 0,665 | 0,367 | 0,640 | 0,266 | 0,470 | 0,219 | 0,218 | 0,151 |
| Probabilista | 0,891 | 1,108 | 0,890 | 0,648 | 0,631 | 0,488 | 0,266 | 0,261 |
| Prudente | 0,387 | 0,638 | 0,396 | 0,253 | 0,269 | 0,147 | 0,145 | 0,083 |
| SinSenales | 0,646 | 0,404 | 0,623 | 0,287 | 0,377 | 0,235 | 0,181 | 0,150 |

"Todas" son unas 4.000 decisiones del Aleatorio y entre 13.000 y 50.000 de los demás.

**Qué se ve**
1. **El modelo ajustado predice mejor que el general en los 8 casos**, incluso con 500 decisiones. Ningún intervalo del 95 % llega a cero.
2. **Con pocos datos, partir del general ayuda mucho.** Con 500 decisiones, el individual desde cero es peor que el general en
   Agresivo, Entrenado, Equilibrado y SinSenales. Ajustado, les gana a los dos.
3. **Si alguien juega muy distinto a los demás, partir del general no ayuda.** En el Aleatorio es mejor empezar de cero, y en el
   Aprendido con 500 decisiones la diferencia es pequeña y cambia de signo con la otra semilla.
4. **El modelo de cada uno es el que mejor lo predice: 8 de 8.**
5. **Reproduce las tendencias.** El Prudente envida el 8,0 % de las veces que puede; el general diría el 39,8 % y el ajustado, el 8,2 %.

**Comprobaciones**
- Con la semilla 2 (otras partidas de prueba) se repiten los puntos 1, 2 y 4.
- El Aleatorio elige por igual entre las jugadas que le da el motor, así que su NLL mínima se puede calcular: 1,080.
  Ningún modelo baja de ahí (el mejor se queda en 1,081). Si bajara, habría una fuga de datos.

## Límites

- **Los bots son mucho más regulares que las personas**, que cambian de humor, aprenden y se equivocan. Con personas habrá que esperar
  NLL más altas y diferencias más pequeñas. Las cifras de "cuántos datos hacen falta" son orientativas hasta repetirlo con ellas.
- El general de esta prueba se entrena con bots. Con personas hay que decidir si se entrena solo con las demás personas o también con bots.
- En la tabla de "A prediciendo a B", el modelo de A parte de un general que incluye a B. Eso favorece a los demás, no al suyo.
- Falta comprobar qué pasa cuando el modelo juega partidas enteras y sus errores se acumulan (Ross et al.).
- El experimento todavía no guarda las redes entrenadas. Hará falta para que el modelo juegue en la mesa.
