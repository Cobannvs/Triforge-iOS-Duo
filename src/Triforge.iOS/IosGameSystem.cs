using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Foundation;
using Triforge.Host;
using Triforge.Launcher.Model;
using UIKit;

namespace Triforge.Ios;

/// <summary>
/// The system as the launcher uses it, on iOS: the game runs in this very app (<see cref="GameStart"/>), once per start of
/// the app (its code expects a fresh process, as on a computer); its work with no window is done here by the program's
/// own code (<see cref="ProgramRun"/>), as on Android.
/// </summary>
internal sealed class IosGameSystem : GameSystem
{
    private static readonly object s_work = new();

    private sealed class GameRun : IGameRun
    {
        public bool HasExited => false;   // (the app closes with the game)
        public void WhenOver(Action then) { }
    }

    public override string Name => "ios";
    public override bool HasGame(string folder) => string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(IosApp.Folder), StringComparison.Ordinal);
    public override Version ApiVersion(string folder) => typeof(Api.Mod).Assembly.GetName().Version;
    public override bool FilmsTitles => false;

    public override IGameRun Play(IReadOnlyList<string> args)
    {
        string[] a = args.ToArray();
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() => GameStart.Run(a));
        return new GameRun();
    }

    public override (int Exit, string Output, string Errors)? Run(IReadOnlyList<string> args, int milliseconds)
    {
        lock (s_work)
        {
            var output = new StringWriter();
            var errors = new StringWriter();
            TextWriter outBefore = Console.Out, errorsBefore = Console.Error;
            int exit;
            try
            {
                Console.SetOut(output);
                Console.SetError(errors);
                string[] a = args.ToArray();
                ProgramRun.Read(a);
                exit = ProgramRun.Work(a) ?? 2;
            }
            catch (Exception ex)
            {
                errors.WriteLine(ex);
                exit = -1;
            }
            finally
            {
                Console.SetOut(outBefore);
                Console.SetError(errorsBefore);
            }
            return (exit, output.ToString(), errors.ToString());
        }
    }

    // Updates come as a new build, sideloaded: the launcher only shows the page of the releases.
    public override string UpdateFile => "ios.ipa";
    public override bool InstallUpdate(string file, string version)
    {
        OpenWeb(Links.GitHub + "/releases/latest");
        return false;
    }

    public override void OpenWeb(string address) =>
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            var url = NSUrl.FromString(address);
            if (url != null)
                UIApplication.SharedApplication.OpenUrl(url, new UIApplicationOpenUrlOptions(), null);
        });

    // The Files app shows the app's folder (On My iPhone > Triforge); it cannot be opened on one folder from here.
    public override void OpenFolder(string folder) =>
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            var url = NSUrl.FromString("shareddocuments://" + Uri.EscapeDataString(folder).Replace("%2F", "/"));
            if (url != null)
                UIApplication.SharedApplication.OpenUrl(url, new UIApplicationOpenUrlOptions(), null);
        });
}
