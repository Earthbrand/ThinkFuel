// Think Fuel: Apple's App Tracking Transparency prompt (Mike, Dec 15 2026: ask once at first launch, after the
// OrbitNorth intro and before the menu). Called from Online/Tracking.cs. iOS shows the prompt only once per install;
// after that requestTrackingAuthorization answers straight away with the saved choice.
// Status numbers are Apple's: 0 not asked yet, 1 restricted, 2 denied, 3 allowed.
#import <Foundation/Foundation.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

static volatile int tfAttAnswered = 0;

extern "C"
{
    int TF_AttStatus(void)
    {
        if (@available(iOS 14, *)) return (int)[ATTrackingManager trackingAuthorizationStatus];
        return 3;   // before iOS 14 there is no prompt
    }

    void TF_AttRequest(void)
    {
        tfAttAnswered = 0;
        if (@available(iOS 14, *))
        {
            dispatch_async(dispatch_get_main_queue(), ^{
                [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
                    tfAttAnswered = 1;
                }];
            });
        }
        else tfAttAnswered = 1;
    }

    int TF_AttAnswered(void) { return tfAttAnswered; }
}
