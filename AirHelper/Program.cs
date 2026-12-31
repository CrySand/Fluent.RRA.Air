using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace Fluent.RRA.Air.Helper;

internal static class Program
{
    private static StreamWriter? output;
    private static readonly object writeGate = new();

    private static class PipeLabel
    {
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(
            string stringSecurityDescriptor, uint revision, out IntPtr securityDescriptor, out uint size);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool SetKernelObjectSecurity(IntPtr handle, uint securityInformation, IntPtr securityDescriptor);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        public static void SetLowIntegrity(IntPtr pipeHandle)
        {
            // The DACL grants the interactive user; the mandatory label must also
            // permit the medium-IL GUI to write to this elevated server object.
            const uint labelSecurityInformation = 0x10;
            if (!ConvertStringSecurityDescriptorToSecurityDescriptorW("S:(ML;;NW;;;LW)", 1, out var descriptor, out _))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                if (!SetKernelObjectSecurity(pipeHandle, labelSecurityInformation, descriptor))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { LocalFree(descriptor); }
        }
    }

    private static void Send(object message)
    {
        lock (writeGate)
        {
            output?.WriteLine(JsonSerializer.Serialize(message));
            output?.Flush();
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        var pipeName = "";
        for (var i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "--pipe") pipeName = args[i + 1];
        }
        if (string.IsNullOrWhiteSpace(pipeName) || pipeName.IndexOfAny(['\\', '/', ' ']) >= 0)
        {
            return 2;
        }

        try
        {
            var pipeSecurity = new PipeSecurity();
            pipeSecurity.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User!,
                PipeAccessRights.ReadWrite, AccessControlType.Allow));
            pipeSecurity.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
                PipeAccessRights.ReadWrite, AccessControlType.Allow));
            using var pipe = NamedPipeServerStreamAcl.Create(pipeName, PipeDirection.InOut, 1,
                PipeTransmissionMode.Byte, PipeOptions.None, 65536, 65536, pipeSecurity);
            PipeLabel.SetLowIntegrity(pipe.SafePipeHandle.DangerousGetHandle());
            pipe.WaitForConnection();
            using var reader = new StreamReader(pipe, new UTF8Encoding(false), false, 65536, leaveOpen: true);
            using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 65536, leaveOpen: true) { AutoFlush = true };
            output = writer;

            var baseDirectory = AppContext.BaseDirectory;
            HostNative.EventCallback callback = (kind, text, _) => Send(new { type = "event", kind, text = text ?? "" });
            var config = new HostNative.Config
            {
                Size = (uint)Marshal.SizeOf<HostNative.Config>(),
                BackupDirectory = Path.Combine(baseDirectory, "backups"),
                Event = callback,
            };
            var created = HostNative.AirHost_Create(ref config, out var host);
            Send(new { type = "ready", abi = HostNative.AirHost_GetAbiVersion(), hostResult = created });
            if (created != 0 || host == IntPtr.Zero)
            {
                return 3;
            }

            try
            {
                while (reader.ReadLine() is { } line)
                {
                    JsonDocument document;
                    try { document = JsonDocument.Parse(line); }
                    catch (JsonException) { continue; }
                    using (document)
                    {
                        var root = document.RootElement;
                        if (!root.TryGetProperty("id", out var idValue) || !root.TryGetProperty("command", out var commandValue))
                        {
                            continue;
                        }
                        var id = idValue.GetInt32();
                        var command = commandValue.GetString() ?? "";
                        var payload = root.TryGetProperty("payload", out var p) ? p : default;
                        var shutdown = false;
                        try
                        {
                            switch (command)
                            {
                                case "hello":
                                    Send(new { type = "response", id, result = 0, data = new { abi = HostNative.AirHost_GetAbiVersion() } });
                                    break;
                                case "start":
                                {
                                    var request = new HostNative.StartRequest
                                    {
                                        Size = (uint)Marshal.SizeOf<HostNative.StartRequest>(),
                                        GamePath = payload.GetProperty("gamePath").GetString() ?? "",
                                        ServerKind = payload.GetProperty("serverKind").GetInt32(),
                                        WindowMode = payload.TryGetProperty("windowMode", out var wm) ? wm.GetInt32() : 0,
                                        Width = payload.TryGetProperty("width", out var w) ? w.GetInt32() : 1920,
                                        Height = payload.TryGetProperty("height", out var h) ? h.GetInt32() : 1080,
                                        OverrideResolution = payload.TryGetProperty("overrideResolution", out var ov) && ov.GetBoolean() ? 1u : 0u,
                                    };
                                    var result = HostNative.AirHost_Start(host, ref request);
                                    Send(new { type = "response", id, result, data = new { } });
                                    break;
                                }
                                case "poll":
                                {
                                    var state = new HostNative.State { Size = (uint)Marshal.SizeOf<HostNative.State>() };
                                    var result = HostNative.AirHost_Poll(host, ref state);
                                    Send(new
                                    {
                                        type = "response", id, result,
                                        data = new
                                        {
                                            running = state.Running, processAlive = state.ProcessAlive,
                                            processId = state.ProcessId, exitCode = state.ExitCode, lastError = state.LastError,
                                        },
                                    });
                                    break;
                                }
                                case "stop":
                                {
                                    var terminate = payload.TryGetProperty("terminate", out var t) && t.GetBoolean();
                                    var reason = payload.TryGetProperty("reason", out var r) ? r.GetString() ?? "" : "";
                                    HostNative.AirHost_Stop(host, terminate ? 1 : 0, reason);
                                    Send(new { type = "response", id, result = 0, data = new { } });
                                    break;
                                }
                                case "convert-server":
                                {
                                    var gamePath = payload.GetProperty("gamePath").GetString();
                                    var serverKind = payload.GetProperty("serverKind").GetInt32();
                                    var result = HostNative.AirHost_ConvertServer(host, gamePath, serverKind);
                                    Send(new { type = "response", id, result, data = new { } });
                                    break;
                                }
                                case "shutdown":
                                    HostNative.AirHost_Stop(host, 0, "Fluent.RRA Air 关闭");
                                    Send(new { type = "response", id, result = 0, data = new { } });
                                    shutdown = true;
                                    break;
                                default:
                                    Send(new { type = "response", id, result = 100, data = new { } });
                                    break;
                            }
                        }
                        catch (Exception ex) when (ex is KeyNotFoundException or InvalidOperationException or FormatException)
                        {
                            Send(new { type = "response", id, result = 101, error = ex.Message, data = new { } });
                        }
                        if (shutdown) break;
                    }
                }
            }
            finally
            {
                HostNative.AirHost_Destroy(host);
            }
            return 0;
        }
        catch (IOException)
        {
            return 4;
        }
    }
}
