using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CopySyncGUI.Services;

/// <summary>
/// Runs robocopy.exe with the given arguments and reports its output line by line.
/// The per-file percentages robocopy writes with carriage returns are reported as progress
/// instead of as lines.
/// </summary>
public sealed partial class RobocopyRunner
{
    private Process? _process;
    private bool _stopped;

    /// <summary>A line of output. Raised on a background thread.</summary>
    public event Action<string>? LineReceived;

    /// <summary>Progress of the current file, 0-100. Raised on a background thread.</summary>
    public event Action<double>? ProgressReceived;

    public bool IsRunning => _process is { HasExited: false };

    static RobocopyRunner() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <summary>Runs robocopy and returns its exit code, or -1 when it was stopped.</summary>
    public async Task<int> RunAsync(string arguments, CancellationToken cancellationToken = default)
    {
        if (IsRunning)
            throw new InvalidOperationException("A job is already running.");

        // Robocopy writes in the console's OEM code page (850 on Danish Windows, 437 in the US).
        Encoding encoding;
        try { encoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); }
        catch { encoding = Encoding.Default; }

        var psi = new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.SystemDirectory, "robocopy.exe"),
            Arguments = arguments,
            WorkingDirectory = Program.JobWorkingFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = encoding,
            StandardErrorEncoding = encoding,
        };

        _stopped = false;
        using var process = new Process { StartInfo = psi };
        _process = process;
        try
        {
            process.Start();
            using var reg = cancellationToken.Register(Stop);

            var stdout = PumpAsync(process.StandardOutput);
            var stderr = PumpAsync(process.StandardError);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).ConfigureAwait(false);

            return _stopped ? -1 : process.ExitCode;
        }
        finally
        {
            _process = null;
        }
    }

    public void Stop()
    {
        _stopped = true;
        try { _process?.Kill(entireProcessTree: true); }
        catch (InvalidOperationException) { /* already exited */ }
    }

    private async Task PumpAsync(StreamReader reader)
    {
        var buffer = new char[4096];
        var segment = new StringBuilder();
        // True when something (a line or a percentage) was reported since the last line end,
        // so the "\n" of "\r\n" doesn't add an empty line.
        bool emittedSinceLineEnd = false;

        int read;
        while ((read = await reader.ReadAsync(buffer).ConfigureAwait(false)) > 0)
        {
            for (int i = 0; i < read; i++)
            {
                char c = buffer[i];
                if (c == '\r')
                {
                    if (segment.Length > 0)
                    {
                        Emit(segment.ToString());
                        emittedSinceLineEnd = true;
                    }
                    segment.Clear();
                }
                else if (c == '\n')
                {
                    if (segment.Length > 0 || !emittedSinceLineEnd)
                        Emit(segment.ToString());
                    segment.Clear();
                    emittedSinceLineEnd = false;
                }
                else
                {
                    segment.Append(c);
                }
            }
        }
        if (segment.Length > 0)
            Emit(segment.ToString());
    }

    private void Emit(string text)
    {
        var match = PercentRegex().Match(text);
        if (match.Success)
        {
            if (double.TryParse(match.Groups[1].Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
                ProgressReceived?.Invoke(pct);
            return;
        }
        LineReceived?.Invoke(text.TrimEnd());
    }

    [GeneratedRegex(@"^\s*(\d+(?:[.,]\d+)?)%\s*$")]
    private static partial Regex PercentRegex();
}
