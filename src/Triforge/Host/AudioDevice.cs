using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Xna.Framework.Audio;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The system's sound output (the speakers, a headset, a television): whether there is one, and the game's sound kept on the one
/// in use. MonoGame opens the one of the start and stays on it: a headset plugged in later was not heard, one unplugged left the
/// game silent, and with none at all the game did not start.
/// The outputs are looked at once a second and opened beside the game: a wireless headset can take seconds.
/// Tests: --TF_AUDIOAWAY=0-3000;6000-9000: no output between these milliseconds from the start.
/// </summary>
internal sealed class AudioDevice : IDisposable
{
    private const int kEvery = 1000;   // milliseconds between two looks

    private readonly int _rate;
    private readonly AudioChannels _channels;
    private readonly AutoResetEvent _look = new(false);
    private readonly Thread _thread;
    private readonly long _start = Environment.TickCount64;
    private readonly (int From, int To)[] _away;

    private DynamicSoundEffectInstance _instance;        // the game's thread's
    private volatile DynamicSoundEffectInstance _made;   // just opened: the game takes it
    private volatile bool _open;                         // an output was opened (the one in use, or the last one)
    private nint _device;                                // the library's; 0: it cannot be asked, the sound stays where it is
    private string _name;                                // the system's output of the last look (in no log: it can hold a person's name)
    private volatile bool _lost;                         // the one in use is gone
    private volatile bool _moving, _closed;

    /// <summary>Outputs of the computer at the last look, and the times the sound went to another one.</summary>
    public int Outputs { get; private set; }
    public int Moves { get; private set; }

    public AudioDevice(int rate, AudioChannels channels)
    {
        _rate = rate;
        _channels = channels;
        _away = Away(Triforge.LaunchArgs.Get("TF_AUDIOAWAY"));
        if (!Open())   // (here: the first notes are heard)
            GameLog.Log("[SOUND] no sound output for now: the game goes on, and takes one as soon as there is one");
        _thread = new Thread(Watch) { IsBackground = true, Name = "AudioDevice" };
        _thread.Start();
    }

    /// <summary>Where the game's sound goes now; null while nothing takes it (no output, or one being opened).</summary>
    public DynamicSoundEffectInstance Now
    {
        get
        {
            if (_moving)
                return null;   // (nothing asked of the library meanwhile: the game would wait for it)
            if (_made is { } made)
            {
                _made = null;
                _instance = made;
                made.Play();   // (here: MonoGame's list of the sounds playing is this thread's)
            }
            if (_instance == null)
                return null;
            if (_device == 0 || Connected())
                return _instance;
            if (!_lost)
            {
                _lost = true;
                _look.Set();   // another one looked for at once
            }
            return null;
        }
    }

    private void Watch()
    {
        try
        {
            _name = Default();
            while (true)
            {
                // Android moves the sound to a headset by itself: nothing to look at while it is heard.
                bool idle = (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS()) && _open && !_lost;
                _look.WaitOne(idle ? Timeout.Infinite : kEvery);
                if (_closed || _open && _device == 0)
                    return;
                string name = Default();
                if (name == "" || _open && !_lost && name == _name)
                    continue;
                if (_open && !_lost)
                {
                    Thread.Sleep(200);   // several changes in a row as one is plugged in: the last one
                    name = Default();
                    if (name == "" || name == _name)
                        continue;
                }
                if (_open)
                    Move();
                else if (Open())
                    GameLog.Log("[SOUND] a sound output: the game is heard");
                _name = name;
                Thread.Sleep(500);   // one that is lost again at once: no faster than that
            }
        }
        catch (Exception ex)
        {
            GameLog.Log($"[SOUND] the sound outputs are not followed: {ex.GetType().Name} {ex.Message}");
        }
    }

    // The first output, by MonoGame.
    private bool Open()
    {
        try
        {
            if (IsAway())
                throw new NoAudioHardwareException("away (a test)");
            _made = new DynamicSoundEffectInstance(_rate, _channels);
            try { _device = alcGetContextsDevice(alcGetCurrentContext()); }
            catch (Exception ex) { GameLog.Log($"[SOUND] the sound outputs are not followed: {ex.GetType().Name} {ex.Message}"); }
            return _open = true;
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("sound_open", $"[SOUND] {ex.GetType().Name}: {ex.Message}");
            // MonoGame remembers that it failed and never tries again: forgotten.
            var state = typeof(SoundEffect).GetField("_systemState", BindingFlags.NonPublic | BindingFlags.Static);
            state?.SetValue(null, Enum.ToObject(state.FieldType, 0));
            return false;
        }
    }

    // The sound to the system's output of now, as it is: what waits to be played goes on there.
    private unsafe void Move()
    {
        var reopen = (delegate* unmanaged[Cdecl]<nint, nint, nint, byte>)alcGetProcAddress(_device, "alcReopenDeviceSOFT");
        if (reopen == null)
            return;
        bool lost = _lost, done = false;
        _moving = true;
        try
        {
            done = reopen(_device, 0, 0) != 0;
        }
        finally
        {
            if (done)
                _lost = false;
            _moving = false;
        }
        if (done)
        {
            Moves++;
            GameLog.Log(lost ? "[SOUND] the sound output was lost: another one taken" : "[SOUND] another sound output chosen: followed");
        }
        else
            GameLog.LogOnce("sound_move", "[SOUND] the sound output could not be opened (tried again)");
    }

    private bool Connected()
    {
        if (IsAway())
            return false;
        alcGetIntegerv(_device, 0x313 /* ALC_CONNECTED */, 1, out int connected);
        return connected != 0;
    }

    // The system's output now: its name, "" when there is none.
    private string Default()
    {
        nint list = IsAway() ? 0 : alcGetString(0, 0x1013 /* ALC_ALL_DEVICES_SPECIFIER: looked at again */);
        int count = 0;
        if (list != 0)
            for (string name; (name = Marshal.PtrToStringUTF8(list)) != ""; count++)
                while (Marshal.ReadByte(list++) != 0) { }
        Outputs = count;
        return count == 0 ? "" : Marshal.PtrToStringUTF8(alcGetString(0, 0x1012 /* ALC_DEFAULT_ALL_DEVICES_SPECIFIER */)) ?? "";
    }

    private static (int, int)[] Away(string spans) => spans == null ? [] :
        Array.ConvertAll(spans.Split(';', StringSplitOptions.RemoveEmptyEntries), s => (int.Parse(s.Split('-')[0]), int.Parse(s.Split('-')[1])));

    private bool IsAway()
    {
        foreach (var (from, to) in _away)
            if (Environment.TickCount64 - _start is var t && t >= from && t < to)
                return true;
        return false;
    }

    public void Dispose()
    {
        _closed = true;
        _look.Set();
        _thread.Join(2000);
        _made?.Dispose();
        _instance?.Stop();
        _instance?.Dispose();
    }

    // MonoGame's own sound library (OpenAL Soft), found as MonoGame finds it.
    [DllImport("openal", CallingConvention = CallingConvention.Cdecl)]
    private static extern nint alcGetCurrentContext();
    [DllImport("openal", CallingConvention = CallingConvention.Cdecl)]
    private static extern nint alcGetContextsDevice(nint context);
    [DllImport("openal", CallingConvention = CallingConvention.Cdecl)]
    private static extern nint alcGetString(nint device, int what);
    [DllImport("openal", CallingConvention = CallingConvention.Cdecl)]
    private static extern void alcGetIntegerv(nint device, int what, int size, out int value);
    [DllImport("openal", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern nint alcGetProcAddress(nint device, string name);
}
