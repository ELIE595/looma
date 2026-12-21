// Retour haptique iPhone pour LOOMA (LoomaHaptics.cs). 0 = léger, 1 = moyen, 2 = réussite.
#import <UIKit/UIKit.h>

extern "C" void LoomaHapticImpact(int strength)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (strength >= 2)
        {
            UINotificationFeedbackGenerator *n = [[UINotificationFeedbackGenerator alloc] init];
            [n notificationOccurred:UINotificationFeedbackTypeSuccess];
            return;
        }
        UIImpactFeedbackStyle style = strength == 1 ? UIImpactFeedbackStyleMedium : UIImpactFeedbackStyleLight;
        UIImpactFeedbackGenerator *g = [[UIImpactFeedbackGenerator alloc] initWithStyle:style];
        [g impactOccurred];
    });
}
