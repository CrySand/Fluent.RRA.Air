using System.Runtime.InteropServices;

namespace Fluent.RRA.Air;

/// <summary>P/Invoke surface for the minimal Air host DLL (launch + config.ini server channel).</summary>
internal static class HostNative
{
    private const string Library = "Fluent.RRA.Air.Host.dll";

    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)]
    internal delegate void EventCallback(uint kind, string text, IntPtr userData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct Config
    {
        public uint Size;
        public string BackupDirectory;
        public EventCallback? Event;
        public IntPtr UserData;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct StartRequest
    {
        public uint Size;
        public string GamePath;
        public int ServerKind;
        public int WindowMode;
        public int Width;
        public int Height;
        public uint OverrideResolution;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct State
    {
        public uint Size;
        public uint Running;
        public uint ProcessAlive;
        public uint ProcessId;
        public ulong ExitCode;
        public uint LastError;
    }

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern uint AirHost_GetAbiVersion();

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern int AirHost_Create(ref Config config, out IntPtr handle);

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern void AirHost_Destroy(IntPtr handle);

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern int AirHost_Start(IntPtr handle, ref StartRequest request);

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern int AirHost_Poll(IntPtr handle, ref State state);

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern void AirHost_Stop(IntPtr handle, int terminateProcess, [MarshalAs(UnmanagedType.LPWStr)] string? reason);

    [DllImport(Library, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
    internal static extern int AirHost_ConvertServer(IntPtr handle, [MarshalAs(UnmanagedType.LPWStr)] string? gameExecutablePath, int serverKind);
}
