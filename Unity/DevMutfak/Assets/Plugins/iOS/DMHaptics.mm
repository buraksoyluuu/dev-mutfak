#import <UIKit/UIKit.h>
// Hafif dokunuş titreşimi (Haptics.cs çağırır): 0 hafif, 1 orta, 2 güçlü, 3 başarı.
extern "C" void dm_haptic(int kind)
{
    static UIImpactFeedbackGenerator *light, *medium, *heavy; static UINotificationFeedbackGenerator *note;
    if (!light)
    {
        light = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight]; medium = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
        heavy = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy]; note = [[UINotificationFeedbackGenerator alloc] init];
    }
    if (kind == 3) { [note notificationOccurred:UINotificationFeedbackTypeSuccess]; return; }
    UIImpactFeedbackGenerator *g = kind == 0 ? light : kind == 1 ? medium : heavy; [g impactOccurred]; [g prepare];
}
