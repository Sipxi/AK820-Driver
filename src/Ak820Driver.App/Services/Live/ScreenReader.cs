using System.Runtime.InteropServices;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Live;

namespace Ak820Driver.App.Services.Live;

/// <summary>
/// Reads the primary monitor shrunk to a few pixels per grid cell and averages them. The picture stays
/// in memory and is overwritten by the next one.
/// </summary>
public sealed class ScreenReader : ISampleSource<ScreenColors>
{
    private const int GridColumns = 16;
    private const int GridRows = 6;
    private const int PixelsPerCell = 4;
    private const int Width = GridColumns * PixelsPerCell;
    private const int Height = GridRows * PixelsPerCell;
    private const int BytesPerPixel = 4;
    private const int CopySource = 0x00CC0020;
    private const int ShrinkByDroppingPixels = 3;
    private const int PrimaryScreenWidth = 0;
    private const int PrimaryScreenHeight = 1;

    private readonly byte[] pixels = new byte[Width * Height * BytesPerPixel];
    private readonly nint memoryContext;
    private readonly nint bitmap;
    private readonly nint previousBitmap;
    private readonly nint bitmapPixels;

    public ScreenReader()
    {
        var header = new BitmapHeader
        {
            Size = Marshal.SizeOf<BitmapHeader>(),
            Width = Width,
            Height = -Height,
            Planes = 1,
            BitsPerPixel = BytesPerPixel * 8,
        };
        memoryContext = CreateCompatibleDC(0);
        bitmap = CreateDIBSection(memoryContext, ref header, 0, out bitmapPixels, 0, 0);
        previousBitmap = SelectObject(memoryContext, bitmap);
        _ = SetStretchBltMode(memoryContext, ShrinkByDroppingPixels);
    }

    /// <summary>Reads the screen; null when Windows does not allow it, e.g. on the lock screen.</summary>
    public ScreenColors? Read()
    {
        if (bitmapPixels == 0 || !CopyScreen())
        {
            return null;
        }

        GdiFlush();
        Marshal.Copy(bitmapPixels, pixels, 0, pixels.Length);
        var cells = new RgbColor[GridColumns * GridRows];
        for (var cell = 0; cell < cells.Length; cell++)
        {
            cells[cell] = AverageOf(cell % GridColumns, cell / GridColumns);
        }

        return new ScreenColors(GridColumns, GridRows, cells);
    }

    public void Dispose()
    {
        SelectObject(memoryContext, previousBitmap);
        DeleteObject(bitmap);
        DeleteDC(memoryContext);
    }

    private bool CopyScreen()
    {
        var screenContext = GetDC(0);
        if (screenContext == 0)
        {
            return false;
        }

        try
        {
            return StretchBlt(
                memoryContext, 0, 0, Width, Height,
                screenContext, 0, 0, GetSystemMetrics(PrimaryScreenWidth), GetSystemMetrics(PrimaryScreenHeight), CopySource);
        }
        finally
        {
            _ = ReleaseDC(0, screenContext);
        }
    }

    private RgbColor AverageOf(int column, int row)
    {
        var (red, green, blue) = (0, 0, 0);
        for (var y = row * PixelsPerCell; y < (row + 1) * PixelsPerCell; y++)
        {
            for (var x = column * PixelsPerCell; x < (column + 1) * PixelsPerCell; x++)
            {
                var offset = (y * Width + x) * BytesPerPixel;
                blue += pixels[offset];
                green += pixels[offset + 1];
                red += pixels[offset + 2];
            }
        }

        const int count = PixelsPerCell * PixelsPerCell;
        return new RgbColor((byte)(red / count), (byte)(green / count), (byte)(blue / count));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public int Size;
        public int Width;
        public int Height;
        public short Planes;
        public short BitsPerPixel;
        public int Compression;
        public int ImageSize;
        public int HorizontalResolution;
        public int VerticalResolution;
        public int ColorsUsed;
        public int ColorsImportant;
    }

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint context);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleDC(nint context);

    [DllImport("gdi32.dll")]
    private static extern nint CreateDIBSection(nint context, ref BitmapHeader header, uint usage, out nint bits, nint section, uint offset);

    [DllImport("gdi32.dll")]
    private static extern nint SelectObject(nint context, nint item);

    [DllImport("gdi32.dll")]
    private static extern int SetStretchBltMode(nint context, int mode);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StretchBlt(
        nint target, int targetX, int targetY, int targetWidth, int targetHeight,
        nint source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, int operation);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GdiFlush();

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint item);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(nint context);
}
