using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

public class ResultadoPartidaMus
{
    public int ParejaGanadora = -1;
    public bool PorOrdago;
    public int Manos;
    public int Puntos0;
    public int Puntos1;
    public int Decisiones;
    public int AccionesInvalidas;
    public int Senales;
    public bool Abortada;
}

public class SimuladorMus
{
    public int Limite = 40;
    public int MaxRondasMus = 4;
    public int MaxDecisiones = 20000;
    public RegistroExperienciasMus Registro;
    // Modo Mañas (null = mus normal).
    public ConfigManasMus Manas;
    // Se llaman al crear y al acabar cada partida (para sacar estadisticas, p. ej. del modo Mañas).
    public Action<PartidaMus> AlEmpezar;
    public Action<PartidaMus> AlTerminar;

    public ResultadoPartidaMus JugarPartida(IBotMus[] bots, int semilla, int idPartida = 0)
    {
        if (bots == null || bots.Length != PartidaMus.Jugadores)
            throw new ArgumentException("Se necesitan cuatro bots.");

        Random azar = new(semilla ^ 0x5bd1e995);
        PartidaMus partida = new(semilla, new ReglasPartidaMus { Limite = Limite, Manas = Manas }, MaxRondasMus);
        ResultadoPartidaMus resultado = new();
        int manoSenales = -1;

        Registro?.EmpezarPartida(idPartida);
        AlEmpezar?.Invoke(partida);
        partida.IniciarPartida();

        while (!partida.PartidaTerminada)
        {
            if (partida.Fase == FaseMus.FinMano)
            {
                Registro?.TerminarMano(partida);
                partida.SiguienteMano();
                continue;
            }

            int momentoSenales = partida.ManosJugadas * 100 + partida.RondaMus * 2 + (PartidaMus.EsLance(partida.Fase) ? 1 : 0);

            if ((partida.Fase == FaseMus.Mus || PartidaMus.EsLance(partida.Fase)) && !partida.MusCorridoPendiente && manoSenales != momentoSenales)
            {
                manoSenales = momentoSenales;

                for (int j = 0; j < PartidaMus.Jugadores; j++)
                    foreach (TipoSenalMus senal in bots[j].ElegirSenales(partida.Observar(j), azar))
                        if (partida.HacerSenal(j, senal))
                            resultado.Senales++;
            }

            int jugador = partida.JugadorActual;
            List<AccionMus> legales = partida.AccionesLegales(jugador);

            if (jugador < 0 || legales.Count == 0)
            {
                resultado.Abortada = true;
                break;
            }

            ObservacionMus obs = partida.Observar(jugador);
            AccionMus accion = bots[jugador].Decidir(obs, legales, azar);

            // EsLegal acepta tambien envites libres (Envidar 5, Reenvidar 10...).
            if (!partida.EsLegal(jugador, accion))
            {
                resultado.AccionesInvalidas++;
                accion = AccionSegura(legales);
            }

            Registro?.RegistrarDecision(obs, bots[jugador].Nombre, legales, accion, partida.ManosJugadas);

            if (!partida.Aplicar(jugador, accion))
            {
                resultado.AccionesInvalidas++;
                AccionMus segura = AccionSegura(legales);

                if (segura.Equals(accion) || !partida.Aplicar(jugador, segura))
                {
                    resultado.Abortada = true;
                    break;
                }
            }

            resultado.Decisiones++;

            if (resultado.Decisiones >= MaxDecisiones)
            {
                resultado.Abortada = true;
                break;
            }
        }

        AlTerminar?.Invoke(partida);
        resultado.ParejaGanadora = partida.ParejaGanadora;
        resultado.PorOrdago = partida.VictoriaPorOrdago;
        resultado.Manos = partida.ManosJugadas;
        resultado.Puntos0 = partida.Puntos(0);
        resultado.Puntos1 = partida.Puntos(1);

        if (partida.PartidaTerminada)
            Registro?.TerminarMano(partida);

        Registro?.TerminarPartida(resultado.Abortada ? -1 : partida.ParejaGanadora);
        return resultado;
    }

    public static AccionMus AccionSegura(IReadOnlyList<AccionMus> legales)
    {
        TipoAccionMus[] preferencia =
        {
            TipoAccionMus.NoHayMus, TipoAccionMus.Pasar, TipoAccionMus.NoQuiero, TipoAccionMus.Descartar
        };

        foreach (TipoAccionMus tipo in preferencia)
            foreach (AccionMus a in legales)
                if (a.Tipo == tipo)
                    return a;

        return legales[0];
    }
}

public class ComparacionBotsMus
{
    public string NombreA;
    public string NombreB;
    public int Partidas;
    public int VictoriasA;
    public int VictoriasB;
    public int Abortadas;
    public int Ordagos;
    public int AccionesInvalidas;
    public long Manos;

    public double TasaA => Partidas - Abortadas == 0 ? 0 : (double)VictoriasA / (Partidas - Abortadas);
    public double MargenError95 => Partidas - Abortadas == 0 ? 0 : 1.96 * Math.Sqrt(TasaA * (1 - TasaA) / (Partidas - Abortadas));
    public bool ADiferenciaSignificativa => TasaA - MargenError95 > 0.5;

    public override string ToString()
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        return NombreA + " vs " + NombreB + ": " +
               (TasaA * 100).ToString("0.0", c) + "% +/- " + (MargenError95 * 100).ToString("0.0", c) +
               "% (" + VictoriasA + "-" + VictoriasB + " en " + Partidas + " partidas" +
               ", manos/partida " + (Partidas == 0 ? 0 : (double)Manos / Partidas).ToString("0.0", c) +
               ", ordagos " + Ordagos + ", invalidas " + AccionesInvalidas + ", abortadas " + Abortadas + ")" +
               (ADiferenciaSignificativa ? " [A MEJOR, significativo]" :
                   TasaA + MargenError95 < 0.5 ? " [B MEJOR, significativo]" : " [sin diferencia clara]");
    }

    public static ComparacionBotsMus Comparar(
        Func<IBotMus> crearA, Func<IBotMus> crearB, int partidas, int semilla,
        SimuladorMus simulador = null)
    {
        simulador ??= new SimuladorMus();
        ComparacionBotsMus r = new() { NombreA = crearA().Nombre, NombreB = crearB().Nombre };

        for (int i = 0; i < partidas; i++)
        {
            bool aEnPares = i % 2 == 0;
            int semillaPartida = semilla + i / 2;
            IBotMus[] bots = aEnPares
                ? new[] { crearA(), crearB(), crearA(), crearB() }
                : new[] { crearB(), crearA(), crearB(), crearA() };

            ResultadoPartidaMus res = simulador.JugarPartida(bots, semillaPartida, i);
            int parejaA = aEnPares ? 0 : 1;

            r.Partidas++;
            r.Manos += res.Manos;
            r.AccionesInvalidas += res.AccionesInvalidas;

            if (res.PorOrdago) r.Ordagos++;

            if (res.Abortada || res.ParejaGanadora < 0) r.Abortadas++;
            else if (res.ParejaGanadora == parejaA) r.VictoriasA++;
            else r.VictoriasB++;
        }

        return r;
    }
}

public class EntrenadorBotsMus
{
    public int PartidasPorEvaluacion = 1000;
    public float Sigma = 0.08f;
    public double TasaMinimaParaAceptar = 0.515;

    public int CandidatosPorGeneracion = 6;
    public int PartidasConfirmacion = 4000;

    public ParametrosBotMus Entrenar(ParametrosBotMus inicial, int generaciones, int semilla, Action<string> log)
    {
        Random azar = new(semilla);
        ParametrosBotMus mejor = inicial.Copiar();
        int aceptadas = 0;
        float sigma = Sigma;

        for (int g = 1; g <= generaciones; g++)
        {
            ParametrosBotMus actual = mejor;
            ParametrosBotMus mejorCandidato = null;
            double mejorTasa = 0;

            for (int k = 0; k < CandidatosPorGeneracion; k++)
            {
                float[] v = actual.AVector();

                for (int i = 0; i < v.Length; i++)
                    v[i] += (float)(Normal(azar) * sigma);

                ParametrosBotMus candidato = ParametrosBotMus.DesdeVector(v, actual.UsaSenales);
                ComparacionBotsMus prueba = ComparacionBotsMus.Comparar(
                    () => new BotReglasMus("Candidato", candidato),
                    () => new BotReglasMus("Actual", actual),
                    PartidasPorEvaluacion, semilla + g * 100003 + k * 7919);

                if (prueba.TasaA > mejorTasa)
                {
                    mejorTasa = prueba.TasaA;
                    mejorCandidato = candidato;
                }
            }

            ComparacionBotsMus confirmacion = ComparacionBotsMus.Comparar(
                () => new BotReglasMus("Candidato", mejorCandidato),
                () => new BotReglasMus("Actual", actual),
                PartidasConfirmacion, semilla + g * 100003 + 555555);

            bool acepta = confirmacion.TasaA >= TasaMinimaParaAceptar;

            if (acepta)
            {
                mejor = mejorCandidato;
                aceptadas++;
                sigma = Math.Min(0.25f, sigma * 1.15f);
            }
            else
            {
                sigma = Math.Max(0.02f, sigma * 0.93f);
            }

            log?.Invoke("Generacion " + g + " (paso " + sigma.ToString("0.000", CultureInfo.InvariantCulture) + "): " + confirmacion +
                        (acepta ? " -> ACEPTADO" : " -> descartado"));
        }

        log?.Invoke("Mejoras aceptadas: " + aceptadas + "/" + generaciones);
        log?.Invoke("Parametros finales: " + mejor);
        return mejor;
    }

    private static double Normal(Random azar)
    {
        double u1 = 1.0 - azar.NextDouble();
        double u2 = azar.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    public static string Guardar(ParametrosBotMus p)
    {
        StringBuilder sb = new();
        float[] v = p.AVector();

        for (int i = 0; i < v.Length; i++)
        {
            if (i > 0) sb.Append(';');
            sb.Append(v[i].ToString("R", CultureInfo.InvariantCulture));
        }

        sb.Append(';').Append(p.UsaSenales ? "1" : "0");
        return sb.ToString();
    }

    public static ParametrosBotMus Cargar(string texto)
    {
        string[] partes = texto.Trim().Split(';');

        if (partes.Length < ParametrosBotMus.NumeroParametros)
            throw new FormatException("Parametros incompletos.");

        float[] v = new float[ParametrosBotMus.NumeroParametros];

        for (int i = 0; i < v.Length; i++)
            v[i] = float.Parse(partes[i], CultureInfo.InvariantCulture);

        bool senales = partes.Length <= v.Length || partes[v.Length] == "1";
        return ParametrosBotMus.DesdeVector(v, senales);
    }
}

public class RegistroExperienciasMus : IDisposable
{
    private class Decision
    {
        public StringBuilder Json;
        public int Pareja;
        public int Mano;
        public int RecompensaMano;
        public int PuntosDespuesPropios = -1, PuntosDespuesRivales = -1;
        public int FinPartida;   // 1 su pareja gano la partida en esta mano, -1 la perdio, 0 sigue
    }

    private readonly TextWriter salida;
    private readonly List<Decision> partidaActual = new();
    private int idPartida;
    private bool hayPartida;
    private int manoDescartada = -1;
    private bool algoEscrito;   // si no se ha guardado ninguna jugada, tampoco se escribe el fin de partida

    public int LineasEscritas { get; private set; }

    // Si es true, cada mano se escribe en cuanto termina (con "resultadoPartida":0) y al acabar
    // la partida se anade una linea "tipo":"finPartida". Asi no se pierde nada si se cierra
    // el juego a mitad. Si es false, todo se escribe junto al final de la partida (simulador).
    public bool EscribirPorMano { get; set; }

    // Para enviar las partidas del estudio: cada linea que se guarda y el final de cada partida.
    public Action<string> AlEscribir;
    public Action AlAcabarPartida;

    public RegistroExperienciasMus(TextWriter salida)
    {
        this.salida = salida;
    }

    public void EmpezarPartida(int id)
    {
        if (hayPartida)
            Abandonar();

        idPartida = id;
        partidaActual.Clear();
        manoDescartada = -1;
        algoEscrito = false;
        hayPartida = true;
    }

    // Tira todo lo apuntado de esa mano y no apunta nada mas de ella. Se tira entera, y no solo las jugadas de
    // una persona, porque el "historial" y las senas de las lineas de los demas tambien cuentan lo que ha hecho.
    public void DescartarMano(int mano)
    {
        manoDescartada = mano;
        partidaActual.RemoveAll(d => d.Mano == mano);
    }

    // idJugador: id anonimo de la persona que decide (DatosEstudioMus), solo si dio permiso para el estudio
    // del TFG. Asi se pueden juntar todas las decisiones de una misma persona aunque cambie de silla.
    public void RegistrarDecision(ObservacionMus obs, string bot, IReadOnlyList<AccionMus> legales, AccionMus accion, int mano, string idJugador = null)
    {
        if (mano == manoDescartada)
            return;

        StringBuilder sb = new();
        sb.Append('{');
        if (EscribirPorMano)
            Campo(sb, "tipo", "decision");
        Campo(sb, "partida", idPartida);
        Campo(sb, "mano", mano);
        Campo(sb, "jugador", obs.Jugador);
        Campo(sb, "bot", bot);
        if (!string.IsNullOrEmpty(idJugador))
            Campo(sb, "idJugador", idJugador);
        Campo(sb, "pareja", obs.Pareja);
        Campo(sb, "fase", obs.Fase.ToString());
        Campo(sb, "posicion", obs.PosicionRespectoMano);
        Campo(sb, "musCorrido", obs.MusCorrido);
        Campo(sb, "rondaMus", obs.RondaMus);
        Lista(sb, "cartas", obs.Cartas);
        Campo(sb, "cartasTexto", string.Join(" ", Array.ConvertAll(obs.Cartas, CartasMus.TextoCorto)));
        Lista(sb, "rangos", obs.Evaluacion.RangosOrdenados);
        Campo(sb, "pares", obs.Evaluacion.Pares.ToString());
        Campo(sb, "puntosJuego", obs.Evaluacion.PuntosJuego);
        Campo(sb, "puntosPropios", obs.PuntosPropios);
        Campo(sb, "puntosRivales", obs.PuntosRivales);
        Campo(sb, "estadoEnvite", obs.EstadoEnvite.ToString());
        Campo(sb, "tantosApostados", obs.TantosApostados);
        Campo(sb, "envidaPropia", obs.ParejaEnvidante < 0 ? -1 : obs.ParejaEnvidante == obs.Pareja ? 1 : 0);
        Lista(sb, "descartesJugadores", obs.CartasDescartadas);

        List<string> senales = new();
        foreach (TipoSenalMus s in obs.SenalesRecibidas) senales.Add(s.ToString());
        ListaTexto(sb, "senalesRecibidas", senales);

        List<string> historial = new();
        foreach (EventoMus e in obs.HistorialMano) historial.Add(e.ToString());
        ListaTexto(sb, "historial", historial);

        List<string> textosLegales = new();
        foreach (AccionMus a in legales) textosLegales.Add(a.Tipo + ":" + a.Valor);
        ListaTexto(sb, "legales", textosLegales);

        Campo(sb, "accionTipo", accion.Tipo.ToString());
        Campo(sb, "accionValor", accion.Valor);
        Campo(sb, "limite", obs.Limite);
        // Lo que ve el bot aprendido (BotAprendidoMus), para entrenarlo con los mismos datos.
        Campo(sb, "estado", EstadoAprendidoMus.DesdeObservacion(obs).Codificar());

        partidaActual.Add(new Decision { Json = sb, Pareja = obs.Pareja, Mano = mano });
    }

    public void TerminarMano(PartidaMus partida)
    {
        int mano = partida.ManosJugadas - 1;
        int ganado0 = partida.PuntosGanadosEnMano(0);
        int ganado1 = partida.PuntosGanadosEnMano(1);

        foreach (Decision d in partidaActual)
        {
            if (d.Mano != mano)
                continue;

            d.RecompensaMano = d.Pareja == 0 ? ganado0 - ganado1 : ganado1 - ganado0;
            d.PuntosDespuesPropios = partida.Puntos(d.Pareja);
            d.PuntosDespuesRivales = partida.Puntos(1 - d.Pareja);
            d.FinPartida = !partida.PartidaTerminada || partida.ParejaGanadora < 0 ? 0 : partida.ParejaGanadora == d.Pareja ? 1 : -1;
        }

        if (!EscribirPorMano)
            return;

        foreach (Decision d in partidaActual)
            EscribirDecision(d, true, 0);

        partidaActual.Clear();
        salida?.Flush();
    }

    public void TerminarPartida(int parejaGanadora) => TerminarPartida(parejaGanadora, null);

    public void TerminarPartida(int parejaGanadora, PartidaMus partida)
    {
        if (!hayPartida)
            return;

        if (EscribirPorMano)
        {
            foreach (Decision d in partidaActual)
                EscribirDecision(d, false, 0);

            EscribirFinPartida(true, parejaGanadora, partida);
        }
        else
        {
            foreach (Decision d in partidaActual)
                EscribirDecision(d, true, parejaGanadora < 0 ? 0 : d.Pareja == parejaGanadora ? 1 : -1);
        }

        partidaActual.Clear();
        hayPartida = false;
        salida?.Flush();
    }

    // Guarda lo que haya pendiente de una partida que no ha llegado al final.
    public void Abandonar(PartidaMus partida = null)
    {
        if (!hayPartida)
            return;

        if (EscribirPorMano)
        {
            foreach (Decision d in partidaActual)
                EscribirDecision(d, false, 0);

            EscribirFinPartida(false, -1, partida);
        }
        else
        {
            foreach (Decision d in partidaActual)
                EscribirDecision(d, true, 0);
        }

        partidaActual.Clear();
        hayPartida = false;
        salida?.Flush();
    }

    public void Guardar() => salida?.Flush();

    private void EscribirDecision(Decision d, bool manoTerminada, int resultadoPartida)
    {
        if (salida == null)
            return;

        StringBuilder sb = new(d.Json.ToString());
        Campo(sb, "recompensaMano", d.RecompensaMano);
        if (d.PuntosDespuesPropios >= 0)
        {
            Campo(sb, "puntosDespuesPropios", d.PuntosDespuesPropios);
            Campo(sb, "puntosDespuesRivales", d.PuntosDespuesRivales);
            Campo(sb, "ganaPartidaEnMano", d.FinPartida);
        }
        if (EscribirPorMano)
            Campo(sb, "manoTerminada", manoTerminada);
        sb.Append("\"resultadoPartida\":").Append(resultadoPartida).Append('}');
        Escribir(sb.ToString());
        algoEscrito = true;
    }

    private void EscribirFinPartida(bool terminada, int parejaGanadora, PartidaMus partida)
    {
        if (salida == null || !algoEscrito)
            return;

        StringBuilder sb = new();
        sb.Append('{');
        Campo(sb, "tipo", "finPartida");
        Campo(sb, "partida", idPartida);
        Campo(sb, "fecha", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        Campo(sb, "terminada", terminada);
        Campo(sb, "parejaGanadora", parejaGanadora);

        if (partida != null)
        {
            Campo(sb, "manosJugadas", partida.ManosJugadas);
            Campo(sb, "puntosPareja0", partida.Puntos(0));
            Campo(sb, "puntosPareja1", partida.Puntos(1));
            Campo(sb, "motivo", partida.MotivoVictoria ?? "");
        }

        sb.Length--;
        sb.Append('}');
        Escribir(sb.ToString());
        AlAcabarPartida?.Invoke();
    }

    private void Escribir(string linea)
    {
        salida.WriteLine(linea);
        LineasEscritas++;
        AlEscribir?.Invoke(linea);
    }

    public void Dispose()
    {
        Abandonar();
        salida?.Flush();
        salida?.Dispose();
    }

    private static void Campo(StringBuilder sb, string nombre, int valor)
    {
        sb.Append('"').Append(nombre).Append("\":").Append(valor).Append(',');
    }

    private static void Campo(StringBuilder sb, string nombre, bool valor)
    {
        sb.Append('"').Append(nombre).Append("\":").Append(valor ? "true" : "false").Append(',');
    }

    private static void Campo(StringBuilder sb, string nombre, string valor)
    {
        sb.Append('"').Append(nombre).Append("\":\"").Append(Escapar(valor)).Append("\",");
    }

    private static void Lista(StringBuilder sb, string nombre, int[] valores)
    {
        sb.Append('"').Append(nombre).Append("\":[");

        for (int i = 0; i < valores.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(valores[i]);
        }

        sb.Append("],");
    }

    private static void ListaTexto(StringBuilder sb, string nombre, List<string> valores)
    {
        sb.Append('"').Append(nombre).Append("\":[");

        for (int i = 0; i < valores.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append('"').Append(Escapar(valores[i])).Append('"');
        }

        sb.Append("],");
    }

    private static string Escapar(string texto)
    {
        return texto.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n");
    }
}
