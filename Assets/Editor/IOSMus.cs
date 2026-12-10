using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

// MUS TINKO EN iOS
// Unity no hace la app de iPhone directamente: genera un proyecto de Xcode, y ese proyecto se abre
// en un Mac con Xcode para instalarlo en el iPhone (o subirlo a TestFlight / App Store).
//  1. "Preparar ajustes de iOS"  -> deja el proyecto listo (id, IL2CPP, horizontal, iOS 15...).
//  2. "Generar proyecto de Xcode" -> crea Builds/iOS. Esa carpeta se abre en el Mac (Unity-iPhone.xcodeproj).
public static class IOSMus
{
    private const string EscenaJuego = "Assets/Scenes/MesamusOnline.unity";
    private const string EscenaCarga = "Assets/Scenes/Carga.unity";
    private const string Identificador = "com.mustinko.juego";
    private const string CarpetaBuilds = "Builds/iOS";
    private const string TextoMicro = "Para hablar con los jugadores de tu mesa en el chat de voz. Puedes apagarlo cuando quieras.";

    [MenuItem("Mus TINKO/iOS/1. Preparar ajustes de iOS")]
    public static void Preparar()
    {
        NamedBuildTarget ios = NamedBuildTarget.iOS;

        PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);   // en iOS es obligatorio
        PlayerSettings.SetManagedStrippingLevel(ios, ManagedStrippingLevel.Minimal);
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.requiresFullScreen = true;
        PlayerSettings.iOS.hideHomeButton = true;   // la rayita de abajo se esconde sola
        PlayerSettings.statusBarHidden = true;
        PlayerSettings.iOS.appleEnableAutomaticSigning = true;
        PlayerSettings.iOS.microphoneUsageDescription = TextoMicro;   // chat de voz (VozMus)

        string actual = PlayerSettings.GetApplicationIdentifier(ios);
        if (string.IsNullOrEmpty(actual) || actual.StartsWith("com.DefaultCompany") || actual.StartsWith("com.Unity"))
            PlayerSettings.SetApplicationIdentifier(ios, Identificador);

        // Numero de build: sube solo en cada proyecto de Xcode que se genera (App Store pide que cambie).
        if (string.IsNullOrEmpty(PlayerSettings.iOS.buildNumber) || PlayerSettings.iOS.buildNumber == "0")
            PlayerSettings.iOS.buildNumber = "1";

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.SplashScreen.backgroundColor = new Color(0.16f, 0.10f, 0.06f);

        if (PlayerSettings.productName == "MusTinko")
            PlayerSettings.productName = "Mus TINKO";

        Debug.Log("[iOS] Ajustes listos: IL2CPP, horizontal, iOS 15+, id " + PlayerSettings.GetApplicationIdentifier(ios) +
                  ". Pon tu Team ID de Apple en Project Settings > Player > iOS > Signing (o eligelo luego en Xcode).");

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
        {
            bool cambiar = EditorUtility.DisplayDialog("Mus TINKO - iOS",
                "La plataforma activa no es iOS. Cambiar ahora? (Unity reimportara recursos y puede tardar unos minutos).",
                "Cambiar a iOS", "Ahora no");

            if (cambiar && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS))
                EditorUtility.DisplayDialog("Mus TINKO - iOS",
                    "No se pudo cambiar a iOS. Instala el modulo 'iOS Build Support' desde Unity Hub (Installs > tu version > Add modules).",
                    "Vale");
        }
    }

    [MenuItem("Mus TINKO/iOS/2. Generar proyecto de Xcode")]
    public static void Generar() => Construir(false);

    [MenuItem("Mus TINKO/iOS/3. Generar proyecto de Xcode (desarrollo, con logs)")]
    public static void GenerarDesarrollo() => Construir(true);

    private static void Construir(bool desarrollo)
    {
        if (!File.Exists(EscenaJuego))
        {
            EditorUtility.DisplayDialog("Mus TINKO - iOS", "No encuentro " + EscenaJuego, "Vale");
            return;
        }

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
        {
            Preparar();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                return;
        }

        if (int.TryParse(PlayerSettings.iOS.buildNumber, out int numero))
            PlayerSettings.iOS.buildNumber = (numero + 1).ToString();

        AndroidMus.AsegurarEscenaCarga();
        Directory.CreateDirectory(CarpetaBuilds);

        BuildPlayerOptions configuracion = new()
        {
            scenes = new[] { EscenaCarga, EscenaJuego },
            locationPathName = CarpetaBuilds,
            target = BuildTarget.iOS,
            targetGroup = BuildTargetGroup.iOS,
            options = desarrollo ? BuildOptions.Development : BuildOptions.None
        };

        BuildReport informe = BuildPipeline.BuildPlayer(configuracion);
        BuildSummary resumen = informe.summary;

        if (resumen.result == BuildResult.Succeeded)
        {
            Debug.Log("[iOS] Proyecto de Xcode generado en " + Path.GetFullPath(CarpetaBuilds) +
                      ". Copialo a un Mac y abre Unity-iPhone.xcodeproj con Xcode.");
            EditorUtility.RevealInFinder(CarpetaBuilds);
        }
        else
        {
            Debug.LogError("[iOS] La build ha fallado: " + resumen.result + ". Revisa los errores de la consola.");
        }
    }

    // Despues de generar: textos que Apple pide en el Info.plist.
    [PostProcessBuild(100)]
    public static void DespuesDeConstruir(BuildTarget destino, string ruta)
    {
#if UNITY_IOS
        if (destino != BuildTarget.iOS)
            return;

        string rutaPlist = Path.Combine(ruta, "Info.plist");
        PlistDocument plist = new();
        plist.ReadFromFile(rutaPlist);
        PlistElementDict raiz = plist.root;

        // El modo "Misma WiFi" busca mesas en la red de casa: iOS pregunta permiso con este texto.
        raiz.SetString("NSLocalNetworkUsageDescription", "Para encontrar mesas de Mus TINKO en tu misma WiFi.");
        // El chat de voz de la mesa (Vivox) usa el micro: sin este texto, iOS cierra la app al pedirlo.
        raiz.SetString("NSMicrophoneUsageDescription", TextoMicro);
        // Solo se usa el cifrado normal de Internet (HTTPS): asi App Store Connect no pregunta cada vez.
        raiz.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        raiz.SetBoolean("UIRequiresFullScreen", true);

        plist.WriteToFile(rutaPlist);
#endif
    }
}
