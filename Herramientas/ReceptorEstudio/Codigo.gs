// RECEPTOR DEL ESTUDIO DE MUS TINKO (Google Apps Script). Cómo se monta: LEEME.md, en esta carpeta.
// El juego manda cada partida con un POST y aquí se guarda como un archivo en Drive. Solo recibe: nadie puede leer
// los datos desde fuera. No guarda la IP ni ningún dato de quien envía (Google no se la da al script).

var CARPETA = 'MusTinko - estudio';
var MAXIMO_LETRAS = 3000000;     // una partida normal ocupa unas 200.000
var MAXIMO_AL_DIA = 3000;        // si alguien se dedica a mandar basura, que no llene el Drive

function doPost(e) {
  var texto = e && e.postData ? e.postData.contents : '';
  var id = idDeEnvio(texto);
  if (!id) return responder('NO VALE');

  var cerrojo = LockService.getScriptLock();
  cerrojo.waitLock(30000);
  try {
    var carpeta = carpetaDelEstudio();
    var nombre = id + '.jsonl';
    // El juego repite el envío si no le llegó la respuesta: la partida ya está, así que no se guarda otra vez.
    if (!carpeta.getFilesByName(nombre).hasNext()) {
      if (!cabeHoy()) return responder('LLENO');
      carpeta.createFile(nombre, texto, 'text/plain');
    }
    return responder('OK ' + id);
  } finally {
    cerrojo.releaseLock();
  }
}

// Para comprobar en el navegador que está publicado.
function doGet() {
  return responder('El receptor del estudio de Mus TINKO funciona.');
}

// Devuelve el id del envío si parece una partida de verdad; si no, ''.
function idDeEnvio(texto) {
  if (!texto || texto.length > MAXIMO_LETRAS) return '';
  var lineas = texto.split('\n').filter(function (l) { return l.trim(); });
  if (lineas.length < 2) return '';
  try {
    var objetos = lineas.map(function (l) { return JSON.parse(l); });
    var cabecera = objetos.shift();
    if (cabecera.tipo !== 'envio' || !/^[0-9a-f]{32}$/.test(cabecera.envio)) return '';
    var bien = objetos.every(function (o) { return o && (o.tipo === 'decision' || o.tipo === 'finPartida'); });
    var personas = objetos.some(function (o) { return /^j[0-9a-f]{12}$/.test(o.idJugador || ''); });
    return bien && personas ? cabecera.envio : '';
  } catch (error) {
    return '';
  }
}

function cabeHoy() {
  var propiedades = PropertiesService.getScriptProperties();
  var hoy = Utilities.formatDate(new Date(), 'UTC', 'yyyy-MM-dd');
  var partes = (propiedades.getProperty('cuenta') || '').split(' ');
  var cuenta = partes[0] === hoy ? Number(partes[1]) : 0;
  if (cuenta >= MAXIMO_AL_DIA) return false;
  propiedades.setProperty('cuenta', hoy + ' ' + (cuenta + 1));
  return true;
}

function carpetaDelEstudio() {
  var hay = DriveApp.getFoldersByName(CARPETA);
  return hay.hasNext() ? hay.next() : DriveApp.createFolder(CARPETA);
}

function responder(texto) {
  return ContentService.createTextOutput(texto).setMimeType(ContentService.MimeType.TEXT);
}

// ---------------------------------------------------------------- para usar a mano desde el editor

// Ejecutar una vez al montarlo: pide los permisos y crea la carpeta.
function preparar() {
  Logger.log('Carpeta: ' + carpetaDelEstudio().getUrl());
}

// Si alguien pide que se borren sus datos: poner aquí su número y ejecutar. Manda a la papelera las partidas enteras
// en las que jugó, porque sus jugadas también salen en el historial de las líneas de los demás.
function borrarJugador() {
  var ID = 'j000000000000';
  Logger.log(borrarPartidasDe(ID) + ' partidas a la papelera. Vacía la papelera de Drive para borrarlas del todo.');
}

function borrarPartidasDe(id) {
  if (!/^j[0-9a-f]{12}$/.test(id)) throw new Error('Ese número no tiene la forma correcta: ' + id);
  var archivos = carpetaDelEstudio().getFiles(), cuantas = 0;
  while (archivos.hasNext()) {
    var archivo = archivos.next();
    if (archivo.getBlob().getDataAsString('UTF-8').indexOf('"idJugador":"' + id + '"') >= 0) {
      archivo.setTrashed(true);
      cuantas++;
    }
  }
  return cuantas;
}
