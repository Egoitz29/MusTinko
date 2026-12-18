using UnityEngine;

// MUSICA Y SONIDOS DE LA PARTIDA (Docs/ESTILO_UI.md, apartado 8).
// Decide que pista suena segun donde estes y avisa de los momentos de la partida que se oyen:
// te toca, los ultimos segundos del reloj, el ordago y el final de la partida.
public partial class VistaMesaOnlineMus
{
    private bool finPartidaOido;
    private bool turnoOido;
    private int ultimoTicReloj = -1;

    // Cada fotograma, desde ActualizarInterfaz (con el trailer rodando no se llama: ahi no se toca la musica).
    private void ActualizarAudio(bool empezada)
    {
        // En los menus y en la sala esperando, la del menu; con las cartas en la mesa, la de la mesa.
        MusicaMus.Poner(empezada ? MusicaMus.Pista.Mesa : MusicaMus.Pista.Menu);

        bool acabada = empezada && partida.PartidaAcabada;

        if (acabada && !finPartidaOido)
        {
            int local = partida.PuestoLocal;

            if (local >= 0)
            {
                bool ganamos = partida.Estado.ParejaGanadora == local % 2;
                MusicaMus.Tocar(ganamos ? MusicaMus.Sintonia.Victoria : MusicaMus.Sintonia.Derrota);
                VibracionMus.Aviso(ganamos ? VibracionMus.TipoAviso.Exito : VibracionMus.TipoAviso.Atencion);
            }
        }

        finPartidaOido = acabada;
    }

    // "Toc, toc": al pasar a ser tu turno (cuando ya se ve, no mientras se ensena lo anterior).
    private void OirTurno(bool miTurno)
    {
        if (miTurno && !turnoOido)
        {
            SonidosUIMus.Tocar(SonidosUIMus.Sonido.Turno);
            VibracionMus.Impacto(VibracionMus.Fuerza.Ligera);
        }

        turnoOido = miTurno;
    }

    // Tic en cada uno de los ultimos 5 segundos de tu turno, cada uno un poco mas agudo.
    private void OirReloj(bool mio, int segundos)
    {
        if (!mio || segundos > 5 || segundos < 1)
        {
            ultimoTicReloj = -1;
            return;
        }

        if (segundos == ultimoTicReloj)
            return;

        ultimoTicReloj = segundos;
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Reloj, 1f + (5 - segundos) * 0.06f);

        if (segundos <= 2)
            VibracionMus.Seleccion();
    }

    // El ordago para la taberna: redoble, golpe en la mesa y la mano lo nota.
    private void OirOrdago()
    {
        MusicaMus.Tocar(MusicaMus.Sintonia.Ordago);
        SonidosUIMus.Tocar(SonidosUIMus.Sonido.Madera, 0.7f);
        VibracionMus.Impacto(VibracionMus.Fuerza.Fuerte);
    }
}
