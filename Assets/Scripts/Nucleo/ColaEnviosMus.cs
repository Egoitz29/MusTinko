using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

// Partidas del estudio del TFG que faltan por enviar (Docs/TFG_DATOS.md). Cada partida es un archivo.
// Mientras se juega se llama *.parte; al acabar, *.jsonl, y ya se puede enviar. Solo se borra cuando el receptor
// confirma que la tiene, asi que jugar sin internet o cerrar el juego a medias no pierde nada.
public class ColaEnviosMus
{
    private const string EnCurso = ".parte", Lista = ".jsonl";

    // Muchas partidas sin enviar es que algo va mal: se tiran las mas viejas y no se llena el aparato.
    public const int MaximoPendientes = 200;

    private readonly string carpeta;
    private readonly string cabecera;   // datos de la version, sin llaves:  "aviso":2,"bots":2
    private string actual = "";         // archivo de la partida que se esta jugando
    private bool hayPersona;

    public ColaEnviosMus(string carpeta, string cabecera)
    {
        this.carpeta = carpeta;
        this.cabecera = cabecera;
        Directory.CreateDirectory(carpeta);

        // Lo que se quedo a medias la ultima vez (se cerro el juego de golpe) tambien vale.
        foreach (string parte in Directory.GetFiles(carpeta, "*" + EnCurso))
            Terminar(parte, File.ReadAllText(parte).Contains("\"idJugador\":"));
    }

    public void Apuntar(string linea)
    {
        if (actual.Length == 0)
        {
            string id = Guid.NewGuid().ToString("N");
            actual = Path.Combine(carpeta, id + EnCurso);
            hayPersona = false;
            File.WriteAllText(actual, "{\"tipo\":\"envio\",\"envio\":\"" + id + "\"," + cabecera + "}\n", new UTF8Encoding(false));
        }

        hayPersona |= linea.Contains("\"idJugador\":");
        File.AppendAllText(actual, linea + "\n", new UTF8Encoding(false));
    }

    public void AcabarPartida()
    {
        if (actual.Length > 0)
            Terminar(actual, hayPersona);

        actual = "";
    }

    // La partida mas antigua sin enviar, o null.
    public string Siguiente()
    {
        List<string> p = Pendientes();
        return p.Count > 0 ? p[0] : null;
    }

    public static string IdDe(string archivo) => Path.GetFileNameWithoutExtension(archivo);

    // El receptor contesta "OK" y el id del envio. Cualquier otra cosa (un error, la pagina de un wifi de hotel) no cuenta.
    public static bool Confirmado(string archivo, string respuesta) => respuesta != null && respuesta.Trim() == "OK " + IdDe(archivo);

    public void Enviada(string archivo) => File.Delete(archivo);

    // Al quitar el permiso no se envia nada de lo que quedaba.
    public void Vaciar()
    {
        actual = "";

        foreach (string f in Directory.GetFiles(carpeta))
            if (f.EndsWith(EnCurso, StringComparison.Ordinal) || f.EndsWith(Lista, StringComparison.Ordinal))
                File.Delete(f);
    }

    public int CuantasPendientes => Pendientes().Count;

    private List<string> Pendientes()
    {
        List<string> p = new(Directory.GetFiles(carpeta, "*" + Lista));
        p.Sort((a, b) =>
        {
            int porFecha = File.GetLastWriteTimeUtc(a).CompareTo(File.GetLastWriteTimeUtc(b));
            return porFecha != 0 ? porFecha : string.CompareOrdinal(a, b);
        });
        return p;
    }

    // Una partida sin jugadas de personas no sirve para el estudio.
    private void Terminar(string parte, bool sirve)
    {
        if (!File.Exists(parte))
            return;

        if (!sirve)
        {
            File.Delete(parte);
            return;
        }

        File.Move(parte, Path.ChangeExtension(parte, Lista));
        List<string> p = Pendientes();

        for (int i = 0; i < p.Count - MaximoPendientes; i++)
            File.Delete(p[i]);
    }
}
