using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// The files of the repository as the listing, release and manifest tests read them: where the repository is, the
/// manifest as written in it and as shipped, the icon as shipped and the size inside the header of a WebP image. It is
/// the one place these are done, so the tests that check what ships agree on them.
/// </summary>
internal static class RepositoryFiles
{
    /// <summary>The folder of the plugin project, below <c>src</c>.</summary>
    private const string PluginFolder = "Innovayse.Hostpanel.Plugins.Enom";

    /// <summary>The name of the manifest file.</summary>
    private const string ManifestFile = "plugin.json";

    /// <summary>The path of the icon the manifest names, relative to the plugin.</summary>
    private const string IconFile = "assets/icon.png";

    /// <summary>The smallest length that holds the header fields read from a WebP file.</summary>
    private const int MinWebpLength = 30;

    /// <summary>The mask of the 14 bits that hold a dimension of a lossy or lossless WebP image.</summary>
    private const int DimensionMask = 0x3FFF;

    /// <summary>The offset of the width in the header of a lossy image.</summary>
    private const int LossyWidthOffset = 26;

    /// <summary>The offset of the height in the header of a lossy image.</summary>
    private const int LossyHeightOffset = 28;

    /// <summary>The offset of the packed dimensions in the header of a lossless image.</summary>
    private const int LosslessSizeOffset = 21;

    /// <summary>The bit offset of the height in the packed dimensions of a lossless image.</summary>
    private const int LosslessHeightShift = 14;

    /// <summary>The offset of the 24 bit width in the header of an extended image.</summary>
    private const int ExtendedWidthOffset = 24;

    /// <summary>The offset of the 24 bit height in the header of an extended image.</summary>
    private const int ExtendedHeightOffset = 27;

    /// <summary>
    /// The number of bytes a PNG file needs before its size can be read: the signature and the image header chunk.
    /// </summary>
    private const int MinimumPngBytes = 24;

    /// <summary>The eight bytes every PNG file starts with.</summary>
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>
    /// Finds the repository root: the nearest folder above the test output that holds a solution file.
    /// </summary>
    /// <returns>The repository root folder.</returns>
    public static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.sln").Length == 0)
        {
            folder = folder.Parent;
        }

        return folder?.FullName
            ?? throw new InvalidOperationException("The repository root was not found above the test output.");
    }

    /// <summary>Reads the manifest as written in the repository.</summary>
    /// <returns>The parsed manifest; the caller disposes it.</returns>
    public static JsonDocument ReadManifest()
    {
        var path = Path.Combine(Root(), "src", PluginFolder, ManifestFile);
        return JsonDocument.Parse(File.ReadAllText(path));
    }

    /// <summary>Reads the manifest copied beside the test assembly, which is the one the package ships.</summary>
    /// <returns>The text of the manifest.</returns>
    public static string ShippedManifestText()
    {
        return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, ManifestFile));
    }

    /// <summary>Reads the icon copied beside the test assembly, which is the one the package ships.</summary>
    /// <returns>The bytes of the icon.</returns>
    public static byte[] ShippedIconBytes()
    {
        return File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, IconFile));
    }

    /// <summary>Reads the pixel size of a WebP image from its header.</summary>
    /// <param name="bytes">The file content.</param>
    /// <returns>
    /// The width and height, or <see langword="null"/> when the content is not a lossy, lossless or extended WebP
    /// image.
    /// </returns>
    public static (int Width, int Height)? ReadWebpSize(byte[] bytes)
    {
        if (bytes.Length < MinWebpLength
            || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF"
            || Encoding.ASCII.GetString(bytes, 8, 4) != "WEBP")
        {
            return null;
        }

        return Encoding.ASCII.GetString(bytes, 12, 4) switch
        {
            "VP8 " => (
                BitConverter.ToUInt16(bytes, LossyWidthOffset) & DimensionMask,
                BitConverter.ToUInt16(bytes, LossyHeightOffset) & DimensionMask),
            "VP8L" => LosslessSize(BitConverter.ToUInt32(bytes, LosslessSizeOffset)),
            "VP8X" => (ThreeBytes(bytes, ExtendedWidthOffset) + 1, ThreeBytes(bytes, ExtendedHeightOffset) + 1),
            _ => null,
        };
    }

    /// <summary>Unpacks the dimensions of a lossless image, each stored minus one in 14 bits.</summary>
    /// <param name="bits">The packed dimensions.</param>
    /// <returns>The width and height.</returns>
    private static (int Width, int Height) LosslessSize(uint bits)
    {
        return ((int)(bits & DimensionMask) + 1, (int)((bits >> LosslessHeightShift) & DimensionMask) + 1);
    }

    /// <summary>Reads a 24 bit little endian number.</summary>
    /// <param name="bytes">The file content.</param>
    /// <param name="offset">Where the number starts.</param>
    /// <returns>The number.</returns>
    private static int ThreeBytes(byte[] bytes, int offset)
    {
        return bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16);
    }

    /// <summary>Reads the pixel size of a PNG image from its header.</summary>
    /// <param name="bytes">The file content.</param>
    /// <returns>
    /// The width and height, or <see langword="null"/> when the content does not start with the PNG signature and an
    /// image header chunk.
    /// </returns>
    public static (int Width, int Height)? ReadPngSize(byte[] bytes)
    {
        if (bytes.Length < MinimumPngBytes
            || !bytes.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature)
            || Encoding.ASCII.GetString(bytes, 12, 4) != "IHDR")
        {
            return null;
        }

        return (
            BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)),
            BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20)));
    }
}
