using System;
using System.Collections.Generic;

// Modo Mañas (Docs/ModoManas.md). Con Reglas.Manas == null nada de esto se usa y la partida
// es exactamente el mus de siempre.
public partial class PartidaMus
{
    private readonly Random azarManas;

    private readonly List<IdMana>[] opcionesFeria = NuevasListas<IdMana>();
    private readonly List<IdMana>[] opcionesForzadas = new List<IdMana>[Jugadores];
    private readonly ManaActivaMus[] eleccionFeria = new ManaActivaMus[Jugadores];
    private readonly bool[] yaEligio = new bool[Jugadores];
    private int turnoFeria = -1;
    private int eleccionesFeria;

    private readonly List<ManaActivaMus>[] manasMano = NuevasListas<ManaActivaMus>();
    private readonly List<ManaActivaMus>[] manasPermanentes = NuevasListas<ManaActivaMus>();
    private readonly ManaActivaMus[] manaGuardada = new ManaActivaMus[Jugadores];
    private readonly List<CartaVistaMus>[] cartasVistas = NuevasListas<CartaVistaMus>();

    // Intercambio: cola de jugadores que lo han elegido; se resuelven de uno en uno.
    private readonly List<int> colaIntercambio = new();
    private int pasoIntercambio;          // 0 = da carta el dueno, 1 = da carta el companero
    private int cartaIntercambioDueno;

    private readonly bool[] redobleEnLance = new bool[4];
    private int envidanteLance = -1;

    // Tantos extra dados por manas en el recuento de la mano en curso (para el tope).
    private readonly int[] extraManas = new int[2];
    private readonly bool[] dejeCaroUsado = new bool[Jugadores];

    public bool ManasActivas => Reglas.Manas != null;
    private ConfigManasMus ConfigManas => Reglas.Manas;

    private static List<T>[] NuevasListas<T>()
    {
        List<T>[] listas = new List<T>[Jugadores];

        for (int i = 0; i < Jugadores; i++)
            listas[i] = new List<T>();

        return listas;
    }

    // ---------- Consultas publicas ----------

    public IReadOnlyList<IdMana> OpcionesFeria(int jugador) => opcionesFeria[jugador];
    public IReadOnlyList<ManaActivaMus> ManasDeMano(int jugador) => manasMano[jugador];
    public IReadOnlyList<ManaActivaMus> ManasPermanentes(int jugador) => manasPermanentes[jugador];
    public IdMana ManaGuardada(int jugador) => manaGuardada[jugador].Id;

    public bool TieneMana(int jugador, IdMana id)
    {
        if (!ManasActivas || jugador < 0 || jugador >= Jugadores)
            return false;

        foreach (ManaActivaMus m in manasMano[jugador])
            if (m.Id == id) return true;

        foreach (ManaActivaMus m in manasPermanentes[jugador])
            if (m.Id == id) return true;

        return false;
    }

    public int DialMana(IdMana id) => ConfigManas != null ? ConfigManas.Dial(id) : CatalogoManasMus.Definicion(id).Dial;

    // ---------- Para pruebas y para el simulador ----------

    // Da una mana a un jugador sin pasar por la Feria (como si la hubiera elegido ahora).
    public void ConcederMana(int jugador, IdMana id, int objetivo = 0)
    {
        if (!ManasActivas || id == IdMana.Ninguna || jugador < 0 || jugador >= Jugadores)
            return;

        Incorporar(new ManaActivaMus(id, jugador, objetivo));
    }

    // Fija las opciones que vera el jugador en la Feria en curso (si aun no ha elegido) o en la siguiente.
    public void ForzarOpcionesFeria(int jugador, params IdMana[] opciones)
    {
        if (Fase == FaseMus.Feria && !yaEligio[jugador])
        {
            opcionesFeria[jugador].Clear();
            opcionesFeria[jugador].AddRange(opciones);
            return;
        }

        opcionesForzadas[jugador] = new List<IdMana>(opciones);
    }

    // ---------- Ciclo de vida ----------

    private void ReiniciarManasJuego()
    {
        for (int j = 0; j < Jugadores; j++)
        {
            manasPermanentes[j].Clear();
            manaGuardada[j] = default;
        }
    }

    private void PrepararManasMano()
    {
        for (int j = 0; j < Jugadores; j++)
        {
            manasMano[j].Clear();
            cartasVistas[j].Clear();
            opcionesFeria[j].Clear();
            eleccionFeria[j] = default;
            yaEligio[j] = false;
            dejeCaroUsado[j] = false;
        }

        colaIntercambio.Clear();
        Array.Clear(redobleEnLance, 0, redobleEnLance.Length);
        envidanteLance = -1;
        turnoFeria = -1;
    }

    // ---------- Feria ----------

    private bool EmpezarFeria()
    {
        if (!ManasActivas || ConfigManas.Opciones <= 0)
            return false;

        for (int j = 0; j < Jugadores; j++)
        {
            if (opcionesForzadas[j] != null)
            {
                opcionesFeria[j].AddRange(opcionesForzadas[j]);
                opcionesForzadas[j] = null;
                continue;
            }

            int pareja = j % 2;
            bool remontada = puntos[1 - pareja] - puntos[pareja] >= ConfigManas.UmbralRemontada;
            SortearOpciones(j, remontada ? ConfigManas.OpcionesRemontada : ConfigManas.Opciones);
        }

        eleccionesFeria = 0;
        turnoFeria = Mano;
        Fase = FaseMus.Feria;
        return true;
    }

    private void SortearOpciones(int jugador, int cuantas)
    {
        List<IdMana> candidatas = new();

        foreach (IdMana id in CatalogoManasMus.Elegibles())
            if (ConfigManas.Permitida(id) && PuedeOfrecerse(jugador, id))
                candidatas.Add(id);

        while (opcionesFeria[jugador].Count < cuantas && candidatas.Count > 0)
        {
            // Primero la rareza (con los pesos de la configuracion, entre las que quedan), luego la mana.
            int total = 0;
            foreach (RarezaMana r in (RarezaMana[])Enum.GetValues(typeof(RarezaMana)))
                if (candidatas.Exists(id => CatalogoManasMus.Definicion(id).Rareza == r))
                    total += Math.Max(0, ConfigManas.Peso(r));

            RarezaMana elegida = RarezaMana.Comun;
            int tirada = total > 0 ? azarManas.Next(total) : 0;

            foreach (RarezaMana r in (RarezaMana[])Enum.GetValues(typeof(RarezaMana)))
            {
                if (!candidatas.Exists(id => CatalogoManasMus.Definicion(id).Rareza == r))
                    continue;

                elegida = r;
                tirada -= Math.Max(0, ConfigManas.Peso(r));

                if (tirada < 0)
                    break;
            }

            List<IdMana> deRareza = candidatas.FindAll(id => CatalogoManasMus.Definicion(id).Rareza == elegida);
            IdMana mana = deRareza[azarManas.Next(deRareza.Count)];
            opcionesFeria[jugador].Add(mana);
            candidatas.Remove(mana);
        }
    }

    // No se ofrece una permanente que ya tienes ni la guardada que ya llevas.
    private bool PuedeOfrecerse(int jugador, IdMana id)
    {
        if (manaGuardada[jugador].Id == id)
            return false;

        foreach (ManaActivaMus m in manasPermanentes[jugador])
            if (m.Id == id)
                return false;

        return true;
    }

    private void AnadirAccionesFeria(List<AccionMus> legales, int jugador)
    {
        if (yaEligio[jugador])
            return;

        legales.Add(AccionMus.ElegirMana(IdMana.Ninguna));

        foreach (IdMana id in opcionesFeria[jugador])
        {
            switch (CatalogoManasMus.Definicion(id).Objetivo)
            {
                case ObjetivoMana.Rival:
                    legales.Add(AccionMus.ElegirMana(id, (jugador + 1) % Jugadores));
                    legales.Add(AccionMus.ElegirMana(id, (jugador + 3) % Jugadores));
                    break;

                case ObjetivoMana.Lance:
                    for (int lance = 0; lance < 4; lance++)
                        legales.Add(AccionMus.ElegirMana(id, lance));
                    break;

                default:
                    legales.Add(AccionMus.ElegirMana(id));
                    break;
            }
        }
    }

    private bool AplicarFeria(int jugador, AccionMus accion)
    {
        if (accion.Tipo != TipoAccionMus.ElegirMana || yaEligio[jugador])
            return false;

        List<AccionMus> legales = new();
        AnadirAccionesFeria(legales, jugador);

        if (!legales.Contains(accion))
            return false;

        // La eleccion no se registra todavia en el historial: es secreta hasta que eligen los cuatro.
        eleccionFeria[jugador] = new ManaActivaMus(ManasMus.Mana(accion), jugador, ManasMus.Objetivo(accion));
        yaEligio[jugador] = true;
        eleccionesFeria++;

        if (eleccionesFeria >= Jugadores)
            ResolverFeria();
        else
            turnoFeria = (turnoFeria + 1) % Jugadores;

        return true;
    }

    private void ResolverFeria()
    {
        turnoFeria = -1;

        for (int paso = 0; paso < Jugadores; paso++)
        {
            int j = (Mano + paso) % Jugadores;
            opcionesFeria[j].Clear();
            ManaActivaMus eleccion = eleccionFeria[j];

            if (eleccion.Id == IdMana.Ninguna)
                continue;

            Registrar(TipoEventoMus.Mana, j, AccionMus.ElegirMana(eleccion.Id, eleccion.Objetivo));
            Incorporar(eleccion);
        }

        if (colaIntercambio.Count > 0)
        {
            Fase = FaseMus.Intercambio;
            pasoIntercambio = 0;
            return;
        }

        EmpezarRondaMus();
    }

    // Pone en juego una mana recien elegida y aplica lo que hace al cogerla.
    private void Incorporar(ManaActivaMus mana)
    {
        int j = mana.Jugador;

        switch (mana.Definicion.Duracion)
        {
            case DuracionMana.Permanente:
                if (manasPermanentes[j].Exists(m => m.Id == mana.Id))
                    return;

                if (manasPermanentes[j].Count >= Math.Max(1, ConfigManas.MaxPermanentes))
                    manasPermanentes[j].RemoveAt(0);   // se suelta la mas antigua

                manasPermanentes[j].Add(mana);
                return;

            case DuracionMana.Guardada:
                manaGuardada[j] = mana;   // sustituye a la que llevara
                return;
        }

        manasMano[j].Add(mana);

        switch (mana.Id)
        {
            case IdMana.Espia:
                Espiar(j, mana.Objetivo);
                break;

            case IdMana.Intercambio:
                colaIntercambio.Add(j);
                break;
        }
    }

    // Si el objetivo lleva Escudo, la mana no hace efecto y el Escudo se gasta.
    private bool Bloqueada(int atacante, int objetivo, IdMana mana)
    {
        if (objetivo < 0 || objetivo >= Jugadores || manaGuardada[objetivo].Id != IdMana.Escudo)
            return false;

        manaGuardada[objetivo] = default;
        Registrar(TipoEventoMus.Mana, atacante, AccionMus.ElegirMana(mana, objetivo), 1);
        Registrar(TipoEventoMus.Mana, objetivo, AccionMus.ElegirMana(IdMana.Escudo), 2);
        return true;
    }

    private void Espiar(int jugador, int objetivo)
    {
        if (objetivo % 2 == jugador % 2 || Bloqueada(jugador, objetivo, IdMana.Espia))
            return;

        List<int> posiciones = new() { 0, 1, 2, 3 };
        int cuantas = Math.Min(CartasPorJugador, Math.Max(1, DialMana(IdMana.Espia)));

        for (int i = 0; i < cuantas; i++)
        {
            int k = azarManas.Next(posiciones.Count);
            cartasVistas[jugador].Add(new CartaVistaMus(objetivo, manos[objetivo, posiciones[k]]));
            posiciones.RemoveAt(k);
        }
    }

    // ---------- Intercambio ----------

    private int JugadorIntercambio
    {
        get
        {
            if (colaIntercambio.Count == 0)
                return -1;

            int dueno = colaIntercambio[0];
            return pasoIntercambio == 0 ? dueno : (dueno + 2) % Jugadores;
        }
    }

    private bool AplicarIntercambio(int jugador, AccionMus accion)
    {
        if (accion.Tipo != TipoAccionMus.DarCarta || accion.Valor < 0 || accion.Valor >= CartasPorJugador)
            return false;

        Registrar(TipoEventoMus.Accion, jugador, accion);

        if (pasoIntercambio == 0)
        {
            cartaIntercambioDueno = accion.Valor;
            pasoIntercambio = 1;
            return true;
        }

        int dueno = colaIntercambio[0];
        int companero = (dueno + 2) % Jugadores;
        int carta = manos[dueno, cartaIntercambioDueno];
        manos[dueno, cartaIntercambioDueno] = manos[companero, accion.Valor];
        manos[companero, accion.Valor] = carta;
        evaluaciones[dueno] = CartasMus.Evaluar(CartasDe(dueno));
        evaluaciones[companero] = CartasMus.Evaluar(CartasDe(companero));

        colaIntercambio.RemoveAt(0);
        pasoIntercambio = 0;

        if (colaIntercambio.Count == 0)
            EmpezarRondaMus();

        return true;
    }

    // ---------- Envites ----------

    private bool PuedeRedoblar(int jugador)
    {
        return ManasActivas && manaGuardada[jugador].Id == IdMana.Redoble &&
               turnos.Motor.Estado == MotorEnvitesMus.EstadoEnvite.PendienteRespuesta;
    }

    private void GastarRedoble(int jugador, int lance)
    {
        manaGuardada[jugador] = default;
        redobleEnLance[lance] = true;
        Registrar(TipoEventoMus.Mana, jugador, AccionMus.ElegirMana(IdMana.Redoble), 2);
    }

    private bool LanceGordoEn(int lance)
    {
        for (int j = 0; j < Jugadores; j++)
            foreach (ManaActivaMus m in manasMano[j])
                if (m.Id == IdMana.LanceGordo && m.Objetivo == lance)
                    return true;

        return false;
    }

    // Lance Gordo y Redoble multiplican el envite querido (no el ordago). Varios Lance Gordo
    // sobre el mismo lance no se suman.
    private int MultiplicadorQuerido(int lance)
    {
        if (!ManasActivas)
            return 1;

        int multiplicador = 1;

        if (LanceGordoEn(lance))
            multiplicador *= Math.Max(1, DialMana(IdMana.LanceGordo));

        if (redobleEnLance[lance])
            multiplicador *= Math.Max(1, DialMana(IdMana.Redoble));

        return multiplicador;
    }

    // ---------- Recuento ----------

    private void EmpezarExtrasManas()
    {
        extraManas[0] = 0;
        extraManas[1] = 0;
    }

    // Tantos extra de una mana, respetando el tope por pareja y mano.
    private void SumarMana(int lance, int pareja, int tantos, int jugador, IdMana mana, ref int ganancia0, ref int ganancia1)
    {
        if (!ManasActivas || pareja < 0 || tantos <= 0)
            return;

        int tope = Math.Max(0, ConfigManas.TopeExtraPorMano);
        tantos = Math.Min(tantos, tope - extraManas[pareja]);

        if (tantos <= 0)
            return;

        extraManas[pareja] += tantos;
        Sumar(new ConceptoTanteoMus(lance, TipoConceptoMus.Mana, pareja, tantos, jugador, mana), ref ganancia0, ref ganancia1);
    }

    private void ExtraLanceGordo(int lance, int pareja, int tantosBase, ref int ganancia0, ref int ganancia1)
    {
        if (!ManasActivas || !LanceGordoEn(lance))
            return;

        int extra = tantosBase * (Math.Max(1, DialMana(IdMana.LanceGordo)) - 1);
        SumarMana(lance, pareja, extra, -1, IdMana.LanceGordo, ref ganancia0, ref ganancia1);
    }

    // Un envite no querido: el deje ya se cobro al momento; aqui van los extras de las manas.
    private void ExtrasManasDeje(int lance, int pareja, int envidante, int deje, ref int ganancia0, ref int ganancia1)
    {
        if (!ManasActivas || pareja < 0)
            return;

        ExtraLanceGordo(lance, pareja, deje, ref ganancia0, ref ganancia1);

        if (envidante >= 0 && envidante % 2 == pareja && !dejeCaroUsado[envidante] && TieneMana(envidante, IdMana.DejeCaro))
        {
            dejeCaroUsado[envidante] = true;
            SumarMana(lance, pareja, DialMana(IdMana.DejeCaro), envidante, IdMana.DejeCaro, ref ganancia0, ref ganancia1);
        }
    }

    // ---------- Comparar manos ----------

    private int GanadorLanceConManas(int lance, out bool hayJuego)
    {
        hayJuego = false;
        EvaluadorManoMus.Resultado[] resultados = ResultadosParaLance(lance);
        int[] orden = OrdenDesempate();

        switch (lance)
        {
            case 0: return ComparadorLancesMus.GanadorGrande(resultados, orden);
            case 1: return ComparadorLancesMus.GanadorChica(resultados, orden);
            case 2: return ComparadorLancesMus.GanadorPares(resultados, orden);
            case 3: return ComparadorLancesMus.GanadorJuegoPunto(resultados, out hayJuego, orden, Reglas.LaReal);
            default: return -1;
        }
    }

    // Las manas que cambian el valor de las cartas solo para un lance (Corona, Pitos).
    private EvaluadorManoMus.Resultado[] ResultadosParaLance(int lance)
    {
        EvaluadorManoMus.Resultado[] resultados = (EvaluadorManoMus.Resultado[])evaluaciones.Clone();

        for (int j = 0; j < Jugadores; j++)
        {
            EvaluadorManoMus.Resultado e = evaluaciones[j];
            int[] rangos = null;

            if (lance == 0 && TieneMana(j, IdMana.Corona))
            {
                int figura = DialMana(IdMana.Corona);
                rangos = (int[])e.RangosOrdenados.Clone();

                if (rangos[0] < figura)
                    rangos[0] = figura;
            }
            else if (lance == 1 && TieneMana(j, IdMana.Pitos))
            {
                int carta = DialMana(IdMana.Pitos);
                rangos = (int[])e.RangosOrdenados.Clone();

                for (int i = 0; i < rangos.Length; i++)
                    if (rangos[i] == carta)
                        rangos[i] = 1;
            }

            if (rangos == null)
                continue;

            Array.Sort(rangos);
            resultados[j] = new EvaluadorManoMus.Resultado(rangos, e.Pares, e.DetallePares, e.PuntosJuego);
        }

        return resultados;
    }

    // Quien tiene Mano Prestada gana los empates como si fuera mano. Si son varios, el mas cercano
    // a la mano real va primero. Despues, el orden normal.
    public int[] OrdenDesempate()
    {
        int[] orden = new int[Jugadores];
        int n = 0;

        for (int paso = 0; paso < Jugadores; paso++)
        {
            int j = (Mano + paso) % Jugadores;
            if (TieneMana(j, IdMana.ManoPrestada))
                orden[n++] = j;
        }

        for (int paso = 0; paso < Jugadores; paso++)
        {
            int j = (Mano + paso) % Jugadores;
            if (!TieneMana(j, IdMana.ManoPrestada))
                orden[n++] = j;
        }

        return orden;
    }

    // ---------- Observacion ----------

    private ObservacionManasMus ObservarManas(int jugador)
    {
        if (!ManasActivas || jugador < 0 || jugador >= Jugadores)
            return null;

        ObservacionManasMus obs = new() { Guardada = manaGuardada[jugador].Id };

        if (Fase == FaseMus.Feria && !yaEligio[jugador])
            obs.Opciones.AddRange(opcionesFeria[jugador]);

        for (int j = 0; j < Jugadores; j++)
        {
            obs.EnMesa.AddRange(manasMano[j]);
            obs.EnMesa.AddRange(manasPermanentes[j]);

            if (manaGuardada[j].Id != IdMana.Ninguna)
                obs.EnMesa.Add(manaGuardada[j]);
        }

        obs.CartasVistas.AddRange(cartasVistas[jugador]);

        if (Fase == FaseMus.Descarte && JugadorActual == jugador && TieneMana(jugador, IdMana.OjoDeHalcon))
            obs.CartasMazoVistas.AddRange(baraja.VerArriba(Math.Max(1, DialMana(IdMana.OjoDeHalcon))));

        return obs;
    }
}
