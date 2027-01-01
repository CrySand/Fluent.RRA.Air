using System.Text.Json;

namespace Fluent.RRA.Air.Meta;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }
        try
        {
            switch (args[0])
            {
                case "convert-client":
                    return await ClientConverter.RunAsync(args[1..], args.Contains("--json", StringComparer.OrdinalIgnoreCase)).ConfigureAwait(false);
                case "version-check":
                    return await VersionCheck.RunAsync(args[1..], args.Contains("--json", StringComparer.OrdinalIgnoreCase)).ConfigureAwait(false);
                case "version":
                    Console.WriteLine("Fluent.RRA Air MetaService 0.2.1");
                    return 0;
                case "selftest":
                    SelfTest();
                    Console.WriteLine("Fluent.RRA Air MetaService selftest passed.");
                    return 0;
                default:
                    Console.Error.WriteLine($"Unknown command: {args[0]}");
                    PrintUsage();
                    return 2;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or InvalidDataException or
            HttpRequestException or TimeoutException or IOException or UnauthorizedAccessException or JsonException)
        {
            Console.Error.WriteLine($"Fluent.RRA Air MetaService error: {ex.Message}");
            return 2;
        }
    }

    private static void SelfTest()
    {
        // Round-trip the flexible-number readers used by official manifests.
        var options = new JsonSerializerOptions();
        options.Converters.Add(new FlexibleInt64Converter());
        options.Converters.Add(new FlexibleUInt32Converter());
        if (JsonSerializer.Deserialize<long>("\"123\"", options) != 123)
            throw new InvalidOperationException("signed integer conversion selftest failed");
        if (JsonSerializer.Deserialize<uint>("2147483648", options) != 2147483648u)
            throw new InvalidOperationException("unsigned integer conversion selftest failed");
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Fluent.RRA Air MetaService 0.2.1");
        Console.WriteLine("Usage:");
        Console.WriteLine("  convert-client --game <client-directory> --direction <cn-to-os|os-to-cn> --cache <directory> [--apply] [--plan-only] [--json]");
        Console.WriteLine("  version-check --game <client-directory> [--json]");
        Console.WriteLine("  version");
        Console.WriteLine("  selftest");
    }
}
