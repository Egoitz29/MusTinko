using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// REPARTO ANIMADO
// Al empezar cada mano aparece el monton delante del que reparte (el de antes de la mano), se baraja y
// se lanzan las 16 cartas boca abajo de una en una, despacio para que se aprecie,
// empezando por la mano y dando la vuelta a la mesa. Cada carta vuela en arco desde delante del que reparte
// hasta las manos de su jugador mientras todos lo miran; cuando todos tienen sus 4, se bajan a mirarlas.
// Mientras se reparte no puedes bajar la cabeza (ni tecla, ni tocar abajo, ni deslizar): se mira el reparto.
// Tu vista se queda abajo hasta que la levantes tu (boton LEVANTA LA CABEZA, deslizar hacia arriba o tocar a
// alguien): asi el que quiera ser rapido puede levantarla enseguida y pasar una sena mientras los demas leen.
public partial class VistaMesaOnlineMus
{
    // Los tiempos (barajar, paso entre cartas y vuelo) estan en PartidaOnlineMus para que los bots miren
    // repartir lo mismo que dura la animacion.
    [Header("Reparto animado")]
    [SerializeField] private bool animarReparto = true;
    [Tooltip("Alto de las cartas del monton y de las que vuelan (en metros de la escena).")]
    [SerializeField] private float altoCartaReparto = 0.14f;

    private sealed class CartaVolando
    {
        public GameObject Go;
        public int Sitio, Indice, EnMonton;   // EnMonton: altura en el monton (15 = la de arriba)
        public float Inicio, Giro;
        public bool Salida;
        public Vector3 Desde;
    }

    private readonly List<CartaVolando> cartasVolando = new();
    private float inicioBarajar;
    private int golpesBarajar;
    private Quaternion rotMonton = Quaternion.identity;
    private Vector3 ladoMonton = Vector3.right;
    private const float GrosorCartaMonton = 0.0022f;
    private readonly int[] cartasLlegadas = { 4, 4, 4, 4 };
    private Button botonLevantarCabeza;

    // Mientras quede alguna carta en el monton o volando, se esta repartiendo (y no se baja la cabeza).
    private bool RepartiendoCartas => cartasVolando.Count > 0;

    // Las cartas de cada silla se ven cuando le han llegado (las 4 en el abanico; las tuyas una a una).
    private bool SitioConCartas(int sitio) => sitio < 0 || sitio > 3 || cartasLlegadas[sitio] >= 4;
    private bool CartaPropiaLlegada(int i) => SillaCamara < 0 || SillaCamara > 3 || cartasLlegadas[SillaCamara] > i;

    private void EmpezarRepartoAnimado()
    {
        LimpiarReparto();

        if (!animarReparto || !Cartas3DMus.Disponible || modeloDePersonaje == null || partida == null || !partida.IsSpawned)
            return;

        int mano = partida.Estado.Mano;

        if (mano < 0 || mano > 3)
            return;

        // Reparte el de antes de la mano: las cartas salen de delante de el, sobre la mesa.
        int repartidor = (mano + 3) % 4;
        Vector3 centro = CentroMesa();
        GameObject modeloRepartidor = ModeloEnSitio(Relativo(repartidor));
        Vector3 desde = centro;

        if (modeloRepartidor != null)
        {
            Vector3 cuerpo = CuerpoDe(modeloRepartidor);
            desde = Vector3.Lerp(new Vector3(cuerpo.x, centro.y, cuerpo.z), centro, 0.55f);
        }

        desde.y = centro.y + 0.004f;

        // El monton, boca abajo y mirando al centro, como lo dejaria el que reparte.
        Vector3 haciaCentro = centro - desde;
        haciaCentro.y = 0f;
        haciaCentro = haciaCentro.sqrMagnitude > 0.0001f ? haciaCentro.normalized : Vector3.forward;
        rotMonton = Quaternion.LookRotation(Vector3.up, haciaCentro);
        ladoMonton = Vector3.Cross(Vector3.up, haciaCentro);
        inicioBarajar = Time.time;
        golpesBarajar = 0;

        for (int vuelta = 0; vuelta < 4; vuelta++)
            for (int j = 0; j < 4; j++)
            {
                int orden = vuelta * 4 + j;
                GameObject go = Cartas3DMus.Crear("CartaRepartida", null, altoCartaReparto, null);

                if (go == null)
                    continue;

                cartasVolando.Add(new CartaVolando
                {
                    Go = go,
                    Sitio = Relativo((mano + j) % 4),
                    Indice = vuelta,
                    EnMonton = 15 - orden,   // la primera que sale es la de arriba
                    Inicio = Time.time + PartidaOnlineMus.BarajarReparto + orden * PartidaOnlineMus.PasoReparto,
                    Giro = Random.Range(-140f, 140f),
                    Desde = desde
                });
            }

        ColocarMonton();

        for (int s = 0; s < 4; s++)
            cartasLlegadas[s] = 0;
    }

    // A donde mirar mientras se reparte: la carta que va volando (o el monton, mientras se baraja).
    private Vector3 PuntoDelReparto()
    {
        Vector3 punto = cartasVolando.Count > 0 ? cartasVolando[0].Desde : CentroMesa();

        foreach (CartaVolando c in cartasVolando)
            if (c.Go != null && Time.time >= c.Inicio)
            {
                punto = c.Go.transform.position;
                break;
            }

        return punto;
    }

    // Las cartas que aun no han salido, en el monton. Al principio se baraja: el monton se parte en dos
    // mitades que se separan y se vuelven a juntar (dos veces), con su ruidito de cartas.
    private void ColocarMonton()
    {
        float f = (Time.time - inicioBarajar) / PartidaOnlineMus.BarajarReparto;
        float separar = 0f;

        if (f < 1f)
        {
            float ciclo = Mathf.Repeat(f * 2f, 1f);
            separar = Mathf.Sin(ciclo * Mathf.PI);

            // Al juntarse las dos mitades (hacia la mitad y al final), el ruidito.
            int golpe = Mathf.FloorToInt(f * 2f + 0.1f);

            if (golpe > golpesBarajar)
            {
                golpesBarajar = golpe;
                SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 0.85f);
            }
        }

        foreach (CartaVolando c in cartasVolando)
        {
            if (c.Go == null || Time.time >= c.Inicio)
                continue;

            float mitad = c.EnMonton >= 8 ? 1f : -1f;
            Vector3 pos = c.Desde + Vector3.up * (c.EnMonton * GrosorCartaMonton)
                        + ladoMonton * (mitad * separar * altoCartaReparto * 0.42f)
                        + Vector3.up * (mitad > 0f ? separar * altoCartaReparto * 0.12f : 0f);
            Quaternion rot = rotMonton * Quaternion.Euler(0f, 0f, mitad * separar * 8f);
            c.Go.transform.SetPositionAndRotation(pos, rot);
            c.Go.transform.localScale = Vector3.one * altoCartaReparto;
        }
    }

    private void LimpiarReparto()
    {
        foreach (CartaVolando c in cartasVolando)
            if (c.Go != null)
                Destroy(c.Go);

        cartasVolando.Clear();

        for (int s = 0; s < 4; s++)
            cartasLlegadas[s] = 4;
    }

    private void ActualizarRepartoAnimado()
    {
        if (cartasVolando.Count == 0)
            return;

        // Si se acaba la partida o se va a la revision a mitad, se termina de golpe.
        if (!partida.IsSpawned || !partida.Estado.EnCurso || enRevision)
        {
            LimpiarReparto();
            return;
        }

        ColocarMonton();

        for (int k = cartasVolando.Count - 1; k >= 0; k--)
        {
            CartaVolando c = cartasVolando[k];
            float t = (Time.time - c.Inicio) / PartidaOnlineMus.VueloReparto;

            if (t < 0f)
                continue;

            if (t >= 1f || c.Go == null)
            {
                if (c.Go != null)
                    Destroy(c.Go);

                cartasLlegadas[c.Sitio] = Mathf.Max(cartasLlegadas[c.Sitio], c.Indice + 1);
                cartasVolando.RemoveAt(k);

                if (c.Sitio == SillaCamara)
                    SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 0.95f + 0.05f * c.Indice);

                continue;
            }

            if (!c.Salida)
            {
                c.Salida = true;
                SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 1.1f);
            }

            DestinoCartaRepartida(c.Sitio, c.Indice, out Vector3 destino, out Quaternion rotDestino, out float altoDestino);

            // Sale de lo alto del monton, se levanta un poco, vuela en arco boca abajo girando despacio
            // y al llegar se pone como la tendra en la mano.
            Vector3 salida = c.Desde + Vector3.up * (c.EnMonton * GrosorCartaMonton);
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 2.2f);   // sale rapida y llega frenando
            float distancia = Vector3.Distance(salida, destino);
            Vector3 pos = Vector3.Lerp(salida, destino, e) + Vector3.up * (Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * distancia * 0.22f);

            Vector3 rumbo = destino - salida;
            rumbo.y = 0f;
            Quaternion plana = Quaternion.LookRotation(Vector3.up, rumbo.sqrMagnitude > 0.0001f ? rumbo.normalized : Vector3.forward)
                               * Quaternion.Euler(0f, 0f, c.Giro * (1f - e));
            plana = Quaternion.Slerp(rotMonton, plana, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.25f, t)));
            float colocar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, t));

            c.Go.transform.SetPositionAndRotation(pos, Quaternion.Slerp(plana, rotDestino, colocar));
            c.Go.transform.localScale = Vector3.one * Mathf.Lerp(altoCartaReparto, altoDestino, colocar);
        }
    }

    // A donde va cada carta: la tuya, a su sitio delante de tu camara; la de los demas, a sus manos.
    private void DestinoCartaRepartida(int sitio, int indice, out Vector3 pos, out Quaternion rot, out float alto)
    {
        alto = altoCartaReparto;

        if (sitio == SillaCamara && PrimeraPersona && cartasNuevasMano != null && indice < cartasNuevasMano.Length && cartasNuevasMano[indice] != null)
        {
            Transform t = cartasNuevasMano[indice].transform;
            pos = t.position;
            rot = t.rotation;
            alto = t.lossyScale.y;
            return;
        }

        GameObject modelo = ModeloEnSitio(sitio);
        Vector3 centro = CentroMesa();
        Vector3 cuerpo = modelo != null ? CuerpoDe(modelo) : centro;
        Vector3 haciaCentro = centro - cuerpo;
        haciaCentro.y = 0f;
        haciaCentro = haciaCentro.sqrMagnitude > 0.0001f ? haciaCentro.normalized : Vector3.forward;

        AbanicoMano a = abanicos[sitio];

        if (a != null && a.ManoD != null && a.ManoI != null)
        {
            float entreManos = Mathf.Max(0.05f, Vector3.Distance(a.ManoD.position, a.ManoI.position));
            pos = (a.ManoD.position + a.ManoI.position) * 0.5f + haciaCentro * (entreManos * adelanteRespectoManos);
        }
        else
        {
            pos = cuerpo + Vector3.up * alturaCartasEnMano + haciaCentro * adelanteCartasEnMano;
        }

        // Como las del abanico: el reverso hacia la mesa, inclinadas.
        rot = Quaternion.LookRotation(-haciaCentro, Vector3.up) * Quaternion.Euler(inclinacionCartasBajadas, 0f, 0f);
    }

    // ---------- Boton LEVANTA LA CABEZA ----------

    private void CrearBotonLevantarCabeza()
    {
        Vector2 tamano = HudMovil ? new Vector2(440, 120) : new Vector2(380, 80);
        botonLevantarCabeza = Boton(raizUI, "gris", "LEVANTA LA CABEZA", tamano, LevantarLaCabeza, HudMovil ? 34 : 28);
        Rect(botonLevantarCabeza.gameObject, raizUI, new Vector2(0.5f, 1f), new Vector2(0, HudMovil ? -110 : -150), tamano);
        botonLevantarCabeza.gameObject.SetActive(false);
    }

    private void LevantarLaCabeza()
    {
        finOjeada = -1f;
        RecentrarMirada();
    }

    private void ActualizarBotonLevantarCabeza(bool enJuego)
    {
        if (botonLevantarCabeza == null)
            return;

        bool tapado = taquillaAbierta || (panelTanteoUI != null && panelTanteoUI.activeSelf);
        bool ver = enJuego && MiradaLibreActiva && PrimeraPersona && !tapado && posicionMirada == MirarCartas;

        if (botonLevantarCabeza.gameObject.activeSelf != ver)
            botonLevantarCabeza.gameObject.SetActive(ver);
    }
}
