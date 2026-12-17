using Greed.Platform;

namespace GreedAvalonia.Tests;

// Mirrors the Linux launch rules of SPT Mod Manager (electron/launch.ts).
public class SptProcessesTests
{
    static Func<string, string?> PathWith(params string[] names) =>
        n => names.Contains(n) ? "/usr/bin/" + n : null;

    [Fact]
    public void Terminal_PrefersTerminalEnvVar_FirstWordOnly()
    {
        Assert.Equal("/usr/bin/kitty", SptProcesses.FindTerminal("kitty --single-instance", PathWith("kitty", "xterm")));
    }

    [Fact]
    public void Terminal_FallsBackToKnownList_WhenEnvMissingOrNotInstalled()
    {
        Assert.Equal("/usr/bin/konsole", SptProcesses.FindTerminal("ghostty", PathWith("konsole", "xterm")));
        Assert.Equal("/usr/bin/xdg-terminal-exec", SptProcesses.FindTerminal(null, PathWith("xterm", "xdg-terminal-exec")));
    }

    [Fact]
    public void Terminal_NullWhenNoneInstalled()
    {
        Assert.Null(SptProcesses.FindTerminal(null, PathWith()));
    }

    [Theory]
    [InlineData("/usr/bin/kitty", new[] { "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/foot", new[] { "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/xdg-terminal-exec", new[] { "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/gnome-terminal", new[] { "--", "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/ptyxis", new[] { "--", "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/wezterm", new[] { "start", "--cwd", "/g", "--", "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/xfce4-terminal", new[] { "-x", "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/konsole", new[] { "-e", "/g/SPT.Server.Linux" })]
    [InlineData("/usr/bin/xterm", new[] { "-e", "/g/SPT.Server.Linux" })]
    public void TerminalArgs_PerTerminal_ExeIsSingleArgument(string terminal, string[] expected)
    {
        Assert.Equal(expected, SptProcesses.TerminalArgs(terminal, "/g/SPT.Server.Linux"));
    }

    [Fact]
    public void LinuxCommand_ConsoleAppGoesThroughTerminal()
    {
        var cmd = SptProcesses.LinuxStartCommand("/g/SPT.Server.Linux", isConsole: true, terminal: "/usr/bin/kitty");
        Assert.Equal("/usr/bin/kitty", cmd.File);
        Assert.Equal(new[] { "/g/SPT.Server.Linux" }, cmd.Args);
        Assert.False(cmd.NoTerminal);
    }

    [Fact]
    public void LinuxCommand_GuiAppStartsDirectly()
    {
        var cmd = SptProcesses.LinuxStartCommand("/g/SPT.Launcher.Linux", isConsole: false, terminal: "/usr/bin/kitty");
        Assert.Equal("/g/SPT.Launcher.Linux", cmd.File);
        Assert.Empty(cmd.Args);
        Assert.False(cmd.NoTerminal);
    }

    [Fact]
    public void LinuxCommand_ConsoleAppWithoutTerminal_RunsDirectlyAndFlagsIt()
    {
        var cmd = SptProcesses.LinuxStartCommand("/g/SPT.Server.Linux", isConsole: true, terminal: null);
        Assert.Equal("/g/SPT.Server.Linux", cmd.File);
        Assert.True(cmd.NoTerminal);
    }

    [Theory]
    [InlineData("/mnt/g/SPT_Runtime/SPT.Server.Linux\0", "", true)]
    [InlineData("./SPT.Server.Linux\0", "", true)]
    [InlineData("/usr/bin/kitty\0/mnt/g/SPT_Runtime/SPT.Server.Linux\0", "", false)] // terminal window
    [InlineData("grep\0SPT.Server.Linux\0", "", false)]
    [InlineData("", "SPT.Server.Linu", true)]  // zombie: only comm, cut to 15 chars
    [InlineData("", "kitty", false)]
    public void ProcessMatch_UsesArgv0Only(string cmdline, string comm, bool expected)
    {
        Assert.Equal(expected, SptProcesses.IsProcessNamed(cmdline, comm, "SPT.Server.Linux"));
    }

    [Fact]
    public void ProcessMatch_WineWindowsPath()
    {
        Assert.True(SptProcesses.IsProcessNamed(@"Z:\mnt\g\SPT_Runtime\SPT.Server.exe" + "\0", "", "SPT.Server.exe"));
    }

    [Fact]
    public void FindPids_ScansProcDirectory()
    {
        string proc = Directory.CreateTempSubdirectory("proc").FullName;
        try
        {
            void Fake(string pid, string cmdline)
            {
                Directory.CreateDirectory(Path.Combine(proc, pid));
                File.WriteAllText(Path.Combine(proc, pid, "cmdline"), cmdline);
            }
            Fake("10", "/g/SPT_Runtime/SPT.Server.Linux\0");
            Fake("11", "/usr/bin/kitty\0/g/SPT_Runtime/SPT.Server.Linux\0");
            Fake("12", "/g/SPT_Runtime/SPT.Launcher.Linux\0");
            Directory.CreateDirectory(Path.Combine(proc, "self"));

            Assert.Equal(new[] { 10 }, SptProcesses.FindPidsLinux("SPT.Server.Linux", proc));
            Assert.Equal(new[] { 12 }, SptProcesses.FindPidsLinux("SPT.Launcher.Linux", proc));
            Assert.Empty(SptProcesses.FindPidsLinux("EscapeFromTarkov.exe", proc));
        }
        finally { Directory.Delete(proc, true); }
    }

    [Fact]
    public void FindPids_MissingProc_ReturnsEmpty()
    {
        Assert.Empty(SptProcesses.FindPidsLinux("SPT.Server.Linux", "/nonexistent-proc-dir"));
    }

    [Fact]
    public void ExecutableNames_PerPlatform()
    {
        Assert.Equal("SPT.Server.Linux", SptProcesses.ServerExecutable(isLinux: true));
        Assert.Equal("SPT.Launcher.Linux", SptProcesses.LauncherExecutable(isLinux: true));
        Assert.Equal("SPT.Server.exe", SptProcesses.ServerExecutable(isLinux: false));
        Assert.Equal("SPT.Launcher.exe", SptProcesses.LauncherExecutable(isLinux: false));
    }

    [Fact]
    public async Task WaitForTerminal_FailsOnQuickNonZeroExit()
    {
        var p = System.Diagnostics.Process.Start("sh", ["-c", "exit 3"]);
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => SptProcesses.WaitForTerminalAsync(p, "sh", 1500));
        Assert.Contains("3", ex.Message);
    }

    [Fact]
    public async Task WaitForTerminal_OkOnZeroExit_AndOnStillRunning()
    {
        await SptProcesses.WaitForTerminalAsync(System.Diagnostics.Process.Start("true")!, "true", 1500);
        var sleeper = System.Diagnostics.Process.Start("sleep", "5")!;
        try { await SptProcesses.WaitForTerminalAsync(sleeper, "sleep", 300); }
        finally { sleeper.Kill(); }
    }
}
