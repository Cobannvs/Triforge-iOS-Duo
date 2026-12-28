using System;
using System.IO;
using Foundation;

namespace Triforge.Ios;

/// <summary>
/// The app's folder and its first-start files, as TriforgeApp does on Android. The folder is the app's Documents (seen in
/// the Files app): the profiles, the saves, the mods and the launcher's data are there, as beside the program on a computer.
/// </summary>
internal static class IosApp
{
    public static string Folder { get; private set; }

    public static void Prepare()
    {
        Folder = NSFileManager.DefaultManager.GetUrls(NSSearchPathDirectory.DocumentDirectory, NSSearchPathDomain.User)[0].Path + "/";
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", Folder);
        Directory.SetCurrentDirectory(Folder);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Note(e.ExceptionObject);
        PutFiles();
    }

    /// <summary>What stopped the app, kept in its folder (crash.log) and in the system's log.</summary>
    public static void Note(object what)
    {
        Console.Error.WriteLine("Triforge: " + what);
        try { File.AppendAllText(Folder + "crash.log", $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {what}\n"); }
        catch (Exception) { }
    }

    /// <summary>The app's files (its bundle's files/) put in its folder: at the first start of each build.</summary>
    private static void PutFiles()
    {
        string mark = Folder + "files.version";
        string version = (NSBundle.MainBundle.ObjectForInfoDictionary("CFBundleVersion")?.ToString() ?? "")
                         + File.GetLastWriteTimeUtc(NSBundle.MainBundle.ExecutablePath).Ticks;
        if (File.Exists(mark) && File.ReadAllText(mark) == version)
            return;
        string from = Path.Combine(NSBundle.MainBundle.ResourcePath, "files");
        if (Directory.Exists(from))
            Copy(from, Folder);
        File.WriteAllText(mark, version);
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles(from))
            File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (string d in Directory.GetDirectories(from))
            Copy(d, Path.Combine(to, Path.GetFileName(d)));
    }
}
