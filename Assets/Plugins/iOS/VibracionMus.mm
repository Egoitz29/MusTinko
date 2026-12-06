// Vibracion fina del iPhone para MusTinko (la usa Assets/Scripts/Online/VibracionMus.cs).
// Los generadores se crean una vez y se reutilizan, para que el toque salga sin retraso.
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *impactos[3];
static UINotificationFeedbackGenerator *avisos;
static UISelectionFeedbackGenerator *seleccion;

extern "C"
{
    void VibracionMus_Impacto(int fuerza)
    {
        if (fuerza < 0) fuerza = 0;
        if (fuerza > 2) fuerza = 2;

        if (impactos[fuerza] == nil)
        {
            UIImpactFeedbackStyle estilo = fuerza == 0 ? UIImpactFeedbackStyleLight
                                         : fuerza == 1 ? UIImpactFeedbackStyleMedium
                                                       : UIImpactFeedbackStyleHeavy;
            impactos[fuerza] = [[UIImpactFeedbackGenerator alloc] initWithStyle:estilo];
        }

        [impactos[fuerza] impactOccurred];
        [impactos[fuerza] prepare];
    }

    // 0 exito, 1 atencion, 2 error
    void VibracionMus_Aviso(int tipo)
    {
        if (avisos == nil)
            avisos = [[UINotificationFeedbackGenerator alloc] init];

        UINotificationFeedbackType t = tipo == 0 ? UINotificationFeedbackTypeSuccess
                                     : tipo == 1 ? UINotificationFeedbackTypeWarning
                                                 : UINotificationFeedbackTypeError;
        [avisos notificationOccurred:t];
        [avisos prepare];
    }

    void VibracionMus_Seleccion()
    {
        if (seleccion == nil)
            seleccion = [[UISelectionFeedbackGenerator alloc] init];

        [seleccion selectionChanged];
        [seleccion prepare];
    }

    bool VibracionMus_ReducirMovimiento()
    {
        return UIAccessibilityIsReduceMotionEnabled();
    }
}
