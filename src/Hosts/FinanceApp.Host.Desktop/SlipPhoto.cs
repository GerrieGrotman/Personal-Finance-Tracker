using System.Reflection;
using System.Runtime.InteropServices;
using HeyRed.ImageSharp.Heif.Formats.Heif;
using LibHeifSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace FinanceApp.Host.Desktop;

internal static class SlipPhoto
{
    private static readonly object Gate = new();
    private static bool _heifReady;

    public static byte[] ToJpeg(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (IsJpeg(bytes))
        {
            return bytes;
        }

        if (!IsPng(bytes) && !IsHeic(bytes))
        {
            throw new InvalidOperationException("Slip photos must be JPEG, PNG or HEIC, one image per page.");
        }

        try
        {
            EnsureHeif();
            using var image = Image.Load(bytes);
            using var output = new MemoryStream();
            image.Save(output, new JpegEncoder { Quality = 90 });
            return output.ToArray();
        }
        catch (Exception ex) when (IsHeic(bytes) && ex is not InvalidOperationException)
        {
            return ConvertHeicWithTool(path);
        }
    }

    public static bool IsJpeg(byte[] bytes) =>
        bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8;

    public static bool IsPng(byte[] bytes) =>
        bytes.Length >= 8
        && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
        && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;

    public static bool IsHeic(byte[] bytes)
    {
        if (bytes.Length < 12)
        {
            return false;
        }

        var brand = System.Text.Encoding.ASCII.GetString(bytes, 4, 8);
        return brand.StartsWith("ftyp", StringComparison.Ordinal)
            && (ContainsBrand(bytes, "heic") || ContainsBrand(bytes, "heif") || ContainsBrand(bytes, "mif1") || ContainsBrand(bytes, "msf1"));
    }

    private static bool ContainsBrand(byte[] bytes, string brand)
    {
        var text = System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 64));
        return text.Contains(brand, StringComparison.Ordinal);
    }

    private static IntPtr ResolveHeif(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (!libraryName.Contains("heif", StringComparison.OrdinalIgnoreCase))
        {
            return IntPtr.Zero;
        }

        foreach (var candidate in new[] { "libheif.so.1", "libheif.so", "libheif", "libheif.dll" })
        {
            if (NativeLibrary.TryLoad(candidate, out var handle))
            {
                return handle;
            }
        }

        return IntPtr.Zero;
    }

    private static byte[] ConvertHeicWithTool(string path)
    {
        var output = Path.Combine(Path.GetTempPath(), "slip-heic-" + Guid.NewGuid().ToString("N") + ".jpg");
        try
        {
            foreach (var tool in new[] { "heif-convert", "ffmpeg" })
            {
                if (!TryRun(tool, tool == "ffmpeg" ? $"-y -i \"{path}\" \"{output}\"" : $"\"{path}\" \"{output}\""))
                {
                    continue;
                }

                if (File.Exists(output) && new FileInfo(output).Length > 0)
                {
                    return File.ReadAllBytes(output);
                }
            }
        }
        finally
        {
            if (File.Exists(output))
            {
                File.Delete(output);
            }
        }

        throw new InvalidOperationException("This HEIC photo could not be decoded. Install libheif with an HEVC plugin, or heif-convert.");
    }

    private static bool TryRun(string fileName, string arguments)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo(fileName, arguments)
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            };
            using var process = System.Diagnostics.Process.Start(start);
            if (process is null)
            {
                return false;
            }

            process.WaitForExit(30000);
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    private static void EnsureHeif()
    {
        if (_heifReady)
        {
            return;
        }

        lock (Gate)
        {
            if (_heifReady)
            {
                return;
            }

            NativeLibrary.SetDllImportResolver(typeof(HeifContext).Assembly, ResolveHeif);
            var plugin = "/usr/lib/x86_64-linux-gnu/libheif/plugins";
            if (Directory.Exists(plugin) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("LIBHEIF_PLUGIN_PATH")))
            {
                Environment.SetEnvironmentVariable("LIBHEIF_PLUGIN_PATH", plugin);
            }

            new HeifConfigurationModule().Configure(Configuration.Default);
            _heifReady = true;
        }
    }
}
