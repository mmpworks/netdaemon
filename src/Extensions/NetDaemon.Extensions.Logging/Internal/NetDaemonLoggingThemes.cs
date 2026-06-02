using MMP.Herald.Output.Rendering.Themes;
using MMP.Herald.Serilog.Configuration;

namespace NetDaemon.Extensions.Logging.Internal;

// HERALD-MIGRATION GAP (REAL, undocumented in the runbook):
//
// The original NetDaemon theme was a hand-built Serilog console theme that mapped
// every ConsoleThemeStyle (Text, LevelInformation, LevelError, String, ...) to a
// specific ConsoleColor (SystemConsoleTheme) or raw ANSI escape (AnsiConsoleTheme).
// Those types live in Serilog.Sinks.SystemConsole.Themes — a namespace the
// MMP.Herald.Serilog 0.12.5 facade does NOT ship. There is:
//   - no ConsoleThemeStyle enum / SystemConsoleThemeStyle struct,
//   - no constructible SystemConsoleTheme(Dictionary<...>) / AnsiConsoleTheme(Dictionary<...>),
//   - no abstract ConsoleTheme base type.
// Herald exposes only a small set of FIXED presets via the static
// MMP.Herald.Serilog.Configuration.ConsoleTheme factory, each returning an
// IConsoleTheme. There is no seam to supply a per-style colour map, so the bespoke
// palette below cannot be reproduced. We map to the nearest Herald preset:
//   - "ansi"/colored  -> ConsoleTheme.Literate (colourful, ANSI)
//   - "system"        -> ConsoleTheme.Literate (closest colour preset; the exact
//                        ConsoleColor mapping is not reproducible)
//   - anything else   -> ConsoleTheme.Grayscale (no colour)
// The exact greens/blues/escape codes are LOST. This is a behavioural gap, not a
// drop-in carry-over.
internal static class NetDaemonLoggingThemes
{
    public static class NetDaemonConsoleThemes
    {
        // Nearest Herald presets standing in for the original hand-built palettes.
        private static IConsoleTheme SystemTheme { get; } = ConsoleTheme.Literate;

        private static IConsoleTheme AnsiTheme { get; } = ConsoleTheme.Literate;

        public static IConsoleTheme GetThemeByType(string type)
        {
            return string.Equals(type, "system", StringComparison.OrdinalIgnoreCase) ? SystemTheme : AnsiTheme;
        }
    }
}
