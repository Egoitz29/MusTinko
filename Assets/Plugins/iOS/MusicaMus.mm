// Musica de otras apps en el iPhone (la usa Assets/Scripts/Online/MusicaMus.cs).
// Si el jugador ya esta escuchando algo (Musica, Spotify, un podcast), Apple pide que el juego calle
// su banda sonora y deje solo los efectos. Unity usa la categoria "Ambient", que mezcla con lo que suene
// y respeta el interruptor de silencio, asi que basta con preguntar.
#import <AVFoundation/AVFoundation.h>

extern "C"
{
    bool MusicaMus_OtraMusicaSonando()
    {
        return [[AVAudioSession sharedInstance] secondaryAudioShouldBeSilencedHint];
    }
}
