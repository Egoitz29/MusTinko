using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// REPARTO ANIMADO
// Al empezar cada mano, el que reparte (el de antes de la mano) lanza las 16 cartas boca abajo de una en una,
// empezando por la mano y dando la vuelta a la mesa. Cada carta vuela en arco desde delante del que reparte
// hasta las manos de su jugador mientras todos lo miran; cuando todos tienen sus 4, se bajan a mirarlas.
// Tu vista se queda abajo hasta que la levantes tu (boton LEVANTA LA CABEZA, deslizar hacia arriba o tocar a
// alguien): asi el que quiera ser rapido puede levantarla enseguida y pasar una sena mientras los demas leen.
public partial class VistaMesaOnlineMus
{
    [Header("Reparto animado")]
    [SerializeField] private bool animarReparto = true;
    [Tooltip("Segundos entre carta y carta.")]
    [SerializeField] private float pasoReparto = 0.09f;
    [Tooltip("Segundos que tarda cada carta en llegar.")]
    [SerializeField] private float vueloCartaReparto = 0.42f;
    [Tooltip("Alto de las cartas que vuelan (en metros de la escena).")]
    [SerializeField] private float altoCartaReparto = 0.14f;

    private sealed class CartaVolando
    {
        public GameObject Go;
        public int Sitio, Indice;
        public float Inicio, Giro;
        public Vector3 Desde;
    }

    private readonly List<CartaVolando> cartasVolando = new();
    private readonly int[] cartasLlegadas = { 4, 4, 4, 4 };
    private Button botonLevantarCabeza;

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

        desde.y = centro.y + 0.02f;

        for (int vuelta = 0; vuelta < 4; vuelta++)
            for (int j = 0; j < 4; j++)
            {
                int sitio = Relativo((mano + j) % 4);
                GameObject go = Cartas3DMus.Crear("CartaRepartida", null, altoCartaReparto, null);

                if (go == null)
                    continue;

                go.SetActive(false);
                cartasVolando.Add(new CartaVolando
                {
                    Go = go,
                    Sitio = sitio,
                    Indice = vuelta,
                    Inicio = Time.time + 0.2f + (vuelta * 4 + j) * pasoReparto,
                    Giro = Random.Range(-200f, 200f),
                    Desde = desde + new Vector3(Random.Range(-0.01f, 0.01f), 0f, Random.Range(-0.01f, 0.01f))
                });
            }

        for (int s = 0; s < 4; s++)
            cartasLlegadas[s] = 0;
    }

    // A donde mirar mientras se reparte: la carta que va volando (o el monton, si aun no ha salido ninguna).
    private Vector3 PuntoDelReparto()
    {
        Vector3 punto = cartasVolando.Count > 0 ? cartasVolando[0].Desde : CentroMesa();

        foreach (CartaVolando c in cartasVolando)
            if (c.Go != null && c.Go.activeSelf)
            {
                punto = c.Go.transform.position;
                break;
            }

        return punto;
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

        for (int k = cartasVolando.Count - 1; k >= 0; k--)
        {
            CartaVolando c = cartasVolando[k];
            float t = (Time.time - c.Inicio) / Mathf.Max(0.05f, vueloCartaReparto);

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

            if (!c.Go.activeSelf)
            {
                c.Go.SetActive(true);
                SonidosUIMus.Tocar(SonidosUIMus.Sonido.Carta, 1.1f);
            }

            DestinoCartaRepartida(c.Sitio, c.Indice, out Vector3 destino, out Quaternion rotDestino, out float altoDestino);

            // Vuela en arco, boca abajo y girando, y al final se pone como la tendra en la mano.
            float e = Mathf.SmoothStep(0f, 1f, t);
            float distancia = Vector3.Distance(c.Desde, destino);
            Vector3 pos = Vector3.Lerp(c.Desde, destino, e) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * distancia * 0.18f);

            Vector3 rumbo = destino - c.Desde;
            rumbo.y = 0f;
            Quaternion plana = Quaternion.LookRotation(Vector3.up, rumbo.sqrMagnitude > 0.0001f ? rumbo.normalized : Vector3.forward)
                               * Quaternion.Euler(0f, 0f, c.Giro * (1f - e));
            float colocar = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));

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
