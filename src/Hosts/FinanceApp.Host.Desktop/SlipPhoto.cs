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

        EnsureHeif();
        using var image = Image.Load(bytes);
        using var output = new MemoryStream();
        image.Save(output, new JpegEncoder { Quality = 90 });
        return output.ToArray();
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
            new HeifConfigurationModule().Configure(Configuration.Default);
            _heifReady = true;
        }
    }
}
