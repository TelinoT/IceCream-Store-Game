#import <UIKit/UIKit.h>

// The generators are kept alive, so every tap comes without a delay
extern "C" {
    void HapticImpact(int style) {
        static UIImpactFeedbackGenerator *generators[5];
        if (style < 0 || style > 4) return;
        if (generators[style] == nil) generators[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
        [generators[style] impactOccurred];
        [generators[style] prepare];
    }

    void HapticNotification(int type) {
        static UINotificationFeedbackGenerator *generator;
        if (generator == nil) generator = [[UINotificationFeedbackGenerator alloc] init];
        [generator notificationOccurred:(UINotificationFeedbackType)type];
    }

    void HapticSelection() {
        static UISelectionFeedbackGenerator *generator;
        if (generator == nil) generator = [[UISelectionFeedbackGenerator alloc] init];
        [generator selectionChanged];
    }
}
