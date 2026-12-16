using System;
using System.Collections.Generic;
using System.Diagnostics;

public static partial class PruebasNucleoMus
{
    private static int fallos;

    private static void PruebasProbabilista(Action<string> log)
    {
        bool yaCargadas = TablasProbabilidadMus.Cargadas;
        string guardadas = yaCargadas ? TablasProbabilidadMus.Guardar() : null;

        // Tablas pequenas (pocas muestras) solo para la prueba.
        TablasProbabilidadMus.Generar(300, 99, null);
        string texto = TablasProbabilidadMus.Guardar();
        int[] duplesReyes = { C("REY", "OROS"), C("REY", "COPAS"), C("3", "ESPADAS"), C("REY", "BASTOS") };
        int[] nada = { C("4", "OROS"), C("5", "COPAS"), C("6", "ESPADAS"), C("7", "BASTOS") };
        float grandeReyes = TablasProbabilidadMus.Probabilidad(duplesReyes, 0, TablasProbabilidadMus.Grande);
        Comprobar(log, grandeReyes > 0.97f, "Con cuatro reyes (un 3 cuenta como rey) siendo mano se gana casi siempre a grande");
        Comprobar(log, TablasProbabilidadMus.Probabilidad(nada, 0, TablasProbabilidadMus.Pares) == 0f &&
                       TablasProbabilidadMus.Probabilidad(nada, 0, TablasProbabilidadMus.Punto) > 0.1f,
            "Sin pares la probabilidad de pares es 0 y la de punto no");
        Comprobar(log, TablasProbabilidadMus.Cargar(texto) &&
                       Math.Abs(TablasProbabilidadMus.Probabilidad(duplesReyes, 0, TablasProbabilidadMus.Grande) - grandeReyes) < 0.0001f,
            "Las tablas se guardan y se cargan igual");

        int invalidas = 0, abortadas = 0, envitesGrandes = 0;
        SimuladorMus sim = new();

        for (int i = 0; i < 60; i++)
        {
            IBotMus[] bots =
            {
                new BotProbabilistaMus("P0", new ParametrosProbabilistaMus { Cantidad = 1f, MaximoCantidad = 1f }),
                new BotReglasMus("R1", ParametrosBotMus.Equilibrado()),
                new BotProbabilistaMus("P2", new ParametrosProbabilistaMus()),
                new BotReglasMus("R3", ParametrosBotMus.Agresivo())
            };
            ResultadoPartidaMus r = sim.JugarPartida(bots, 500 + i);
            invalidas += r.AccionesInvalidas;
            if (r.Abortada) abortadas++;
        }

        // Que de verdad use envites de mas de 2 cuando va fuerte.
        for (int i = 0; i < 400 && envitesGrandes == 0; i++)
        {
            PartidaMus pe = new(1000 + i);
            pe.IniciarPartida();
            Random az = new(i);
            BotProbabilistaMus bot = new("P", new ParametrosProbabilistaMus { Cantidad = 1f, MaximoCantidad = 1f });

            while (!pe.PartidaTerminada && pe.Fase != FaseMus.FinMano)
            {
                int j = pe.JugadorActual;
                List<AccionMus> legales = pe.AccionesLegales(j);
                AccionMus a = bot.Decidir(pe.Observar(j), legales, az);
                if ((a.Tipo == TipoAccionMus.Envidar || a.Tipo == TipoAccionMus.Reenvidar) && a.Valor > 2 && pe.EsLegal(j, a)) envitesGrandes++;
                if (!pe.Aplicar(j, a)) pe.Aplicar(j, SimuladorMus.AccionSegura(legales));
            }
        }

        Comprobar(log, invalidas == 0 && abortadas == 0, "El bot probabilista solo hace jugadas legales (60 partidas, " + invalidas + " invalidas)");
        Comprobar(log, envitesGrandes > 0, "El bot probabilista envida cantidades libres (mas de 2) con buena mano");

        // Dejar las tablas como estaban (en Unity las usa la partida).
        if (yaCargadas)
            TablasProbabilidadMus.Cargar(guardadas);
        else
            TablasProbabilidadMus.Olvidar();
    }

    // El freno de ordagos del bot aprendido, con jugadas reales que salieron mal en la mesa.
    private static void PruebasFrenoOrdagos(Action<string> log)
    {
        bool yaCargadas = TablasProbabilidadMus.Cargadas;
        string guardadas = yaCargadas ? TablasProbabilidadMus.Guardar() : null;
        TablasProbabilidadMus.Generar(2000, 99, null);

        // Una red que siempre prefiere echar o querer un ordago: solo la puede parar el freno.
        RedMus loca = new(CaracteristicasMus.Total, 1);
        loca.W1[CaracteristicasMus.Estado + (int)TipoAccionMus.Ordago] = 1f;
        loca.W1[CaracteristicasMus.Estado + (int)TipoAccionMus.Quiero] = 1f;
        loca.W2[0] = 1f;
        loca.W3[0] = 1f;
        BotAprendidoMus bot = new("Loco", loca);

        TipoAccionMus Juega(FaseMus fase, int[] cartas, int posicion, bool ordagoPendiente)
        {
            ObservacionMus obs = new()
            {
                Jugador = posicion, Mano = 0, JugadorActual = posicion, Fase = fase, Limite = 40, Cartas = cartas,
                Evaluacion = CartasMus.Evaluar(cartas), ParejaEnvidante = ordagoPendiente ? 1 - posicion % 2 : -1,
                EstadoEnvite = ordagoPendiente ? MotorEnvitesMus.EstadoEnvite.OrdagoPendiente : MotorEnvitesMus.EstadoEnvite.SinApuesta
            };
            List<AccionMus> legales = ordagoPendiente
                ? new() { AccionMus.Quiero, AccionMus.NoQuiero }
                : new() { AccionMus.Pasar, AccionMus.Envidar(2), AccionMus.Ordago };
            return bot.Decidir(obs, legales, new Random(1)).Tipo;
        }

        int[] dosReyesDosAses = { C("3", "OROS"), C("3", "COPAS"), C("AS", "ESPADAS"), C("2", "BASTOS") };
        int[] dosReyesFlojos = { C("REY", "OROS"), C("REY", "COPAS"), C("7", "OROS"), C("4", "BASTOS") };
        int[] dosAsesSeisRey = { C("6", "ESPADAS"), C("3", "ESPADAS"), C("AS", "BASTOS"), C("2", "COPAS") };
        int[] dosAsesCuatroSiete = { C("7", "OROS"), C("2", "ESPADAS"), C("4", "OROS"), C("AS", "ESPADAS") };
        int[] cuatroReyes = { C("REY", "OROS"), C("REY", "COPAS"), C("3", "ESPADAS"), C("REY", "BASTOS") };
        int[] cuatroAses = { C("AS", "OROS"), C("AS", "COPAS"), C("2", "ESPADAS"), C("2", "BASTOS") };

        Comprobar(log, Juega(FaseMus.Grande, dosReyesDosAses, 1, true) == TipoAccionMus.NoQuiero &&
                       Juega(FaseMus.Chica, dosAsesSeisRey, 1, true) == TipoAccionMus.NoQuiero,
            "No quiere un ordago a grande con dos reyes y dos ases, ni a chica con dos ases, 6 y rey");
        Comprobar(log, Juega(FaseMus.Grande, dosReyesFlojos, 2, false) != TipoAccionMus.Ordago &&
                       Juega(FaseMus.Chica, dosAsesCuatroSiete, 2, false) != TipoAccionMus.Ordago,
            "Con 0-0 no echa ordago a grande con dos reyes, 7 y 4, ni a chica con dos ases, 4 y 7");
        Comprobar(log, Juega(FaseMus.Grande, cuatroReyes, 1, true) == TipoAccionMus.Quiero &&
                       Juega(FaseMus.Chica, cuatroAses, 1, true) == TipoAccionMus.Quiero &&
                       Juega(FaseMus.Grande, cuatroReyes, 1, false) == TipoAccionMus.Ordago,
            "Con cuatro reyes o cuatro ases si quiere el ordago, y tambien lo puede echar");

        if (yaCargadas)
            TablasProbabilidadMus.Cargar(guardadas);
        else
            TablasProbabilidadMus.Olvidar();
    }

    private static void Comprobar(Action<string> log, bool condicion, string mensaje)
    {
        if (condicion)
        {
            log("  OK    " + mensaje);
            return;
        }

        fallos++;
        log("  FALLO " + mensaje);
    }

    // Las decisiones con id anonimo (permiso para el estudio del TFG) lo llevan en "idJugador"; las demas no.
    private static void PruebasRegistroEstudio(Action<string> log)
    {
        System.IO.StringWriter texto = new();
        RegistroExperienciasMus registro = new(texto) { EscribirPorMano = true };
        PartidaMus partida = new(11);
        partida.IniciarPartida();
        registro.EmpezarPartida(1);

        int quien = partida.JugadorActual;
        ObservacionMus obs = partida.Observar(quien);
        List<AccionMus> legales = partida.AccionesLegales(quien);
        registro.RegistrarDecision(obs, "HUMANO_" + quien, legales, legales[0], partida.ManosJugadas, "j0123456789ab");
        registro.RegistrarDecision(obs, "PROBABILISTA", legales, legales[0], partida.ManosJugadas);
        registro.Abandonar();

        string[] lineas = texto.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Comprobar(log, lineas.Length == 3, "Se escriben las dos decisiones y el fin de partida");
        Comprobar(log, lineas.Length == 3 && lineas[0].Contains("\"idJugador\":\"j0123456789ab\""), "La decisión con permiso lleva su id anónimo");
        Comprobar(log, lineas.Length == 3 && !lineas[1].Contains("idJugador"), "La decisión de un bot no lleva id");

        // Alguien de la mesa sin permiso: la mano se tira entera (lo de antes y lo de despues).
        System.IO.StringWriter sinPermiso = new();
        registro = new RegistroExperienciasMus(sinPermiso) { EscribirPorMano = true };
        registro.EmpezarPartida(2);
        registro.RegistrarDecision(obs, "PROBABILISTA", legales, legales[0], 0);
        registro.DescartarMano(0);
        registro.RegistrarDecision(obs, "PROBABILISTA", legales, legales[0], 0);
        registro.TerminarPartida(0);
        Comprobar(log, sinPermiso.ToString().Length == 0, "Sin el permiso de toda la mesa no se escribe nada, ni el fin de partida");

        registro.EmpezarPartida(3);
        registro.RegistrarDecision(obs, "PROBABILISTA", legales, legales[0], 0);
        registro.DescartarMano(0);
        registro.RegistrarDecision(obs, "HUMANO_" + quien, legales, legales[0], 1, "j0123456789ab");
        registro.Abandonar();
        lineas = sinPermiso.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Comprobar(log, lineas.Length == 2 && lineas[0].Contains("\"mano\":1,"), "Con el permiso dado a mitad se guarda desde la mano siguiente");
    }

    // La cola de partidas por enviar, con archivos de verdad en una carpeta temporal.
    private static void PruebasEnvios(Action<string> log)
    {
        string carpeta = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "mus_envios_" + Guid.NewGuid().ToString("N"));

        try
        {
            ColaEnviosMus cola = new(carpeta, "\"aviso\":2");
            PartidaMus partida = new(11);
            partida.IniciarPartida();
            int quien = partida.JugadorActual;
            ObservacionMus obs = partida.Observar(quien);
            List<AccionMus> legales = partida.AccionesLegales(quien);
            RegistroExperienciasMus registro = new(new System.IO.StringWriter())
            {
                EscribirPorMano = true, AlEscribir = cola.Apuntar, AlAcabarPartida = cola.AcabarPartida
            };

            registro.EmpezarPartida(1);
            registro.RegistrarDecision(obs, "HUMANO_0", legales, legales[0], partida.ManosJugadas, "j0123456789ab");
            registro.TerminarMano(partida);
            Comprobar(log, cola.Siguiente() == null, "Una partida a medias no se envía");
            registro.TerminarPartida(0);
            string archivo = cola.Siguiente();
            string[] lineas = archivo == null ? new string[0] : System.IO.File.ReadAllLines(archivo);
            Comprobar(log, lineas.Length == 3 && lineas[0] == "{\"tipo\":\"envio\",\"envio\":\"" + ColaEnviosMus.IdDe(archivo) + "\",\"aviso\":2}" &&
                           lineas[1].Contains("j0123456789ab") && lineas[2].Contains("finPartida"), "Al acabar queda lista, con su cabecera");

            registro.EmpezarPartida(2);
            registro.RegistrarDecision(obs, "PROBABILISTA", legales, legales[0], 0);
            registro.TerminarPartida(0);
            Comprobar(log, cola.CuantasPendientes == 1, "Una partida sin personas no se envía");

            Comprobar(log, archivo != null && ColaEnviosMus.Confirmado(archivo, "OK " + ColaEnviosMus.IdDe(archivo) + "\n") &&
                           !ColaEnviosMus.Confirmado(archivo, "OK") && !ColaEnviosMus.Confirmado(archivo, "<html>Acepta el wifi</html>") &&
                           !ColaEnviosMus.Confirmado(archivo, null), "Solo se da por enviada si el receptor dice que tiene esa partida");
            cola.Enviada(archivo);
            Comprobar(log, cola.Siguiente() == null, "Lo enviado se borra de la cola");

            // Se cierra el juego de golpe a mitad de partida.
            cola.Apuntar("{\"idJugador\":\"j0123456789ab\"}");
            cola = new ColaEnviosMus(carpeta, "\"aviso\":2");
            Comprobar(log, cola.CuantasPendientes == 1, "Si el juego se cierra a medias, se recupera al volver a abrirlo");

            cola.Apuntar("{\"idJugador\":\"j0123456789ab\"}");
            cola.Vaciar();
            cola.AcabarPartida();
            Comprobar(log, System.IO.Directory.GetFiles(carpeta).Length == 0, "Al quitar el permiso no queda nada por enviar");
        }
        finally
        {
            if (System.IO.Directory.Exists(carpeta))
                System.IO.Directory.Delete(carpeta, true);
        }
    }

    // El bot que imita a una persona (TFG). Con una red diminuta hecha a mano: una entrada y un peso por jugada.
    private static void PruebasImitador(Action<string> log)
    {
        const string modelo = "# prueba\nimitador\t1\njugador\tj0123456789ab\nnumero\tlimite\t0\t40\n" +
                              "accion\tenvidar_3a5\naccion\tmus\naccion\tno_hay_mus\naccion\tno_quiero\naccion\tpasar\n" +
                              "cantidad\tenvidar_3a5\t4\t7\ncapa\t1\t5\t0 0 0 0 0\t50 0 50 50 0\n";
        ModeloImitacionMus red = ModeloImitacionMus.Cargar(modelo);
        Comprobar(log, red != null && red.Jugador == "j0123456789ab", "Se carga el modelo de una persona");
        Comprobar(log, ModeloImitacionMus.Cargar(modelo.Replace("imitador\t1", "imitador\t99")) == null &&
                       ModeloImitacionMus.Cargar(modelo.Replace("accion\tpasar\n", "")) == null, "Un modelo de otra versión o que no encaja no se carga");

        PartidaMus partida = new(5);
        partida.IniciarPartida();
        BotImitadorMus bot = new("Imitador", red);
        Random azar = new(1);
        int j = partida.JugadorActual;
        AccionMus a = bot.Decidir(partida.Observar(j), partida.AccionesLegales(j), azar);
        Comprobar(log, a.Equals(AccionMus.NoHayMus), "Elige la jugada que la red da por segura");
        partida.Aplicar(j, a);
        j = partida.JugadorActual;
        a = bot.Decidir(partida.Observar(j), partida.AccionesLegales(j), azar);
        Comprobar(log, a.Equals(AccionMus.Envidar(4)), "Envida la cantidad que suele envidar esa persona");
        Comprobar(log, EstadoImitacionMus.Tramo(2) == "2" && EstadoImitacionMus.Tramo(5) == "3a5" && EstadoImitacionMus.Tramo(6) == "6a10" &&
                       EstadoImitacionMus.Tramo(39) == "11mas", "Los tramos de envite son los del formato del TFG");

        SimuladorMus sim = new();
        int invalidas = 0, abortadas = 0;
        for (int i = 0; i < 30; i++)
        {
            ResultadoPartidaMus r = sim.JugarPartida(new IBotMus[] { bot, new BotAleatorioMus(), bot, new BotAleatorioMus() }, 900 + i);
            invalidas += r.AccionesInvalidas;
            if (r.Abortada) abortadas++;
        }
        Comprobar(log, invalidas == 0 && abortadas == 0, "El imitador acaba las partidas sin jugadas inválidas");
    }

    private static int C(string valor, string palo) => CartasMus.Desde(valor, palo);

    public static int Ejecutar(Action<string> log)
    {
        fallos = 0;
        log("== Baraja ==");
        BarajaMus baraja = new(new Random(1));
        HashSet<int> vistas = new();
        for (int i = 0; i < 40; i++) vistas.Add(baraja.Sacar());
        Comprobar(log, vistas.Count == 40, "La baraja tiene 40 cartas distintas");
        Comprobar(log, CartasMus.Texto(C("REY", "OROS")) == "REY\nOROS", "Formato de texto compatible con RepartoPrueba");
        Comprobar(log, CartasMus.Rango(C("3", "COPAS")) == 8 && CartasMus.Rango(C("2", "COPAS")) == 1, "El 3 vale como rey y el 2 como as");

        log("== Mus corrido ==");
        PartidaMus p = new(7);
        p.IniciarPartida();
        Comprobar(log, p.Fase == FaseMus.Mus && p.JugadorActual == 0, "La partida empieza en Mus hablando el jugador 0");
        p.Aplicar(0, AccionMus.Mus);
        Comprobar(log, !p.Aplicar(0, AccionMus.Mus), "El jugador 0 no puede hablar dos veces seguidas");
        Comprobar(log, !p.Aplicar(2, AccionMus.Mus), "El jugador 2 no puede hablar fuera de turno");
        p.Aplicar(1, AccionMus.Mus);
        p.Aplicar(2, AccionMus.NoHayMus);
        Comprobar(log, p.Mano == 2 && p.Fase == FaseMus.Grande, "Quien corta el mus corrido pasa a ser mano (jugador 2)");
        Comprobar(log, p.JugadorActual == 2, "En Grande habla primero el mano");
        while (PartidaMus.EsLance(p.Fase)) p.Aplicar(p.JugadorActual, AccionMus.Pasar);
        p.SiguienteMano();
        Comprobar(log, p.Mano == 3 && !p.MusCorridoPendiente && p.JugadorActual == 3,
            "En la mano siguiente es mano el de despues (jugador 3) y empieza a hablar el");

        PartidaMus ps = new(5);
        ps.IniciarPartida();
        bool algunaSenaEnCorrido = false;
        foreach (TipoSenalMus t in (TipoSenalMus[])Enum.GetValues(typeof(TipoSenalMus)))
            for (int j = 0; j < 4; j++)
                algunaSenaEnCorrido |= ps.PuedeHacerSenal(j, t);
        Comprobar(log, !algunaSenaEnCorrido, "Durante el mus corrido no se admiten senas");

        PartidaMus pc = new(21);
        pc.IniciarPartida();
        for (int j = 0; j < 4; j++) pc.Aplicar(j, AccionMus.Mus);
        for (int j = 0; j < 4; j++) pc.Aplicar(j, AccionMus.Descartar(1));
        Comprobar(log, pc.MusCorridoPendiente && pc.JugadorActual == 0, "Si todos dan mus en el corrido, se sigue rotando (vuelve a hablar el 0)");
        pc.Aplicar(0, AccionMus.Mus);
        pc.Aplicar(1, AccionMus.NoHayMus);
        Comprobar(log, pc.Mano == 1 && !pc.MusCorridoPendiente, "El primero que corta en la segunda vuelta (jugador 1) es mano");

        log("== Descarte ==");
        PartidaMus d = new(11);
        d.IniciarPartida();
        for (int j = 0; j < 4; j++) d.Aplicar(j, AccionMus.Mus);
        Comprobar(log, d.Fase == FaseMus.Descarte, "Cuatro MUS llevan a Descarte");
        int[] antes = d.CartasDe(0);
        d.Aplicar(0, AccionMus.Descartar(0b0011));
        int[] despues = d.CartasDe(0);
        Comprobar(log, antes[2] == despues[2] && antes[3] == despues[3] && (antes[0] != despues[0] || antes[1] != despues[1]),
            "Descartar 2 cartas sustituye solo esas posiciones");
        for (int j = 1; j < 4; j++) d.Aplicar(j, AccionMus.Descartar(0b1111));
        Comprobar(log, d.Fase == FaseMus.Mus && d.RondaMus == 2, "Tras los cuatro descartes vuelve a Mus (ronda 2)");
        Comprobar(log, SinDuplicados(d), "No hay cartas repetidas entre las manos tras descartar");

        // Con muchas rondas de mus el mazo se agota y hay que rebarajar los descartes:
        // nadie puede recibir en el mismo descarte las cartas que acaba de tirar.
        bool nuncaPropias = true;
        int descartesHechos = 0;
        for (int s = 0; s < 300 && nuncaPropias; s++)
        {
            PartidaMus pr = new(30000 + s, 40, 0);
            Random azarR = new(s);
            pr.IniciarPartida();
            int pasosR = 0;
            while (!pr.PartidaTerminada && pasosR++ < 4000)
            {
                if (pr.Fase == FaseMus.FinMano) { pr.SiguienteMano(); continue; }
                int j = pr.JugadorActual;
                AccionMus a;
                if (pr.Fase == FaseMus.Mus)
                    a = azarR.Next(6) == 0 ? AccionMus.NoHayMus : AccionMus.Mus;
                else if (pr.Fase == FaseMus.Descarte)
                    a = AccionMus.Descartar(1 + azarR.Next(15));
                else
                {
                    List<AccionMus> lr = pr.AccionesLegales(j);
                    a = lr[azarR.Next(lr.Count)];
                }
                int[] antesR = pr.CartasDe(j);
                pr.Aplicar(j, a);
                if (a.Tipo != TipoAccionMus.Descartar) continue;
                descartesHechos++;
                int[] despuesR = pr.CartasDe(j);
                for (int c = 0; c < 4; c++)
                    if ((a.Valor & (1 << c)) != 0 && Array.IndexOf(antesR, despuesR[c]) >= 0)
                        nuncaPropias = false;
                if (!SinDuplicados(pr)) nuncaPropias = false;
            }
        }
        Comprobar(log, nuncaPropias && descartesHechos > 1000,
            "Al rebarajar nadie recibe las cartas que acaba de tirar (" + descartesHechos + " descartes)");

        log("== Tanteo en paso frente a TanteoEnPasoMus ==");
        int coincidencias = 0;
        int casos = 300;
        for (int s = 0; s < casos; s++)
        {
            PartidaMus t = new(1000 + s);
            t.IniciarPartida();
            t.Aplicar(0, AccionMus.NoHayMus);
            while (PartidaMus.EsLance(t.Fase))
                t.Aplicar(t.JugadorActual, AccionMus.Pasar);

            EvaluadorManoMus.Resultado[] ev = new EvaluadorManoMus.Resultado[4];
            for (int j = 0; j < 4; j++) ev[j] = t.Evaluacion(j);
            TanteoEnPasoMus.Resumen esperado = TanteoEnPasoMus.Calcular(ev, t.Mano);

            if (t.Puntos(0) == esperado.Pareja02 && t.Puntos(1) == esperado.Pareja13)
                coincidencias++;
        }
        Comprobar(log, coincidencias == casos, "Todo en paso coincide con TanteoEnPasoMus en " + coincidencias + "/" + casos + " manos");

        log("== Envites ==");
        PartidaMus e = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        e.Aplicar(0, AccionMus.Envidar(2));
        Comprobar(log, e.JugadorActual == 1, "Tras envidar el 0, responde el rival 1");
        Comprobar(log, !e.Aplicar(2, AccionMus.Quiero), "El companero del que envida no puede responder");
        e.Aplicar(1, AccionMus.NoQuiero);
        Comprobar(log, e.JugadorActual == 3 && e.Fase == FaseMus.Grande, "Un NO QUIERO deja hablar al companero (jugador 3)");
        e.Aplicar(3, AccionMus.NoQuiero);
        Comprobar(log, e.Puntos(0) == 1 && e.Fase == FaseMus.Chica, "Envite rechazado: 1 tanto inmediato para la pareja 0-2");

        PartidaMus q = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        Comprobar(log, q.EsLegal(0, AccionMus.Envidar(5)) && q.EsLegal(0, AccionMus.Envidar(10)) && !q.EsLegal(0, AccionMus.Envidar(1)) &&
                       !q.EsLegal(0, AccionMus.Envidar(q.Limite)), "Envites libres: de 2 hasta el limite (ni 1 ni el limite entero)");
        Comprobar(log, !q.EsLegal(1, AccionMus.Envidar(5)), "Envite libre: solo quien tiene el turno");
        PartidaMus libre = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        libre.Aplicar(0, AccionMus.Envidar(5));
        Comprobar(log, libre.EsLegal(1, AccionMus.Reenvidar(7)) && !libre.EsLegal(1, AccionMus.Reenvidar(1)) &&
                       !libre.EsLegal(1, AccionMus.Reenvidar(libre.Limite)), "Subir libre: 2 o mas sin pasarse del limite");
        libre.Aplicar(1, AccionMus.Reenvidar(7));
        libre.Aplicar(2, AccionMus.Quiero);
        Comprobar(log, libre.Fase == FaseMus.Chica, "Envido 5 y 7 mas queridos: se cierra Grande");

        q.Aplicar(0, AccionMus.Envidar(2));
        q.Aplicar(1, AccionMus.Reenvidar(2));
        Comprobar(log, q.JugadorActual == 2, "Tras reenvidar el 1, responde el siguiente rival (2)");
        q.Aplicar(2, AccionMus.Quiero);
        Comprobar(log, q.Fase == FaseMus.Chica, "QUIERO cierra Grande");
        while (PartidaMus.EsLance(q.Fase)) q.Aplicar(q.JugadorActual, AccionMus.Pasar);
        Comprobar(log, q.Puntos(0) >= 4, "Grande querida a 4 la cobra la pareja 0-2 (dos reyes): " + q.Puntos(0) + "-" + q.Puntos(1));

        PartidaMus o = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        o.Aplicar(0, AccionMus.Pasar);
        o.Aplicar(1, AccionMus.Ordago);
        o.Aplicar(2, AccionMus.Quiero);
        Comprobar(log, o.PartidaTerminada && o.VictoriaPorOrdago && o.ParejaGanadora == 0,
            "Ordago a Grande querido: gana la pareja con mejor Grande (0-2)");

        log("== Envite no querido en Pares y Juego ==");
        // Pares: los rivales tienen mejores pares (cuatro reyes), pero no quieren el envite.
        PartidaMus np = ManoFija(
            new[] { C("SOTA", "OROS"), C("SOTA", "COPAS"), C("CABALLO", "OROS"), C("CABALLO", "COPAS") }, // duples (3)
            new[] { C("REY", "ESPADAS"), C("REY", "BASTOS"), C("3", "OROS"), C("3", "COPAS") },             // duples de reyes
            new[] { C("4", "OROS"), C("4", "COPAS"), C("5", "OROS"), C("6", "OROS") },                      // par (1)
            new[] { C("AS", "OROS"), C("5", "COPAS"), C("6", "COPAS"), C("7", "OROS") });                   // sin pares
        PasarLance(np);   // Grande
        PasarLance(np);   // Chica
        np.Aplicar(0, AccionMus.Envidar(2));
        np.Aplicar(1, AccionMus.NoQuiero);   // el 3 no tiene pares: no habla
        Comprobar(log, np.Fase == FaseMus.JuegoPunto && np.Puntos(0) == 1, "Pares no querido: deje de 1 al momento");
        PasarLance(np);   // Juego
        Comprobar(log, SumaLance(np, 2, 0, TipoConceptoMus.Pares) == 4 && SumaLance(np, 2, 1, TipoConceptoMus.Pares) == 0,
            "Pares no querido: quien envida cobra sus duples y el par del companero (3+1) y el rival nada");

        // Juego: el rival tiene 31, pero no quiere; quien envida (33) cobra su juego.
        PartidaMus nj = ManoFija(
            new[] { C("REY", "ESPADAS"), C("REY", "BASTOS"), C("7", "ESPADAS"), C("6", "ESPADAS") }, // 33
            new[] { C("SOTA", "OROS"), C("CABALLO", "OROS"), C("7", "OROS"), C("4", "OROS") },      // 31
            new[] { C("AS", "ESPADAS"), C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS") },        // 16
            new[] { C("AS", "BASTOS"), C("5", "BASTOS"), C("6", "BASTOS"), C("7", "BASTOS") });     // 19
        PasarLance(nj);   // Grande
        PasarLance(nj);   // Chica (Pares se cierra solo: solo una pareja tiene)
        Comprobar(log, nj.Fase == FaseMus.JuegoPunto && nj.JugadorActual == 0, "Solo una pareja con pares: se salta a Juego");
        nj.Aplicar(0, AccionMus.Envidar(2));
        nj.Aplicar(1, AccionMus.NoQuiero);   // el 3 no tiene juego: no habla
        Comprobar(log, nj.Fase == FaseMus.FinMano, "Juego no querido cierra la mano");
        Comprobar(log, SumaLance(nj, 3, 0, TipoConceptoMus.Juego) == 2 && SumaLance(nj, 3, 1, TipoConceptoMus.Juego) == 0 &&
                       SumaLance(nj, 3, 0, TipoConceptoMus.NoQuerido) == 1,
            "Juego no querido: quien envida cobra deje + su juego (1+2) aunque el rival tenga 31");

        // Punto: nadie tiene juego; el rival tiene mejor punto (28) pero no quiere.
        PartidaMus nt = ManoFija(
            new[] { C("AS", "OROS"), C("4", "OROS"), C("5", "OROS"), C("6", "OROS") },              // 16
            new[] { C("SOTA", "OROS"), C("CABALLO", "OROS"), C("7", "OROS"), C("AS", "COPAS") },    // 28
            new[] { C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS"), C("AS", "ESPADAS") },        // 16
            new[] { C("4", "ESPADAS"), C("5", "ESPADAS"), C("6", "ESPADAS"), C("AS", "BASTOS") });  // 16
        PasarLance(nt);   // Grande
        PasarLance(nt);   // Chica (nadie tiene pares)
        nt.Aplicar(0, AccionMus.Envidar(2));
        nt.Aplicar(1, AccionMus.NoQuiero);
        nt.Aplicar(3, AccionMus.NoQuiero);
        Comprobar(log, SumaLance(nt, 3, 0, TipoConceptoMus.Punto) == 1 && SumaLance(nt, 3, 1, TipoConceptoMus.Punto) == 0,
            "Punto no querido: quien envida cobra deje + el tanto del punto y el rival nada");

        log("== Regla callejera: la Real ==");
        int[] treintaYUnaNormal = { C("SOTA", "OROS"), C("CABALLO", "OROS"), C("7", "OROS"), C("4", "OROS") };
        int[] real = { C("7", "COPAS"), C("7", "ESPADAS"), C("7", "BASTOS"), C("SOTA", "COPAS") };
        int[] sinJuego = { C("AS", "OROS"), C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS") };
        int[] sinJuego2 = { C("AS", "BASTOS"), C("4", "ESPADAS"), C("5", "ESPADAS"), C("6", "ESPADAS") };
        EvaluadorManoMus.Resultado[] evReal =
        {
            CartasMus.Evaluar(treintaYUnaNormal), CartasMus.Evaluar(real),
            CartasMus.Evaluar(sinJuego), CartasMus.Evaluar(sinJuego2)
        };
        Comprobar(log, evReal[1].EsReal && !evReal[0].EsReal && evReal[1].PuntosJuego == 31, "Tres sietes y sota es la Real (31)");
        Comprobar(log, ComparadorLancesMus.GanadorJuegoPunto(evReal, out _, 0) == 0,
            "Sin la Real, dos 31 empatan y gana el mano (jugador 0)");
        Comprobar(log, ComparadorLancesMus.GanadorJuegoPunto(evReal, out _, 0, true) == 1,
            "Con la Real, el 31 de tres sietes y sota gana al 31 del mano");

        ReglasPartidaMus conReal = new() { LaReal = true };
        PartidaMus pReal = new(3, conReal);
        pReal.IniciarPartida();
        pReal.PrepararManosFijas(new[] { treintaYUnaNormal, real, sinJuego, sinJuego2 });
        pReal.Aplicar(0, AccionMus.NoHayMus);
        while (PartidaMus.EsLance(pReal.Fase)) pReal.Aplicar(pReal.JugadorActual, AccionMus.Pasar);
        Comprobar(log, SumaLance(pReal, 3, 1, TipoConceptoMus.Juego) == 3 && SumaLance(pReal, 3, 0, TipoConceptoMus.Juego) == 0,
            "En la partida con la Real, el juego (3 tantos) se lo lleva la pareja de la Real");
        Comprobar(log, new PartidaMus(1).Reglas.Limite == 40 && !new PartidaMus(1).Reglas.LaReal && new PartidaMus(1, 30).Limite == 30,
            "Por defecto: 40 tantos y sin reglas callejeras; se puede jugar a 30");

        log("== Regla callejera: el pedrete ==");
        int[] pedrete = { C("4", "OROS"), C("5", "COPAS"), C("6", "ESPADAS"), C("7", "BASTOS") };
        int[][] manosPedrete =
        {
            pedrete,
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("SOTA", "OROS"), C("AS", "OROS") },
            new[] { C("4", "COPAS"), C("5", "OROS"), C("6", "OROS"), C("6", "COPAS") },
            new[] { C("CABALLO", "OROS"), C("CABALLO", "COPAS"), C("7", "OROS"), C("AS", "COPAS") }
        };
        Comprobar(log, PartidaMus.EsPedrete(pedrete) && !PartidaMus.EsPedrete(manosPedrete[2]) && !PartidaMus.EsPedrete(manosPedrete[1]),
            "4-5-6-7 de cualquier palo es pedrete; 4-5-6-6 no");

        PartidaMus sinPedrete = new(3);
        sinPedrete.IniciarPartida();
        sinPedrete.PrepararManosFijas(manosPedrete);
        Comprobar(log, !sinPedrete.AccionesLegales(0).Contains(AccionMus.Pedrete) && !sinPedrete.Aplicar(0, AccionMus.Pedrete),
            "Sin la regla activada no se puede cantar pedrete");

        PartidaMus pp = new(3, new ReglasPartidaMus { Pedrete = true });
        pp.IniciarPartida();
        pp.PrepararManosFijas(manosPedrete);
        Comprobar(log, pp.AccionesLegales(0).Contains(AccionMus.Pedrete), "Con la regla, quien tiene pedrete puede cantarlo en su turno de mus");
        Comprobar(log, !pp.Aplicar(1, AccionMus.Pedrete), "No se puede cantar fuera de turno ni sin tener pedrete");
        Comprobar(log, pp.Aplicar(0, AccionMus.Pedrete), "El jugador 0 canta pedrete");
        int[] nuevasPedrete = pp.CartasDe(0);
        bool todasNuevas = true;
        foreach (int c in nuevasPedrete) if (Array.IndexOf(pedrete, c) >= 0) todasNuevas = false;
        Comprobar(log, pp.Puntos(0) == 1 && pp.Puntos(1) == 0 && todasNuevas && SinDuplicados(pp),
            "Pedrete: 1 tanto al momento para su pareja y cuatro cartas nuevas");
        Comprobar(log, pp.Fase == FaseMus.Mus && pp.JugadorActual == 0 && pp.AccionesLegales(0).Contains(AccionMus.Mus),
            "Tras el pedrete sigue su turno de mus con las cartas nuevas");
        Comprobar(log, SumaLance(pp, 0, 0, TipoConceptoMus.Pedrete) == 1, "El pedrete aparece en el desglose del tanteo");

        PartidaMus ppTarde = new(3, new ReglasPartidaMus { Pedrete = true });
        ppTarde.IniciarPartida();
        ppTarde.PrepararManosFijas(manosPedrete);
        ppTarde.Aplicar(0, AccionMus.NoHayMus);
        Comprobar(log, !ppTarde.Aplicar(0, AccionMus.Pedrete) && ppTarde.Puntos(0) == 0,
            "Fuera de la fase de mus ya no se puede cantar: se queda con el pedrete");

        // Partidas aleatorias con todas las reglas callejeras: sin bloqueos y con el desglose cuadrado.
        bool callejerasOk = true;
        int pedretesCantados = 0;
        for (int s = 0; s < 500 && callejerasOk; s++)
        {
            PartidaMus pk = new(70000 + s, new ReglasPartidaMus { LaReal = true, Pedrete = true }, 4);
            Random azarK = new(s);
            pk.IniciarPartida();
            int pasosK = 0;
            while (!pk.PartidaTerminada && pasosK++ < 20000)
            {
                if (pk.Fase == FaseMus.FinMano)
                {
                    int s0 = 0, s1 = 0;
                    foreach (ConceptoTanteoMus c in pk.Desglose) { if (c.Pareja == 0) s0 += c.Tantos; else s1 += c.Tantos; }
                    if (s0 != pk.PuntosGanadosEnMano(0) || s1 != pk.PuntosGanadosEnMano(1)) callejerasOk = false;
                    pk.SiguienteMano();
                    continue;
                }
                List<AccionMus> lk = pk.AccionesLegales(pk.JugadorActual);
                AccionMus ak = lk[azarK.Next(lk.Count)];
                if (ak.Tipo == TipoAccionMus.Pedrete) pedretesCantados++;
                if (!pk.Aplicar(pk.JugadorActual, ak) || !SinDuplicados(pk)) callejerasOk = false;
            }
            if (!pk.PartidaTerminada) callejerasOk = false;
        }
        Comprobar(log, callejerasOk && pedretesCantados > 0,
            "500 partidas aleatorias con la Real y el pedrete terminan bien (" + pedretesCantados + " pedretes)");

        log("== Partidas a varios juegos ==");
        PartidaMus serie = new(3, new ReglasPartidaMus { JuegosParaGanar = 2 });
        serie.IniciarPartida();
        serie.PrepararManosFijas(new[]
        {
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") }
        });
        serie.Aplicar(0, AccionMus.NoHayMus);
        serie.Aplicar(0, AccionMus.Ordago);
        serie.Aplicar(1, AccionMus.Quiero);
        Comprobar(log, !serie.PartidaTerminada && serie.Fase == FaseMus.FinMano && serie.JuegoRecienTerminado &&
                       serie.JuegosGanados(0) == 1 && serie.JuegosGanados(1) == 0 && serie.ParejaGanadoraUltimoJuego == 0,
            "Al mejor de 3: un ordago ganado da un juego, pero la partida sigue");
        int manoAntes = serie.Mano;
        serie.SiguienteMano();
        Comprobar(log, serie.Puntos(0) == 0 && serie.Puntos(1) == 0 && serie.Fase == FaseMus.Mus && !serie.JuegoRecienTerminado &&
                       serie.Mano == (manoAntes + 1) % 4,
            "El juego siguiente empieza 0-0 y la mano sigue rotando");

        bool seriesOk = true;
        int juegosIntermedios = 0;
        for (int s = 0; s < 300 && seriesOk; s++)
        {
            PartidaMus ps3 = new(80000 + s, new ReglasPartidaMus { Limite = 10, JuegosParaGanar = 2 }, 4);
            Random azarS = new(s);
            ps3.IniciarPartida();
            int pasosS = 0;
            while (!ps3.PartidaTerminada && pasosS++ < 40000)
            {
                if (ps3.Fase == FaseMus.FinMano)
                {
                    bool nuevoJuego = ps3.JuegoRecienTerminado;
                    if (nuevoJuego)
                    {
                        juegosIntermedios++;
                        if (!ps3.VictoriaPorOrdago && Math.Max(ps3.Puntos(0), ps3.Puntos(1)) < 10) seriesOk = false;
                    }
                    ps3.SiguienteMano();
                    if (nuevoJuego && ps3.Puntos(0) + ps3.Puntos(1) != 0) seriesOk = false;
                    continue;
                }
                List<AccionMus> ls = ps3.AccionesLegales(ps3.JugadorActual);
                if (!ps3.Aplicar(ps3.JugadorActual, ls[azarS.Next(ls.Count)])) seriesOk = false;
            }
            int g = ps3.ParejaGanadora;
            if (!ps3.PartidaTerminada || g < 0 || ps3.JuegosGanados(g) != 2 || ps3.JuegosGanados(1 - g) > 1)
                seriesOk = false;
        }
        Comprobar(log, seriesOk && juegosIntermedios > 0,
            "300 partidas al mejor de 3 (a 10 tantos): gana quien llega a 2 juegos (" + juegosIntermedios + " juegos intermedios)");

        log("== Senales ==");
        PartidaMus sn = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        Comprobar(log, sn.HacerSenal(0, TipoSenalMus.DosReyes), "Jugador 0 puede senalar dos reyes");
        Comprobar(log, !sn.HacerSenal(0, TipoSenalMus.DosAses), "Jugador 0 no puede senalar dos ases sin tenerlos");
        Comprobar(log, sn.Observar(2).SenalesRecibidas.Contains(TipoSenalMus.DosReyes), "El companero (2) recibe la sena");
        int[] tresReyes = { C("REY", "OROS"), C("3", "COPAS"), C("REY", "ESPADAS"), C("4", "OROS") };
        int[] ciego = { C("4", "OROS"), C("5", "COPAS"), C("6", "ESPADAS"), C("SOTA", "OROS") };
        Comprobar(log, PartidaMus.CumpleSenal(tresReyes, CartasMus.Evaluar(tresReyes), TipoSenalMus.TresReyes), "REY, 3 y REY permiten la sena de tres reyes");
        Comprobar(log, !PartidaMus.CumpleSenal(tresReyes, CartasMus.Evaluar(tresReyes), TipoSenalMus.Ciego), "Con tres reyes no se puede decir ciego");
        Comprobar(log, PartidaMus.CumpleSenal(ciego, CartasMus.Evaluar(ciego), TipoSenalMus.Ciego), "4-5-6-SOTA sin pares ni juego permite la sena de ciego");
        Comprobar(log, sn.Observar(1).SenalesRecibidas.Count == 0 && sn.Observar(3).SenalesRecibidas.Count == 0, "Los rivales no reciben la sena");

        PartidaMus mi = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        mi.SenasRequierenMirada = true;
        mi.Mirar(0, 2);
        mi.Mirar(2, PartidaMus.MiraCartas);
        mi.Mirar(1, 0);
        mi.Mirar(3, PartidaMus.MiraCartas);
        bool hecha = mi.HacerSenal(0, TipoSenalMus.DosReyes);
        Comprobar(log, !hecha && mi.Observar(2).SenalesRecibidas.Count == 0 && mi.Observar(1).SenalesPilladas.Count == 0,
            "Con la mirada: si no os mirais los dos, no hay sena (ni nadie la pilla)");
        mi.Mirar(2, 0);
        mi.Mirar(1, 3);
        hecha = mi.HacerSenal(0, TipoSenalMus.DosReyes);
        Comprobar(log, hecha && mi.Observar(2).SenalesRecibidas.Contains(TipoSenalMus.DosReyes), "Si os mirais los dos, la sena le llega a tu companero");
        Comprobar(log, mi.Observar(1).SenalesPilladas.Count == 1 && mi.Observar(3).SenalesPilladas.Count == 0,
            "El rival con la vista en la mesa la pilla (aunque mire a otro); el que mira sus cartas, no");

        PartidaMus mi2 = ManoFija(
            new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("4", "OROS") },
            new[] { C("AS", "OROS"), C("AS", "COPAS"), C("5", "OROS"), C("6", "OROS") },
            new[] { C("SOTA", "OROS"), C("7", "OROS"), C("5", "COPAS"), C("6", "COPAS") },
            new[] { C("4", "COPAS"), C("7", "COPAS"), C("SOTA", "COPAS"), C("CABALLO", "COPAS") });
        mi2.SenasRequierenMirada = true;
        mi2.Mirar(0, 2);
        mi2.Mirar(2, 0);
        mi2.Mirar(1, PartidaMus.MiraCartas);
        mi2.Mirar(3, PartidaMus.MiraCartas);
        mi2.HacerSenal(0, TipoSenalMus.DosReyes);
        Comprobar(log, mi2.Observar(2).SenalesRecibidas.Contains(TipoSenalMus.DosReyes) &&
                       mi2.Observar(1).SenalesPilladas.Count == 0 && mi2.Observar(3).SenalesPilladas.Count == 0,
            "Con los dos rivales mirando sus cartas, la sena pasa sin que nadie la pille");

        log("== Partidas completas aleatorias ==");
        SimuladorMus sim = new();
        int abortadas = 0, invalidas = 0, malCerradas = 0;
        Stopwatch reloj = Stopwatch.StartNew();
        for (int i = 0; i < 2000; i++)
        {
            IBotMus[] bots = { new BotAleatorioMus(), new BotAleatorioMus(), new BotAleatorioMus(), new BotAleatorioMus() };
            ResultadoPartidaMus r = sim.JugarPartida(bots, i, i);
            if (r.Abortada) abortadas++;
            invalidas += r.AccionesInvalidas;
            bool cierreCorrecto = r.PorOrdago || r.Puntos0 >= 40 || r.Puntos1 >= 40;
            if (!cierreCorrecto || r.ParejaGanadora < 0) malCerradas++;
        }
        Comprobar(log, abortadas == 0, "2000 partidas aleatorias sin abortar");
        Comprobar(log, invalidas == 0, "Ninguna accion legal rechazada por las reglas");
        Comprobar(log, malCerradas == 0, "Todas terminan por 40 tantos u ordago");
        log("  (" + reloj.ElapsedMilliseconds + " ms)");

        log("== Desglose del tanteo ==");
        bool desgloseCuadra = true;
        int manosRevisadas = 0;
        for (int s = 0; s < 300; s++)
        {
            PartidaMus pd = new(9000 + s, 40, 4);
            Random azarD = new(s);
            pd.IniciarPartida();
            int pasosD = 0;
            while (!pd.PartidaTerminada && pasosD++ < 20000)
            {
                if (pd.Fase == FaseMus.FinMano)
                {
                    int suma0 = 0, suma1 = 0;
                    foreach (ConceptoTanteoMus c in pd.Desglose)
                    {
                        if (c.Pareja == 0) suma0 += c.Tantos; else suma1 += c.Tantos;
                    }
                    if (suma0 != pd.PuntosGanadosEnMano(0) || suma1 != pd.PuntosGanadosEnMano(1))
                        desgloseCuadra = false;
                    manosRevisadas++;
                    pd.SiguienteMano();
                    continue;
                }
                List<AccionMus> legalesD = pd.AccionesLegales(pd.JugadorActual);
                pd.Aplicar(pd.JugadorActual, legalesD[azarD.Next(legalesD.Count)]);
            }
        }
        Comprobar(log, desgloseCuadra && manosRevisadas > 0, "El desglose suma exactamente los tantos de la mano (" + manosRevisadas + " manos)");

        log("== Invariantes paso a paso ==");
        bool invariantes = true;
        for (int s = 0; s < 300 && invariantes; s++)
        {
            PartidaMus pv = new(5000 + s, 40, 4);
            Random azar = new(s);
            pv.IniciarPartida();
            int pasos = 0;
            while (!pv.PartidaTerminada && pasos++ < 20000)
            {
                if (pv.Fase == FaseMus.FinMano) { pv.SiguienteMano(); continue; }
                if (!SinDuplicados(pv)) { invariantes = false; break; }
                for (int j = 0; j < 4; j++)
                {
                    if (j != pv.JugadorActual && pv.AccionesLegales(j).Count > 0) { invariantes = false; break; }
                }
                List<AccionMus> legales = pv.AccionesLegales(pv.JugadorActual);
                if (!pv.Aplicar(pv.JugadorActual, legales[azar.Next(legales.Count)])) { invariantes = false; break; }
            }
        }
        Comprobar(log, invariantes, "Sin cartas duplicadas y solo el jugador con turno tiene acciones");

        log("== Bot probabilista ==");
        PruebasProbabilista(log);

        log("== Freno de ordagos ==");
        PruebasFrenoOrdagos(log);

        PruebasManas(log);

        log("== Registro para el estudio ==");
        PruebasRegistroEstudio(log);

        log("== Envíos del estudio ==");
        PruebasEnvios(log);

        log("== Imitador ==");
        PruebasImitador(log);

        log("");
        log(fallos == 0 ? "TODAS LAS PRUEBAS SUPERADAS" : fallos + " PRUEBAS FALLIDAS");
        return fallos == 0 ? 0 : 1;
    }

    private static PartidaMus ManoFija(int[] j0, int[] j1, int[] j2, int[] j3)
    {
        PartidaMus p = new(3);
        p.IniciarPartida();
        p.PrepararManosFijas(new[] { j0, j1, j2, j3 });
        p.Aplicar(0, AccionMus.NoHayMus);
        return p;
    }

    // Todos pasan hasta que cambia el lance.
    private static void PasarLance(PartidaMus p)
    {
        FaseMus fase = p.Fase;
        int seguridad = 0;
        while (p.Fase == fase && PartidaMus.EsLance(fase) && seguridad++ < 8)
            p.Aplicar(p.JugadorActual, AccionMus.Pasar);
    }

    private static int SumaLance(PartidaMus p, int lance, int pareja, TipoConceptoMus tipo)
    {
        int suma = 0;
        foreach (ConceptoTanteoMus c in p.Desglose)
            if (c.Lance == lance && c.Pareja == pareja && c.Tipo == tipo)
                suma += c.Tantos;
        return suma;
    }

    private static bool SinDuplicados(PartidaMus p)
    {
        HashSet<int> cartas = new();
        for (int j = 0; j < 4; j++)
            foreach (int c in p.CartasDe(j))
                if (!cartas.Add(c))
                    return false;
        return true;
    }
}
