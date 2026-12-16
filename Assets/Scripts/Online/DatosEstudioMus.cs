using System;
using UnityEngine;

// PERMISO PARA EL ESTUDIO DEL TFG (Docs/TFG_DATOS.md).
// Cada jugador decide si sus jugadas en las mesas se guardan para estudiar si una IA puede aprender
// a jugar como una persona. Si dice que si, sus decisiones se guardan con un id anonimo.
//
// El id se inventa al azar en este aparato la primera vez que se da permiso y se guarda en PlayerPrefs.
// No sale de la cuenta de Unity ni del nombre: con el id no se puede saber quien es la persona.
// Si se quita el permiso, el id se conserva (por si vuelve a darlo, que sus datos sigan juntos)
// y se le ensena, por si quiere pedir que se borre lo que ya se guardo.
public static class DatosEstudioMus
{
    public enum Permiso { SinPreguntar = 0, Si = 1, No = 2 }

    private const string ClavePermiso = "MusTinko.PermisoEstudio";
    private const string ClaveId = "MusTinko.IdEstudio";

    // Si cambia lo que se guarda o para que, se sube la version y se vuelve a preguntar a todos.
    // 1 = se guardan en el aparato del anfitrion. 2 = ademas se envian por internet (EnvioEstudioMus).
    public const int VersionAviso = 2;
    private const string ClaveVersion = "MusTinko.PermisoEstudioVersion";

    public static event Action Cambio;

    public static Permiso Estado
    {
        get
        {
            if (PlayerPrefs.GetInt(ClaveVersion, 0) != VersionAviso)
                return Permiso.SinPreguntar;

            int v = PlayerPrefs.GetInt(ClavePermiso, 0);
            return v == 1 ? Permiso.Si : v == 2 ? Permiso.No : Permiso.SinPreguntar;
        }
    }

    public static bool Activo => Estado == Permiso.Si;

    public static void Responder(bool acepta)
    {
        if (acepta && IdGuardado.Length == 0)
            PlayerPrefs.SetString(ClaveId, NuevoId());

        PlayerPrefs.SetInt(ClavePermiso, acepta ? 1 : 2);
        PlayerPrefs.SetInt(ClaveVersion, VersionAviso);
        PlayerPrefs.Save();
        Cambio?.Invoke();
    }

    // El id que se guarda con las jugadas; vacio si no hay permiso (entonces no se guarda nada).
    public static string IdParaRegistro => Activo ? IdGuardado : "";

    // El id de este aparato aunque ya no haya permiso (para pedir que se borre lo guardado).
    public static string IdGuardado => PlayerPrefs.GetString(ClaveId, "");

    // "j" + 12 cifras hexadecimales al azar (48 bits): sobra para no repetirse entre unos pocos cientos de personas.
    private static string NuevoId() => "j" + Guid.NewGuid().ToString("N").Substring(0, 12);

    // Comprueba lo que llega por la red antes de escribirlo en el registro.
    public static bool IdValido(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length != 13 || id[0] != 'j')
            return false;

        for (int i = 1; i < id.Length; i++)
            if (!Uri.IsHexDigit(id[i]) || char.IsUpper(id[i]))
                return false;

        return true;
    }
}
