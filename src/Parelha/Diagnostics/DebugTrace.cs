using System.Diagnostics;
using System.IO;

namespace Parelha.Diagnostics;

/// <summary>Rastro temporário para diagnóstico (só em Debug). Não grava quadros — apenas texto.</summary>
internal static class DebugTrace
{
    private static readonly string Path =
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "parelha-trace.log");

    [Conditional("DEBUG")]
    public static void Log(string message)
    {
        try
        {
            File.AppendAllText(Path, $"{DateTime.Now:HH:mm:ss.fff} [t{Environment.CurrentManagedThreadId}] {message}{Environment.NewLine}");
        }
        catch
        {
            // diagnóstico nunca pode derrubar o app
        }
    }
}
