# Revisión del TFG frente a MusTinko

TFG: *Desarrollo de un sistema de inteligencia artificial para el aprendizaje y reproducción de estilos de juego*.
Este documento compara el anteproyecto con lo que ya hay en el repositorio y dice qué falta. El trabajo del TFG se hace en una rama aparte, no en `main`.

## 1. Valoración del anteproyecto

**Lo que está bien**
- La pregunta de investigación se puede medir: comparar el modelo individual con el general y con un bot sencillo.
- Ya prevé las trampas típicas: el porcentaje de aciertos que engaña (el 80 % de pasar), separar train y test por partidas enteras, el desfase de Ross et al. y no presentar los faroles como intenciones.
- Separa bien las reglas (acciones legales) de la parte que predice.
- Las referencias son buenas. Maia (2020 y 2022) es justo el modelo a seguir.

**Lo que conviene concretar en la memoria**
- **Cuántos datos hacen falta.** Es el riesgo principal. Hay que poner una cifra objetivo, por ejemplo unas 2.000–5.000 decisiones por jugador, y lo mínimo que se acepta.
- **Qué es el "modelo general".** Puede estar entrenado con humanos (varios jugadores) o con bots. Lo honesto: un general con todos los humanos menos el estudiado, y otro con bots como prior.
- **Métricas concretas.** Hay que nombrarlas ya:
  - top-1 accuracy y log-loss / NLL sobre las acciones legales;
  - divergencia (KL o Jensen-Shannon) entre las distribuciones de acción de cada situación;
  - frecuencias de envite, órdago y "no quiero", y cuánto se apuesta;
  - matriz "modelo de A prediciendo a B" (es la prueba individual frente a general de Maia 2022).
- **Situaciones.** Hay que definir los "buckets" (fase × fuerza de mano × marcador) donde se comparan las tendencias.
- **Fase 5 (integración).** En este repo ya está casi hecha, porque el juego existe. Conviene decirlo: es una ventaja, no un riesgo.

## 2. Lo que ya existe en el repo y le sirve al TFG

| Necesidad del TFG | Ya existe | Dónde |
|---|---|---|
| Entorno por turnos con información oculta y apuestas | Motor de mus completo, sin Unity | `Assets/Scripts/Nucleo/PartidaMus.cs` |
| Reglas separadas de quien decide | `IBotMus.Decidir(obs, legales, azar)`; el motor valida | `Nucleo/BotsMus.cs` |
| Solo la información que ve el jugador | `ObservacionMus` (`partida.Observar(puesto)`) | `Nucleo/TiposMus.cs` |
| Representación compacta del estado | `EstadoAprendidoMus` + `CaracteristicasMus` (64 + 22) | `Nucleo/BotAprendidoMus.cs` |
| Registro de decisiones | `RegistroExperienciasMus` (JSONL: estado, legales, acción) | `Nucleo/SimuladorMus.cs` |
| Registro de partidas humanas | La mesa online guarda `decisiones_online.jsonl` en el anfitrión | `Online/PartidaOnlineMus.cs` |
| Bots de referencia | Aleatorio, reglas, Probabilista, Agresivo, Prudente… | `Nucleo/BotsMus.cs`, `BotProbabilistaMus.cs` |
| Red neuronal y entrenamiento en C# | `RedMus` + `AprendizajeMus` | `Herramientas/SimuladorMus` |
| Simulación masiva | `dotnet run -- basedatos N` | `Entrenamiento/LEEME.md` |

## 3. Problemas para el TFG (lo que hay que cambiar)

1. **El bot aprendido intenta ganar, no imitar.**
   `AprendizajeMus` entrena una *red de valor*: predice cuánto cambian las opciones de ganar y elige la mejor jugada. El TFG necesita una *política*: la probabilidad de cada jugada legal en ese estado, entrenada con entropía cruzada sobre lo que hizo la persona (behavioural cloning). La red y los datos se aprovechan, pero el objetivo y la salida son otros.
2. **No se sabe qué persona tomó cada decisión.**
   Las decisiones humanas se guardan como `"HUMANO_" + puesto`. El puesto cambia de una partida a otra, así que no se puede juntar todo lo que ha hecho una misma persona. Hace falta un id de jugador anónimo y estable (por ejemplo un hash del `PlayerId` de Unity Authentication con una sal) y un registro de consentimiento.
3. **Solo se guarda en el anfitrión.**
   Los datos se quedan en `persistentDataPath` del que abre la mesa. Para recoger partidas de varias personas hay que juntar los archivos: subirlos o exportarlos a mano.
4. **El formato depende del mus.**
   El anteproyecto promete una herramienta que no dependa del juego. Hoy el registro tiene campos propios del mus (`pares`, `puntosJuego`, `senalesRecibidas`…). Propuesta: un esquema genérico con `juego`, `partida`, `jugador`, `estado` (vector o diccionario), `legales[]`, `accion` y `contexto`. El mus sería solo un adaptador que lo rellena.
5. **El estado pierde información de estilo.**
   (Resuelto en el formato genérico, que lee el campo `historial` del registro.) `EstadoAprendidoMus` no lleva el historial de apuestas de la mano (quién envidó qué en grande y chica), ni los descartes de los rivales, ni las señas en bruto. Para imitar, eso importa: un jugador que "contesta siempre a un envite de grande" solo se ve con el historial.
6. **Las señas.**
   Las señas humanas (`ElegirSenales`) no pasan por el registro de decisiones. Hay que decidir si entran en el estudio. Lo recomendable es dejarlas fuera del alcance y decirlo en la memoria.
7. **No hay división train/test por partida ni métricas de imitación.** Todo eso está por hacer.
8. **El descarte.** `Descartar` tiene un valor (la máscara de cartas): son 15 acciones posibles. O se modela como 15 clases o se deja fuera y solo se estudian los lances de apuesta. Recomendable: centrarse en mus/no mus y en las apuestas, que es lo que dice el anteproyecto.

## 4. Plan propuesto para la rama del TFG

Lo que está en negrita es lo mínimo para tener resultados.

1. **Registro preparado para el TFG**
   - ✅ **Id de jugador anónimo y estable en cada decisión humana**, y aviso de consentimiento la primera vez. Hecho: ver `Docs/TFG_DATOS.md`.
   - ✅ **Esquema genérico** con un adaptador para el mus, que incluye el historial de apuestas de la mano. Hecho: ver `Docs/TFG_FORMATO.md`.
   - Exportar o subir `decisiones_online.jsonl` para juntar los datos de varias personas.
2. ✅ **Herramienta de imitación** (`Herramientas/ImitacionMus`, en Python con PyTorch). Hecha y probada con bots: ver `Docs/TFG_IMITACION.md`. Falta comparar a las personas con los bots Probabilista y de reglas.
   - Cargar el JSONL y **dividir train/test por partida**.
   - **Referencias:** acción más frecuente (global y por fase), bot Probabilista y bot de reglas, para ver cuánto "se parecen" a cada persona.
   - **Política BC**: una red que puntúa (estado, acción) → softmax sobre las acciones legales, con entropía cruzada.
   - **Modelo general** con varios jugadores y **modelo individual**: desde cero y con ajuste fino desde el general, como Maia 2022.
3. **Evaluación**
   - **Accuracy, NLL, Jensen-Shannon por situación**, frecuencias de envite y órdago, y matriz jugador × modelo.
   - ✅ Evaluar también jugando para ver el desfase de Ross et al. Hecho con bots en el simulador.
4. **Integración**
   - ✅ `BotImitadorMus : IBotMus`, que juega con la red de un jugador. Hecho y medido en el simulador: ver `Docs/TFG_IMITACION.md`. Falta cargarlo en la mesa. Elegirlo en la mesa sería la demo del TFG ("juega como Egoitz").

## 5. Primer paso recomendado

Empezar por el punto 1 (id de jugador y esquema), porque **cada partida humana que se juegue sin ello se pierde para el TFG**. Mientras se juntan datos se puede montar la herramienta del punto 2 con bots de distintos estilos (Agresivo, Prudente…) como "jugadores falsos". Así se comprueba que el sistema distingue estilos antes de tener humanos, que es justo lo que el anteproyecto llama "simulaciones para probar que el sistema funciona".
