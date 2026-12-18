using System.Diagnostics;
using System.Runtime.InteropServices;

namespace GorillasCave.Audio;

/// <summary>Sends the mixer's sound to the speakers. Any failure just means a silent show, never a crash.</summary>
public abstract class SoundOutput : IDisposable
{
    /// <summary>Picks the right output for this computer: waveOut on Windows, a command-line player elsewhere.</summary>
    public static SoundOutput? Start(Mixer mixer, Action<string>? log = null)
    {
        try
        {
            if (OperatingSystem.IsWindows()) return new WaveOutOutput(mixer);
            return PipeOutput.TryStart(mixer, log);
        }
        catch (Exception ex)
        {
            log?.Invoke($"Sound is off: {ex.Message}");
            return null;
        }
    }

    public abstract void Dispose();
}

/// <summary>
/// Windows: streams through the classic waveOut API in winmm.dll, which every version of Windows has.
/// Four short buffers keep the delay between a click and its sound to about a tenth of a second.
/// </summary>
internal sealed class WaveOutOutput : SoundOutput
{
    private const int BufferSamples = 768;
    private const int BufferCount = 4;
    private const int WhdrDone = 0x1;

    private readonly Mixer _mixer;
    private readonly Thread _thread;
    private readonly IntPtr _device;
    private readonly IntPtr[] _headers = new IntPtr[BufferCount];
    private readonly IntPtr[] _data = new IntPtr[BufferCount];
    private readonly short[] _scratch = new short[BufferSamples];
    private readonly int _flagsOffset = (int)Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.Flags));
    private readonly int _headerSize = Marshal.SizeOf<WaveHeader>();
    private volatile bool _stopping;

    public WaveOutOutput(Mixer mixer)
    {
        _mixer = mixer;
        var format = new WaveFormat
        {
            FormatTag = 1, // PCM
            Channels = 1,
            SamplesPerSec = Synth.SampleRate,
            AvgBytesPerSec = Synth.SampleRate * 2,
            BlockAlign = 2,
            BitsPerSample = 16,
            Size = 0,
        };
        int result = waveOutOpen(out _device, WaveMapper, ref format, IntPtr.Zero, IntPtr.Zero, 0);
        if (result != 0) throw new InvalidOperationException($"waveOutOpen failed with code {result}.");

        for (int i = 0; i < BufferCount; i++)
        {
            _data[i] = Marshal.AllocHGlobal(BufferSamples * 2);
            _headers[i] = Marshal.AllocHGlobal(_headerSize);
            Marshal.StructureToPtr(new WaveHeader { Data = _data[i], BufferLength = BufferSamples * 2 }, _headers[i], false);
            waveOutPrepareHeader(_device, _headers[i], _headerSize);
        }

        _thread = new Thread(Pump) { IsBackground = true, Name = "Gorilla sound", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    private void Pump()
    {
        try
        {
            for (int i = 0; i < BufferCount; i++) Fill(i);
            while (!_stopping)
            {
                bool wrote = false;
                for (int i = 0; i < BufferCount && !_stopping; i++)
                {
                    if ((Marshal.ReadInt32(_headers[i], _flagsOffset) & WhdrDone) == 0) continue;
                    Fill(i);
                    wrote = true;
                }
                if (!wrote) Thread.Sleep(4);
            }
        }
        catch (Exception)
        {
            // Sound is a nice-to-have: a failure here must never take the show down.
        }
    }

    private void Fill(int i)
    {
        _mixer.Render(_scratch);
        Marshal.Copy(_scratch, 0, _data[i], BufferSamples);
        waveOutWrite(_device, _headers[i], _headerSize);
    }

    public override void Dispose()
    {
        _stopping = true;
        // If the sound thread is stuck, leave the buffers alone rather than free them under it.
        // The app is closing, so Windows takes them back anyway.
        if (!_thread.Join(500)) return;
        waveOutReset(_device);
        for (int i = 0; i < BufferCount; i++)
        {
            waveOutUnprepareHeader(_device, _headers[i], _headerSize);
            Marshal.FreeHGlobal(_headers[i]);
            Marshal.FreeHGlobal(_data[i]);
        }
        waveOutClose(_device);
    }

    private const uint WaveMapper = 0xFFFFFFFF;

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort FormatTag;
        public ushort Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WaveHeader
    {
        public IntPtr Data;
        public int BufferLength;
        public int BytesRecorded;
        public IntPtr User;
        public int Flags;
        public int Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutOpen(out IntPtr device, uint deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, int flags);

    [DllImport("winmm.dll")]
    private static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutWrite(IntPtr device, IntPtr header, int size);

    [DllImport("winmm.dll")]
    private static extern int waveOutReset(IntPtr device);

    [DllImport("winmm.dll")]
    private static extern int waveOutClose(IntPtr device);
}

/// <summary>
/// Linux (and macOS if one is around): pipes raw samples into a command-line player that's already installed,
/// trying PulseAudio/PipeWire's paplay first, then ALSA's aplay. Samples are written at the speed they play,
/// a little ahead, so a click is heard right away instead of after a long queue.
/// </summary>
internal sealed class PipeOutput : SoundOutput
{
    private const int ChunkSamples = 512;
    private static readonly double LeadSeconds = 0.08;

    /// <summary>A player that dies this soon after starting probably never reached a sound device, so try the next one.</summary>
    private static readonly TimeSpan EarlyExit = TimeSpan.FromSeconds(3);

    private static readonly (string File, string Args)[] Players =
    [
        ("paplay", $"--raw --format=s16le --rate={Synth.SampleRate} --channels=1 --latency-msec=60"),
        ("aplay", $"-q -t raw -f S16_LE -r {Synth.SampleRate} -c 1 --buffer-time=80000 -"),
    ];

    private readonly Mixer _mixer;
    private readonly Action<string>? _log;
    private readonly Thread _thread;
    private readonly object _gate = new();
    private Process _process;
    private int _player;
    private volatile bool _stopping;

    private PipeOutput(Mixer mixer, Process process, int player, Action<string>? log)
    {
        _mixer = mixer;
        _process = process;
        _player = player;
        _log = log;
        _thread = new Thread(Pump) { IsBackground = true, Name = "Gorilla sound", Priority = ThreadPriority.AboveNormal };
        _thread.Start();
    }

    public static PipeOutput? TryStart(Mixer mixer, Action<string>? log)
    {
        for (int i = 0; i < Players.Length; i++)
        {
            if (Launch(i, log) is { } process) return new PipeOutput(mixer, process, i, log);
        }
        log?.Invoke("Sound is off: neither paplay nor aplay could be started.");
        return null;
    }

    /// <summary>Starts player <paramref name="index"/>, or returns null if it isn't installed or quits straight away.</summary>
    private static Process? Launch(int index, Action<string>? log)
    {
        var (file, args) = Players[index];
        try
        {
            var process = Process.Start(new ProcessStartInfo(file, args)
            {
                RedirectStandardInput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (process is null) return null;
            process.ErrorDataReceived += (_, _) => { };
            process.BeginErrorReadLine();
            // A player that can't reach a sound device usually quits straight away.
            if (process.WaitForExit(150))
            {
                log?.Invoke($"{file} quit right away (code {process.ExitCode}).");
                process.Dispose();
                return null;
            }
            return process;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null; // Not installed.
        }
    }

    private void Pump()
    {
        try
        {
            while (!_stopping)
            {
                var started = Stopwatch.StartNew();
                Stream(_process);
                if (_stopping) return;

                // The player went away. If it went quickly, it most likely never had a device: try the next one.
                string name = Players[_player].File;
                int code = SafeExitCode(_process);
                if (started.Elapsed > EarlyExit)
                {
                    _log?.Invoke($"Sound stopped: {name} quit (code {code}).");
                    return;
                }
                _log?.Invoke($"{name} quit early (code {code}), trying the next player.");
                Process? next = null;
                int player = _player;
                while (next is null && ++player < Players.Length) next = Launch(player, _log);
                if (next is null)
                {
                    _log?.Invoke("Sound is off: no player kept running.");
                    return;
                }
                lock (_gate)
                {
                    if (_stopping)
                    {
                        Kill(next);
                        return;
                    }
                    _process.Dispose();
                    _process = next;
                    _player = player;
                }
            }
        }
        catch (Exception)
        {
            // Sound is a nice-to-have: a failure here must never take the show down.
        }
    }

    /// <summary>Feeds samples to <paramref name="process"/> until it exits or the app closes.</summary>
    private void Stream(Process process)
    {
        var samples = new short[ChunkSamples];
        var bytes = new byte[ChunkSamples * 2];
        var clock = Stopwatch.StartNew();
        long written = 0;
        try
        {
            var stdin = process.StandardInput.BaseStream;
            while (!_stopping && !process.HasExited)
            {
                double ahead = (double)written / Synth.SampleRate - clock.Elapsed.TotalSeconds;
                if (ahead > LeadSeconds)
                {
                    Thread.Sleep(5);
                    continue;
                }
                // If the computer stalled, skip ahead rather than playing a backlog late.
                if (ahead < -0.25) written = (long)(clock.Elapsed.TotalSeconds * Synth.SampleRate);

                _mixer.Render(samples);
                MemoryMarshal.AsBytes(samples.AsSpan()).CopyTo(bytes);
                stdin.Write(bytes, 0, bytes.Length);
                stdin.Flush();
                written += ChunkSamples;
            }
        }
        catch (IOException)
        {
            // The player went away; the caller decides what's next.
        }
        try
        {
            process.WaitForExit(200);
        }
        catch (Exception)
        {
        }
    }

    private static int SafeExitCode(Process process)
    {
        try
        {
            return process.HasExited ? process.ExitCode : -1;
        }
        catch (Exception)
        {
            return -1;
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            if (!process.HasExited) process.Kill();
        }
        catch (Exception)
        {
        }
        process.Dispose();
    }

    public override void Dispose()
    {
        lock (_gate)
        {
            _stopping = true;
        }
        _thread.Join(500);
        // Killing the player unblocks a write that's stuck; the thread catches whatever that throws.
        lock (_gate)
        {
            try
            {
                if (!_process.HasExited) _process.Kill();
            }
            catch (Exception)
            {
            }
            if (!_thread.IsAlive) _process.Dispose();
        }
    }
}
