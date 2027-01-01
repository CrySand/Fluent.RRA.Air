using System.Text;
using Fluent.RRA.Air.Core.Abstractions;

namespace Fluent.RRA.Air.Core.Modules.Diagnostics;

/// <summary>Thread-safe timestamped log buffer. UI only renders its snapshot.</summary>
public sealed class AppLogBuffer : IAirLog
{
    public const int DefaultMaxCharacters = 128 * 1024;
    private readonly object gate = new();
    private readonly StringBuilder buffer = new();
    private readonly int maxCharacters;

    public AppLogBuffer(int maxCharacters = DefaultMaxCharacters)
    {
        this.maxCharacters = Math.Max(4096, maxCharacters);
    }

    public event Action? Changed;

    public string Snapshot
    {
        get { lock (gate) return buffer.ToString(); }
    }

    public int Length
    {
        get { lock (gate) return buffer.Length; }
    }

    public void Append(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        lock (gate)
        {
            buffer.Append('[').Append(DateTime.Now.ToString("HH:mm:ss")).Append("] ").AppendLine(text);
            if (buffer.Length > maxCharacters)
                buffer.Remove(0, buffer.Length - maxCharacters);
        }
        Changed?.Invoke();
    }

    public void Clear()
    {
        lock (gate) buffer.Clear();
        Changed?.Invoke();
    }
}
