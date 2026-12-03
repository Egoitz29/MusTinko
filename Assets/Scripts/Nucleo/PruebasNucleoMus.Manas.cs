using System;
using System.Collections.Generic;

// Pruebas del modo Mañas (Docs/ModoManas.md).
public static partial class PruebasNucleoMus
{
    private static readonly int[][] ManosCorona =
    {
        new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("AS", "OROS") },
        new[] { C("REY", "ESPADAS"), C("REY", "BASTOS"), C("CABALLO", "COPAS"), C("SOTA", "OROS") },
        new[] { C("4", "OROS"), C("5", "OROS"), C("6", "OROS"), C("7", "OROS") },
        new[] { C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS"), C("7", "COPAS") }
    };

    private static readonly int[][] ManosPitos =
    {
        new[] { C("4", "OROS"), C("AS", "OROS"), C("5", "OROS"), C("REY", "OROS") },
        new[] { C("AS", "COPAS"), C("AS", "ESPADAS"), C("7", "COPAS"), C("SOTA", "OROS") },
        new[] { C("REY", "COPAS"), C("REY", "ESPADAS"), C("CABALLO", "OROS"), C("CABALLO", "COPAS") },
        new[] { C("SOTA", "COPAS"), C("SOTA", "ESPADAS"), C("CABALLO", "ESPADAS"), C("REY", "BASTOS") }
    };

    // J0: medias de reyes y 31. Nadie mas tiene pares ni juego.
    private static readonly int[][] ManosMedias31 =
    {
        new[] { C("REY", "OROS"), C("REY", "COPAS"), C("REY", "ESPADAS"), C("AS", "OROS") },
        new[] { C("AS", "COPAS"), C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS") },
        new[] { C("5", "OROS"), C("6", "OROS"), C("7", "ESPADAS"), C("SOTA", "ESPADAS") },
        new[] { C("AS", "BASTOS"), C("4", "BASTOS"), C("5", "BASTOS"), C("6", "BASTOS") }
    };

    // J0 y J1 empatan a Grande.
    private static readonly int[][] ManosEmpate =
    {
        new[] { C("REY", "OROS"), C("REY", "COPAS"), C("CABALLO", "OROS"), C("SOTA", "OROS") },
        new[] { C("REY", "ESPADAS"), C("REY", "BASTOS"), C("CABALLO", "COPAS"), C("SOTA", "COPAS") },
        new[] { C("4", "OROS"), C("5", "OROS"), C("6", "OROS"), C("7", "OROS") },
        new[] { C("4", "COPAS"), C("5", "COPAS"), C("6", "COPAS"), C("7", "COPAS") }
    };

    // Partida con mañas sin Feria (Opciones = 0), manos fijas y mus cortado por J0: empieza la Grande.
    private static PartidaMus PartidaManas(int[][] manos, Action<PartidaMus> conceder, ConfigManasMus config = null)
    {
        PartidaMus p = new(3, new ReglasPartidaMus { Manas = config ?? new ConfigManasMus { Opciones = 0 } });
        p.IniciarPartida();
        p.PrepararManosFijas(manos);
        conceder?.Invoke(p);
        p.Aplicar(0, AccionMus.NoHayMus);
        return p;
    }

    private static void PasarTodo(PartidaMus p)
    {
        int seguridad = 0;
        while (PartidaMus.EsLance(p.Fase) && seguridad++ < 40)
            p.Aplicar(p.JugadorActual, AccionMus.Pasar);
    }

    // Todos dicen "no quiero" (o pasan) hasta que se cierra el lance en curso.
    private static void NoQuererLance(PartidaMus p)
    {
        FaseMus fase = p.Fase;
        int seguridad = 0;
        while (p.Fase == fase && seguridad++ < 10)
        {
            List<AccionMus> legales = p.AccionesLegales(p.JugadorActual);
            p.Aplicar(p.JugadorActual, legales.Contains(AccionMus.NoQuiero) ? AccionMus.NoQuiero : AccionMus.Pasar);
        }
    }

    private static int SumaMana(PartidaMus p, int pareja, int lance = -2)
    {
        int suma = 0;
        foreach (ConceptoTanteoMus c in p.Desglose)
            if (c.Tipo == TipoConceptoMus.Mana && c.Pareja == pareja && (lance == -2 || c.Lance == lance))
                suma += c.Tantos;
        return suma;
    }

    private static void ElegirTodos(PartidaMus p, AccionMus eleccionJ0)
    {
        p.Aplicar(p.JugadorActual, eleccionJ0);
        while (p.Fase == FaseMus.Feria)
            p.Aplicar(p.JugadorActual, AccionMus.ElegirMana(IdMana.Ninguna));
    }

    private static void PruebasManas(Action<string> log)
    {
        log("== Mañas: Feria ==");
        PartidaMus normal = new(77);
        PartidaMus conManas = new(77, new ReglasPartidaMus { Manas = new ConfigManasMus() });
        normal.IniciarPartida();
        conManas.IniciarPartida();
        bool mismasCartas = true;
        for (int j = 0; j < 4; j++)
            for (int c = 0; c < 4; c++)
                mismasCartas &= normal.Carta(j, c) == conManas.Carta(j, c);
        Comprobar(log, mismasCartas, "Con la misma semilla se reparten las mismas cartas con y sin mañas");
        Comprobar(log, normal.Fase == FaseMus.Mus && normal.Observar(0).Manas == null, "Sin mañas no hay Feria ni datos de mañas");
        Comprobar(log, conManas.Fase == FaseMus.Feria && conManas.JugadorActual == 0, "Con mañas, tras repartir empieza la Feria hablando la mano");

        bool opcionesBien = true;
        for (int j = 0; j < 4; j++)
        {
            IReadOnlyList<IdMana> op = conManas.OpcionesFeria(j);
            opcionesBien &= op.Count == 3 && new HashSet<IdMana>(op).Count == 3 && !((List<IdMana>)op).Contains(IdMana.Ninguna);
        }
        Comprobar(log, opcionesBien, "Cada jugador ve 3 mañas distintas");
        Comprobar(log, conManas.AccionesLegales(0).Contains(AccionMus.ElegirMana(IdMana.Ninguna)), "En la Feria se puede no coger nada");

        IdMana noOfrecida = IdMana.Ninguna;
        foreach (IdMana id in CatalogoManasMus.Elegibles())
            if (!((List<IdMana>)conManas.OpcionesFeria(0)).Contains(id) && CatalogoManasMus.Definicion(id).Objetivo == ObjetivoMana.Ninguno)
                noOfrecida = id;
        Comprobar(log, !conManas.Aplicar(0, AccionMus.ElegirMana(noOfrecida)), "No se puede coger una maña que no te han ofrecido");

        PartidaMus pf = new(5, new ReglasPartidaMus { Manas = new ConfigManasMus() });
        pf.IniciarPartida();
        pf.ForzarOpcionesFeria(0, IdMana.Espia, IdMana.Corona, IdMana.Pitos);
        pf.Aplicar(0, AccionMus.ElegirMana(IdMana.Espia, 1));
        Comprobar(log, pf.Observar(1).Manas.EnMesa.Count == 0 && pf.Observar(1).Manas.Opciones.Count == 3,
            "Lo elegido en la Feria es secreto hasta que eligen los cuatro");
        while (pf.Fase == FaseMus.Feria)
            pf.Aplicar(pf.JugadorActual, AccionMus.ElegirMana(IdMana.Ninguna));
        ObservacionManasMus o0 = pf.Observar(0).Manas;
        Comprobar(log, pf.Fase == FaseMus.Mus && pf.Observar(3).Manas.Tiene(0, IdMana.Espia),
            "Al acabar la Feria se pasa al mus y todos ven la maña elegida");
        Comprobar(log, o0.CartasVistas.Count == 1 && o0.CartasVistas[0].Jugador == 1 &&
                       Array.IndexOf(pf.CartasDe(1), o0.CartasVistas[0].Carta) >= 0 && pf.Observar(2).Manas.CartasVistas.Count == 0,
            "Espía: ves una carta del rival elegido (y solo tú)");

        PartidaMus pe = new(5, new ReglasPartidaMus { Manas = new ConfigManasMus() });
        pe.IniciarPartida();
        pe.ConcederMana(1, IdMana.Escudo);
        pe.ForzarOpcionesFeria(0, IdMana.Espia, IdMana.Corona, IdMana.Pitos);
        ElegirTodos(pe, AccionMus.ElegirMana(IdMana.Espia, 1));
        Comprobar(log, pe.Observar(0).Manas.CartasVistas.Count == 0 && pe.ManaGuardada(1) == IdMana.Ninguna,
            "Escudo: anula el Espía y se gasta");

        PartidaMus pi = new(9, new ReglasPartidaMus { Manas = new ConfigManasMus() });
        pi.IniciarPartida();
        pi.ForzarOpcionesFeria(0, IdMana.Intercambio, IdMana.Corona, IdMana.Pitos);
        int[] antes0 = pi.CartasDe(0), antes2 = pi.CartasDe(2);
        ElegirTodos(pi, AccionMus.ElegirMana(IdMana.Intercambio));
        bool turnoBien = pi.Fase == FaseMus.Intercambio && pi.JugadorActual == 0;
        pi.Aplicar(0, AccionMus.DarCarta(1));
        turnoBien &= pi.JugadorActual == 2;
        pi.Aplicar(2, AccionMus.DarCarta(3));
        Comprobar(log, turnoBien && pi.Fase == FaseMus.Mus && pi.CartasDe(0)[1] == antes2[3] && pi.CartasDe(2)[3] == antes0[1] && SinDuplicados(pi),
            "Intercambio: tú y tu compañero os pasáis una carta antes del mus");

        ObservacionManasMus empaquetada = ObservacionManasMus.Desempaquetar(pf.Observar(0).Manas.Empaquetar());
        Comprobar(log, empaquetada.EnMesa.Count == 1 && empaquetada.EnMesa[0].Id == IdMana.Espia && empaquetada.EnMesa[0].Objetivo == 1 &&
                       empaquetada.CartasVistas.Count == 1 && empaquetada.CartasVistas[0].Carta == o0.CartasVistas[0].Carta,
            "Las mañas se empaquetan para la red y se recuperan igual");

        log("== Mañas: lances ==");
        PartidaMus p = PartidaManas(ManosCorona, null);
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 1, TipoConceptoMus.EnPaso) == 1, "Sin Corona, la sota de J1 gana la Grande al as de J0");
        p = PartidaManas(ManosCorona, x => x.ConcederMana(0, IdMana.Corona));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 0, TipoConceptoMus.EnPaso) == 1, "Corona: el as de J0 cuenta como caballo y gana la Grande");

        p = PartidaManas(ManosPitos, null);
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 1, 1, TipoConceptoMus.EnPaso) == 1, "Sin Pitos, los dos ases de J1 ganan la Chica");
        p = PartidaManas(ManosPitos, x => x.ConcederMana(0, IdMana.Pitos));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 1, 0, TipoConceptoMus.EnPaso) == 1, "Pitos: el cuatro de J0 cuenta como as y gana la Chica");

        p = PartidaManas(ManosMedias31, x => x.ConcederMana(0, IdMana.MediasCaras));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 2, 0, TipoConceptoMus.Pares) == 2 && SumaMana(p, 0, 2) == 1 && SumaMana(p, 0, 3) == 0,
            "Medias Caras: las medias cobran 2 + 1");
        p = PartidaManas(ManosMedias31, x => x.ConcederMana(0, IdMana.LaBendita));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 3, 0, TipoConceptoMus.Juego) == 3 && SumaMana(p, 0, 3) == 1 && SumaMana(p, 0, 2) == 0,
            "La Bendita: el 31 cobra 3 + 1");
        p = PartidaManas(ManosMedias31, x => { x.ConcederMana(0, IdMana.MediasCaras); x.ConcederMana(0, IdMana.LaBendita); },
            new ConfigManasMus { Opciones = 0, TopeExtraPorMano = 1 });
        PasarTodo(p);
        Comprobar(log, SumaMana(p, 0) == 1, "Tope: las mañas no dan más tantos extra por mano que el tope");

        p = PartidaManas(ManosEmpate, null);
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 0, TipoConceptoMus.EnPaso) == 1, "Sin Mano Prestada, el empate a Grande es para la mano (J0)");
        p = PartidaManas(ManosEmpate, x => x.ConcederMana(1, IdMana.ManoPrestada));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 1, TipoConceptoMus.EnPaso) == 1, "Mano Prestada: J1 gana el empate a Grande");

        p = PartidaManas(ManosCorona, x => x.ConcederMana(2, IdMana.LanceGordo, 0));
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 1, TipoConceptoMus.EnPaso) == 1 && SumaMana(p, 1, 0) == 1 && SumaMana(p, 0) == 0,
            "Lance Gordo (de cualquiera) dobla la Grande en paso para quien la gana");
        p = PartidaManas(ManosCorona, x => x.ConcederMana(2, IdMana.LanceGordo, 0));
        p.Aplicar(0, AccionMus.Envidar(2));
        Comprobar(log, !p.AccionesLegales(p.JugadorActual).Contains(AccionMus.QuieroRedoble), "Sin Redoble guardado no se puede redoblar");
        p.Aplicar(p.JugadorActual, AccionMus.Quiero);
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 1, TipoConceptoMus.Querido) == 4, "Lance Gordo dobla el envite querido (2 -> 4)");

        p = PartidaManas(ManosCorona, x => x.ConcederMana(1, IdMana.Redoble));
        p.Aplicar(0, AccionMus.Envidar(2));
        int responde = p.JugadorActual;
        bool puede = p.AccionesLegales(responde).Contains(AccionMus.QuieroRedoble);
        bool redoblado = responde == 1 ? p.Aplicar(1, AccionMus.QuieroRedoble) : false;
        PasarTodo(p);
        Comprobar(log, puede && redoblado && SumaLance(p, 0, 1, TipoConceptoMus.Querido) == 4 && p.ManaGuardada(1) == IdMana.Ninguna,
            "Redoble: quiero y redoblo dobla el envite y se gasta");

        p = PartidaManas(ManosCorona, x => x.ConcederMana(0, IdMana.DejeCaro));
        p.Aplicar(0, AccionMus.Envidar(2));
        NoQuererLance(p);
        p.Aplicar(p.JugadorActual, AccionMus.Envidar(2));
        bool envidoChica = p.Fase == FaseMus.Chica;
        NoQuererLance(p);
        PasarTodo(p);
        Comprobar(log, SumaLance(p, 0, 0, TipoConceptoMus.NoQuerido) == 1 && SumaMana(p, 0, 0) == 1 && envidoChica && SumaMana(p, 0, 1) == 0,
            "Deje Caro: +1 cuando no quieren tu envite, una vez por mano");

        PartidaMus po = new(13, new ReglasPartidaMus { Manas = new ConfigManasMus { Opciones = 0 } });
        po.IniciarPartida();
        po.ConcederMana(0, IdMana.OjoDeHalcon);
        for (int j = 0; j < 4; j++) po.Aplicar(j, AccionMus.Mus);
        List<int> vista = po.Observar(0).Manas.CartasMazoVistas;
        bool otrosNoVen = po.Observar(1).Manas.CartasMazoVistas.Count == 0;
        po.Aplicar(0, AccionMus.Descartar(0b0001));
        Comprobar(log, vista.Count == 1 && otrosNoVen && po.CartasDe(0)[0] == vista[0],
            "Ojo de Halcón: en tu descarte ves la carta que te va a llegar");

        log("== Mañas: partidas enteras ==");
        bool cuadra = true, sinDuplicados = true, termina = true, topeBien = true, ofertasBien = true, reinicioBien = true;
        int manos = 0;
        for (int s = 0; s < 300; s++)
        {
            PartidaMus pa = new(5000 + s, new ReglasPartidaMus { Manas = new ConfigManasMus(), JuegosParaGanar = 2 }, 4);
            Random az = new(s);
            pa.IniciarPartida();
            int pasos = 0;
            while (!pa.PartidaTerminada && pasos++ < 20000)
            {
                if (pa.Fase == FaseMus.FinMano)
                {
                    int s0 = 0, s1 = 0;
                    foreach (ConceptoTanteoMus c in pa.Desglose)
                        if (c.Pareja == 0) s0 += c.Tantos; else s1 += c.Tantos;
                    if (s0 != pa.PuntosGanadosEnMano(0) || s1 != pa.PuntosGanadosEnMano(1)) cuadra = false;
                    if (SumaMana(pa, 0) > 4 || SumaMana(pa, 1) > 4) topeBien = false;
                    bool nuevoJuego = pa.JuegoRecienTerminado;
                    manos++;
                    pa.SiguienteMano();
                    if (nuevoJuego)
                        for (int j = 0; j < 4; j++)
                            reinicioBien &= pa.ManasPermanentes(j).Count == 0 && pa.ManaGuardada(j) == IdMana.Ninguna;
                    continue;
                }

                if (pa.Fase == FaseMus.Feria)
                    for (int j = 0; j < 4; j++)
                        foreach (IdMana id in pa.OpcionesFeria(j))
                            ofertasBien &= pa.ManaGuardada(j) != id && !((List<ManaActivaMus>)pa.ManasPermanentes(j)).Exists(m => m.Id == id);

                List<AccionMus> legales = pa.AccionesLegales(pa.JugadorActual);
                if (legales.Count == 0 || !pa.Aplicar(pa.JugadorActual, legales[az.Next(legales.Count)])) { termina = false; break; }
                sinDuplicados &= SinDuplicados(pa);
            }
            termina &= pa.PartidaTerminada;
        }
        Comprobar(log, termina, "300 partidas al azar con mañas terminan sin atascarse (" + manos + " manos)");
        Comprobar(log, cuadra, "Con mañas el desglose sigue sumando exactamente los tantos de cada mano");
        Comprobar(log, topeBien, "Ninguna pareja cobra más de 4 tantos extra de mañas en una mano");
        Comprobar(log, sinDuplicados, "Con mañas (Intercambio incluido) nunca hay cartas repetidas");
        Comprobar(log, ofertasBien, "No te ofrecen la permanente que ya tienes ni la guardada que llevas");
        Comprobar(log, reinicioBien, "Al empezar un juego nuevo se pierden las permanentes y las guardadas");

        SimuladorMus sim = new() { Manas = new ConfigManasMus() };
        int invalidas = 0, abortadas = 0;
        for (int s = 0; s < 100; s++)
        {
            IBotMus[] bots = { new BotReglasMus("A", ParametrosBotMus.Equilibrado()), new BotReglasMus("B", ParametrosBotMus.Agresivo()),
                               new BotReglasMus("C", ParametrosBotMus.Equilibrado()), new BotReglasMus("D", ParametrosBotMus.Agresivo()) };
            ResultadoPartidaMus r = sim.JugarPartida(bots, 700 + s);
            invalidas += r.AccionesInvalidas;
            if (r.Abortada) abortadas++;
        }
        Comprobar(log, invalidas == 0 && abortadas == 0, "Los bots juegan con mañas sin jugadas inválidas (100 partidas)");
    }
}
