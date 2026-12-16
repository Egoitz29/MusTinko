using TMPro;
using UnityEngine;
using UnityEngine.UI;

// PERMISO PARA EL ESTUDIO DEL TFG (DatosEstudioMus, Docs/TFG_DATOS.md). Ver Docs/ESTILO_UI.md, "Permiso del estudio".
//  - La primera vez que se abre el menú sale una tarjeta de pergamino que explica qué se guarda y pregunta.
//  - En el Perfil, el chip DATOS dice si das permiso: naranja = sí, gris = no.
//    Al encenderlo vuelve a salir la tarjeta (para leerla antes de aceptar). Al apagarlo se quita al momento
//    y un aviso te dice tu id anónimo, por si quieres pedir que se borre lo ya guardado.
public partial class VistaMesaOnlineMus
{
    private GameObject avisoEstudio;
    private Button chipDatos;

    private const string TextoEstudio =
        "Egoitz estudia en su TFG si una IA puede aprender a jugar como una persona. " +
        "Si dices que sí, tus jugadas en las mesas (tus cartas, lo que apuestas y cuándo) se guardan y se le envían " +
        "por internet con un número al azar: sin tu nombre ni tu cuenta. Puedes quitarlo cuando quieras en " +
        "Perfil → DATOS. Si tienes menos de 14 años, di que no.";

    // Tarjeta centrada sobre el contenido del menú: 1000 × 520 con botones de 118 de alto (44 pt en el iPhone).
    private void CrearAvisoEstudio()
    {
        RectTransform caja = Caja("AvisoEstudio", contenidoMenu, 280, 240, 1000, 520, "panel_pergamino");
        caja.localRotation = Quaternion.Euler(0f, 0f, -0.8f);   // un pequeño giro, como un naipe
        caja.GetComponent<Image>().raycastTarget = true;          // que no se toque lo de debajo sin querer
        Letra(caja, 32, 24, 936, 56, "¿Nos echas una mano?", TamTarjeta, Tinta, true, TextAlignmentOptions.MidlineLeft, false);
        Letra(caja, 32, 96, 936, 264, TextoEstudio, TamTexto, Tinta, false, TextAlignmentOptions.TopLeft, false);
        BotonEn(caja, 32, 376, 440, 118, "verde", "SÍ, CUENTA CONMIGO", () => ResponderEstudio(true));
        BotonEn(caja, 528, 376, 440, 118, "gris", "NO, GRACIAS", () => ResponderEstudio(false));
        avisoEstudio = caja.gameObject;
        avisoEstudio.SetActive(DatosEstudioMus.Estado == DatosEstudioMus.Permiso.SinPreguntar);

        if (avisoEstudio.activeSelf)
            avisoEstudio.transform.SetAsLastSibling();
    }

    private void MostrarAvisoEstudio()
    {
        avisoEstudio.SetActive(true);
        avisoEstudio.transform.SetAsLastSibling();
        AnimUIMus.Entrar((RectTransform)avisoEstudio.transform, new Vector2(0f, -40f));
    }

    private void ResponderEstudio(bool acepta)
    {
        DatosEstudioMus.Responder(acepta);
        avisoEstudio.SetActive(false);
        PintarChipDatos();
        MostrarAvisoMonedas(acepta ? "¡Eskerrik asko! Tus jugadas ayudarán al estudio." : "Vale, tus jugadas no se guardan.");
    }

    // Chip DATOS del Perfil, junto a VOZ, SONIDO y VIBRACIÓN.
    private void CrearChipDatos(Transform perfil, float x, float y, float ancho, float alto)
    {
        chipDatos = BotonEn(perfil, x, y, ancho, alto, "gris", "DATOS", () =>
        {
            if (!DatosEstudioMus.Activo)
            {
                MostrarAvisoEstudio();   // se lee qué se guarda antes de aceptar
                return;
            }

            DatosEstudioMus.Responder(false);
            PintarChipDatos();
            string id = DatosEstudioMus.IdGuardado;
            MostrarAvisoMonedas("Ya no se guardan tus jugadas." + (id.Length > 0 ? " Tu número era " + id + "." : ""));
        });
        PintarChipDatos();
    }

    private void PintarChipDatos()
    {
        if (chipDatos != null)
            PintarPestana(chipDatos, DatosEstudioMus.Activo);
    }
}
