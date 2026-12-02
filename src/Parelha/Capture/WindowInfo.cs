namespace Parelha.Capture;

public sealed record WindowInfo(IntPtr Handle, string Title, string ProcessName, uint ProcessId)
{
    public override string ToString() => $"{Title}  —  {ProcessName}";
}
