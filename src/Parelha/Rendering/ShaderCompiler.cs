using System.Runtime.InteropServices;
using System.Text;
using Parelha.Interop;

namespace Parelha.Rendering;

/// <summary>Compila HLSL em tempo de execução usando o d3dcompiler_47.dll do sistema.</summary>
internal static class ShaderCompiler
{
    public static byte[] Compile(string source, string entryPoint, string profile)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(source);
        int hr = NativeMethods.D3DCompile(
            bytes, (nuint)bytes.Length, "parelha.hlsl", IntPtr.Zero, IntPtr.Zero,
            entryPoint, profile, 0, 0, out IntPtr codePtr, out IntPtr errorPtr);

        if (hr < 0)
        {
            string message = "falha ao compilar shader";
            if (errorPtr != IntPtr.Zero)
            {
                var errBlob = (ID3DBlob)Marshal.GetObjectForIUnknown(errorPtr);
                message = Marshal.PtrToStringAnsi(errBlob.GetBufferPointer(), (int)errBlob.GetBufferSize()) ?? message;
                Marshal.Release(errorPtr);
            }
            throw new InvalidOperationException($"HLSL ({entryPoint}): {message}");
        }

        try
        {
            var blob = (ID3DBlob)Marshal.GetObjectForIUnknown(codePtr);
            var result = new byte[(int)blob.GetBufferSize()];
            Marshal.Copy(blob.GetBufferPointer(), result, 0, result.Length);
            return result;
        }
        finally
        {
            Marshal.Release(codePtr);
            if (errorPtr != IntPtr.Zero)
                Marshal.Release(errorPtr);
        }
    }
}
