using Parelha.Capture;
using Parelha.Resources;

namespace Parelha.UI;

/// <summary>Texto (em português) de cada estado de fonte, compartilhado pela lista e pelo overlay F3.</summary>
public static class SourceStateText
{
    public static string Of(SourceState state, string? errorMessage = null) => state switch
    {
        SourceState.Capturing => Strings.StateCapturing,
        SourceState.NoFrames => Strings.StateNoFrames,
        SourceState.Minimized => Strings.StateMinimized,
        SourceState.Closed => Strings.StateClosed,
        SourceState.Error => $"{Strings.StateError}: {errorMessage}",
        _ => Strings.StateIdle
    };
}
