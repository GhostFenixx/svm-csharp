using System.Diagnostics;

namespace Greed.Platform;

/// <summary>
/// Starting, detecting and closing the SPT server and launcher on Windows and Linux.
/// The Linux rules follow SPT Mod Manager (electron/launch.ts):
/// - SPT.Server.Linux is a console app: started detached without a terminal it runs
///   invisibly, so it is opened in a terminal emulator (what the SPT Installer's
///   .desktop file does with Terminal=true). The launcher is a GUI app and starts directly.
/// - "Is it running?" looks only at argv[0] in /proc, so the terminal window
///   (kitty .../SPT.Server.Linux) or a grep never count as the server.
/// </summary>
public static class SptProcesses
{
    public static string ServerExecutable(bool isLinux) => isLinux ? "SPT.Server.Linux" : "SPT.Server.exe";
    public static string LauncherExecutable(bool isLinux) => isLinux ? "SPT.Launcher.Linux" : "SPT.Launcher.exe";

    /// <summary>Searched in this order when $TERMINAL is unset or not installed.</summary>
    public static readonly string[] KnownTerminals =
    [
        "xdg-terminal-exec",
        "x-terminal-emulator",
        "konsole",
        "gnome-terminal",
        "ptyxis",
        "kitty",
        "alacritty",
        "foot",
        "wezterm",
        "xfce4-terminal",
        "xterm",
    ];

    /// <summary>Path of the terminal to use, or null. <paramref name="onPath"/> resolves a name on PATH.</summary>
    public static string FindTerminal(string terminalEnv, Func<string, string> onPath)
    {
        string preferred = terminalEnv?.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (!string.IsNullOrEmpty(preferred) && onPath(preferred) is string found)
            return found;
        foreach (string name in KnownTerminals)
        {
            if (onPath(name) is string known)
                return known;
        }
        return null;
    }

    /// <summary>Arguments for the terminal to run the exe. The exe is always a single argument, no shell.</summary>
    public static string[] TerminalArgs(string terminal, string exe) => Path.GetFileName(terminal) switch
    {
        "xdg-terminal-exec" or "kitty" or "foot" => [exe],
        "gnome-terminal" or "ptyxis" => ["--", exe],
        // wezterm opens in its own folder; the server resolves SPT_Data and user/ relative to its working dir.
        "wezterm" => ["start", "--cwd", Path.GetDirectoryName(exe), "--", exe],
        "xfce4-terminal" => ["-x", exe],
        // konsole, alacritty, xterm, x-terminal-emulator and whatever $TERMINAL is: -e is the convention.
        _ => ["-e", exe],
    };

    public readonly record struct StartCommand(string File, string[] Args, bool NoTerminal);

    public static StartCommand LinuxStartCommand(string exe, bool isConsole, string terminal)
    {
        if (!isConsole || terminal == null)
            return new StartCommand(exe, [], isConsole && terminal == null);
        return new StartCommand(terminal, TerminalArgs(terminal, exe), false);
    }

    /// <summary>
    /// cmdline: raw /proc/&lt;pid&gt;/cmdline (NUL separated). comm: /proc/&lt;pid&gt;/comm.
    /// Under Wine/Proton argv[0] is the Windows path (Z:\...\X.exe), hence both separators.
    /// </summary>
    public static bool IsProcessNamed(string cmdline, string comm, string name)
    {
        if (!string.IsNullOrEmpty(cmdline))
            return string.Equals(BaseName(cmdline.Split('\0')[0]), name, StringComparison.OrdinalIgnoreCase);
        // No cmdline (zombie, kernel thread): only comm is left, which the kernel cuts to 15 chars.
        string target = name.Length > 15 ? name[..15] : name;
        return string.Equals(comm.Trim(), target, StringComparison.OrdinalIgnoreCase);
    }

    static string BaseName(string path)
    {
        int i = path.LastIndexOfAny(['/', '\\']);
        return i < 0 ? path : path[(i + 1)..];
    }

    public static List<int> FindPidsLinux(string name, string procDir = "/proc")
    {
        var pids = new List<int>();
        IEnumerable<string> entries;
        try
        {
            entries = Directory.EnumerateDirectories(procDir);
        }
        catch (Exception)
        {
            return pids; // when in doubt, report "not running": blocking the user would be worse
        }
        foreach (string dir in entries)
        {
            if (!int.TryParse(Path.GetFileName(dir), out int pid))
                continue;
            try
            {
                string cmdline = File.ReadAllText(Path.Combine(dir, "cmdline"));
                string comm = cmdline.Length > 0 ? "" : File.ReadAllText(Path.Combine(dir, "comm"));
                if (IsProcessNamed(cmdline, comm, name))
                    pids.Add(pid);
            }
            catch (Exception)
            {
                // the process went away mid-read, or belongs to another user
            }
        }
        pids.Sort();
        return pids;
    }

    /// <summary>
    /// Process.Start only says exec succeeded. A terminal that rejects its arguments or
    /// can't reach the display opens and dies at once; a non-zero exit within the grace
    /// period is a failure. Exit code 0 is fine (gnome-terminal hands the window to its server).
    /// </summary>
    public static async Task WaitForTerminalAsync(Process process, string name, int graceMs = 1500)
    {
        using var cts = new CancellationTokenSource(graceMs);
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            return; // still running after the grace period: it opened
        }
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Couldn't open the terminal ({name} exited with code {process.ExitCode}).");
    }

    static string FindOnPath(string name)
    {
        if (name.Contains('/'))
            return File.Exists(name) ? name : null;
        foreach (string dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = Path.Combine(dir, name);
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }

    /// <summary>
    /// Starts an SPT executable from its own folder (the server resolves SPT_Data and user/ relative
    /// to the working directory). Returns true when a console app had to run without a terminal.
    /// </summary>
    public static async Task<bool> StartAsync(string exe, bool isConsole)
    {
        string workDir = Path.GetDirectoryName(exe);
        if (!OperatingSystem.IsLinux())
        {
            Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = workDir });
            return false;
        }

        var cmd = LinuxStartCommand(exe, isConsole, FindTerminal(Environment.GetEnvironmentVariable("TERMINAL"), FindOnPath));
        var psi = new ProcessStartInfo(cmd.File) { WorkingDirectory = workDir, UseShellExecute = false };
        foreach (string arg in cmd.Args)
            psi.ArgumentList.Add(arg);
        var process = Process.Start(psi) ?? throw new InvalidOperationException($"Couldn't start {cmd.File}.");
        if (cmd.File != exe)
            await WaitForTerminalAsync(process, Path.GetFileName(cmd.File));
        return cmd.NoTerminal;
    }

    public static bool IsRunning(string exe)
    {
        if (OperatingSystem.IsLinux())
            return FindPidsLinux(Path.GetFileName(exe)).Count > 0;
        return FindWindows(exe).Any();
    }

    /// <summary>Kills every process started from <paramref name="exe"/>. Returns how many were closed.</summary>
    public static int Close(string exe)
    {
        int closed = 0;
        IEnumerable<Process> targets = OperatingSystem.IsLinux()
            ? FindPidsLinux(Path.GetFileName(exe)).Select(TryGetProcess).Where(p => p != null)
            : FindWindows(exe);
        foreach (Process process in targets)
        {
            try
            {
                process.Kill();
                closed++;
            }
            catch (Exception)
            {
                // already gone, or not ours to kill
            }
        }
        return closed;
    }

    static Process TryGetProcess(int pid)
    {
        try { return Process.GetProcessById(pid); }
        catch (ArgumentException) { return null; }
    }

    // Same check as the original Greed: name match plus the exact module path, so another
    // SPT install's server isn't touched.
    static IEnumerable<Process> FindWindows(string exe)
    {
        foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe)))
        {
            string module = null;
            try { module = process.MainModule?.FileName; }
            catch (Exception) { }
            if (string.Equals(module, exe, StringComparison.OrdinalIgnoreCase))
                yield return process;
        }
    }
}
