using System;
using Foundation;
using UIKit;

namespace Triforge.Ios;

/// <summary>The app: the launcher's page first; the game, when the page plays it (<see cref="GameStart"/>).</summary>
[Register("AppDelegate")]
public sealed class AppDelegate : UIApplicationDelegate
{
    public override UIWindow Window { get; set; }

    static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));

    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        try
        {
            IosApp.Prepare();
            Window = new UIWindow(UIScreen.MainScreen.Bounds) { RootViewController = new LauncherController() };
            Window.MakeKeyAndVisible();
        }
        catch (Exception ex)
        {
            IosApp.Note(ex);
            throw;
        }
        return true;
    }

    // Another app in front: iOS may end this one there without a word.
    public override void OnResignActivation(UIApplication application) => GameStart.SaveNow();
    public override void DidEnterBackground(UIApplication application) => GameStart.SaveNow();
}
