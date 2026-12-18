#!/usr/bin/env bash
# Vuelve a generar la musica, el ambiente y los efectos turno/reloj de MusTinko y los copia a Resources.
# Necesita: fluidsynth, el banco FluidR3_GM.sf2, vorbis-tools (oggenc) y Python con mido, numpy, scipy,
# soundfile y pyloudnorm.  En Ubuntu:
#   sudo apt-get install fluidsynth fluid-soundfont-gm vorbis-tools
#   pip install mido numpy scipy soundfile pyloudnorm
set -euo pipefail
AQUI="$(cd "$(dirname "$0")" && pwd)"
RAIZ="$AQUI/../.."
BANCO="${BANCO:-/usr/share/sounds/sf2/FluidR3_GM.sf2}"
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

python3 "$AQUI/musica.py" "$TMP/midi"
mkdir -p "$TMP/wav"
for f in "$TMP"/midi/*.mid; do
  fluidsynth -ni -q -g 0.5 -r 44100 -O float -F "$TMP/wav/$(basename "$f" .mid).wav" "$BANCO" "$f"
done
python3 "$AQUI/ambiente.py" "$TMP/wav/ambiente.wav"
python3 "$AQUI/postproceso.py" "$TMP/wav" "$TMP/ogg" "$TMP/midi/duraciones.json"

R="$RAIZ/Assets/Resources/UI_Tinko"
cp "$TMP"/ogg/{menu,mesa,ambiente,victoria,derrota,ordago}.ogg "$R/Musica/"
cp "$TMP/ogg/turno.ogg" "$R/Sonidos/turno/"
cp "$TMP/ogg/reloj.ogg" "$R/Sonidos/reloj/"
echo "Listo. Los .meta no cambian: Unity reimporta los audios al volver al editor."
