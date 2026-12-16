using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

// ENVIO DE LAS PARTIDAS DEL ESTUDIO (Docs/TFG_DATOS.md, Herramientas/ReceptorEstudio).
// Cuando acaba una partida en la que todas las personas han dado permiso, el aparato que hace de anfitrion la manda
// al receptor del estudio. Si no hay internet se queda en una cola y se vuelve a intentar mas tarde.
// No usa la cuenta de Unity a proposito: alli las jugadas quedarian unidas al nombre del jugador.
public class EnvioEstudioMus : MonoBehaviour
{
    // La direccion que da Google al publicar el receptor (acaba en /exec). Vacia = no se envia nada.
    private static readonly string Direccion =
        "https://script.google.com/macros/s/AKfycbz_M7YGRspb_IOv6vdWG20AQL1mVFXiye1BzS-PNg9Kg7f7JuF3ymGs-9Jz4meMmSP0Hw/exec";

    // Se sube cuando cambia como juegan los bots, para no mezclar partidas contra bots distintos.
    // 2 = desde el freno de ordagos (16-12-2026).
    private const int VersionBots = 2;

    private const float EsperaInicial = 5f, EsperaNormal = 15f, EsperaTrasFallo = 120f;

    private static ColaEnviosMus cola;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Arrancar()
    {
        cola = null;

        if (Direccion.Length == 0)
            return;

        try
        {
            string cabecera = "\"aviso\":" + DatosEstudioMus.VersionAviso + ",\"bots\":" + VersionBots;
            cola = new ColaEnviosMus(Path.Combine(Application.persistentDataPath, "envios_estudio"), cabecera);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ESTUDIO] No se pueden preparar los envios: " + e.Message);
            return;
        }

        GameObject go = new("EnvioEstudioMus") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        go.AddComponent<EnvioEstudioMus>();
    }

    // Lo llama el registro del anfitrion con cada linea que guarda. Si falla, la partida sigue como si nada.
    public static void Apuntar(string linea)
    {
        if (DatosEstudioMus.Activo)
            Intentar(() => cola?.Apuntar(linea));
    }

    public static void AcabarPartida() => Intentar(() => cola?.AcabarPartida());

    private static void Intentar(Action a)
    {
        try
        {
            a();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[ESTUDIO] " + e.Message);
        }
    }

    private void OnEnable()
    {
        DatosEstudioMus.Cambio += AlCambiarPermiso;
        AlCambiarPermiso();
        StartCoroutine(Enviar());
    }

    private void OnDisable() => DatosEstudioMus.Cambio -= AlCambiarPermiso;

    // Ha dicho que no: lo que quedaba por enviar se borra. Si aun no ha contestado al aviso nuevo, se espera.
    private static void AlCambiarPermiso()
    {
        if (DatosEstudioMus.Estado == DatosEstudioMus.Permiso.No)
            Intentar(() => cola?.Vaciar());
    }

    private static IEnumerator Enviar()
    {
        yield return new WaitForSecondsRealtime(EsperaInicial);

        while (true)
        {
            string archivo = null;
            byte[] datos = null;

            if (DatosEstudioMus.Activo && Application.internetReachability != NetworkReachability.NotReachable)
                Intentar(() =>
                {
                    archivo = cola.Siguiente();
                    datos = archivo != null ? File.ReadAllBytes(archivo) : null;
                });

            if (datos == null)
            {
                yield return new WaitForSecondsRealtime(EsperaNormal);
                continue;
            }

            bool bien;

            using (UnityWebRequest peticion = new(Direccion, UnityWebRequest.kHttpVerbPOST))
            {
                peticion.uploadHandler = new UploadHandlerRaw(datos) { contentType = "text/plain;charset=utf-8" };
                peticion.downloadHandler = new DownloadHandlerBuffer();
                peticion.timeout = 60;
                yield return peticion.SendWebRequest();

                bien = peticion.result == UnityWebRequest.Result.Success &&
                       ColaEnviosMus.Confirmado(archivo, peticion.downloadHandler.text);

                if (bien)
                    Debug.Log("[ESTUDIO] Partida enviada (" + datos.Length / 1024 + " KB).");
                else
                    Debug.LogWarning("[ESTUDIO] No se pudo enviar la partida, se intentara mas tarde: " +
                                     (peticion.error ?? "respuesta inesperada"));
            }

            if (bien)
                Intentar(() => cola.Enviada(archivo));

            yield return new WaitForSecondsRealtime(bien ? 1f : EsperaTrasFallo);
        }
    }
}
